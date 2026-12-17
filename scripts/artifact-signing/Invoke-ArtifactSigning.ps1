#Requires -Version 5.1
<#
.SYNOPSIS
    Authenticode-signs the assembled Windows release with Azure Artifact Signing (SignTool + dlib).
.DESCRIPTION
    Signs, in place, the files LISSTech ships from Release/LISSTech.Billboard:
        Assembly/LISSTech.Billboard.dll   PE
        Bin/Billboard.exe                 PE
        LISSTech.Billboard.psd1           PowerShell module manifest (PowerShell SIP)
        LISSTech.Billboard.psm1           PowerShell module (PowerShell SIP)

    Bin/ServiceUI.exe is a vendor binary (Microsoft Deployment Toolkit). It keeps Microsoft's own
    signature and is intentionally never re-signed.

    Authentication is DefaultAzureCredential restricted to EnvironmentCredential (see metadata.json), so
    AZURE_TENANT_ID, AZURE_CLIENT_ID and AZURE_CLIENT_SECRET must be set for a service principal holding
    the "Artifact Signing Certificate Profile Signer" role on the certificate profile.

    Artifact Signing certificates are valid for three days; the RFC 3161 timestamp is what keeps the
    signatures valid afterwards, so timestamping failures are fatal.
.PARAMETER ReleaseDir
    Assembled module directory (Release/LISSTech.Billboard).
.PARAMETER MetadataFile
    Artifact Signing dlib metadata (Endpoint, CodeSigningAccountName, CertificateProfileName).
.PARAMETER Description
    Authenticode description (/d).
#>
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$ReleaseDir,
    [string]$MetadataFile = (Join-Path $PSScriptRoot 'metadata.json'),
    [string]$Description = 'LISSTech Billboard',
    [string]$TimestampUrl = 'http://timestamp.acs.microsoft.com',
    [int]$Attempts = 3
)

$ErrorActionPreference = 'Stop'

foreach ($name in 'AZURE_TENANT_ID', 'AZURE_CLIENT_ID', 'AZURE_CLIENT_SECRET') {
    if (-not [Environment]::GetEnvironmentVariable($name)) { throw "$name is not set; Artifact Signing cannot authenticate." }
}
if (-not (Test-Path -LiteralPath $MetadataFile -PathType Leaf)) { throw "Artifact Signing metadata file not found: $MetadataFile" }

$root = (Resolve-Path -LiteralPath $ReleaseDir).Path
$files = @(
    'Assembly/LISSTech.Billboard.dll',
    'Bin/Billboard.exe',
    'LISSTech.Billboard.psd1',
    'LISSTech.Billboard.psm1'
) | ForEach-Object {
    $path = Join-Path $root $_
    if (-not (Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing artifact to sign: $path" }
    $path
}

$tools = & (Join-Path $PSScriptRoot 'Install-ArtifactSigningTools.ps1')
$metadata = Get-Content -LiteralPath $MetadataFile -Raw | ConvertFrom-Json

Write-Host "`nSigning binaries and module with Artifact Signing" -ForegroundColor Cyan
Write-Host "   Account:  $($metadata.CodeSigningAccountName)" -ForegroundColor DarkGray
Write-Host "   Profile:  $($metadata.CertificateProfileName)" -ForegroundColor DarkGray
Write-Host "   Endpoint: $($metadata.Endpoint)" -ForegroundColor DarkGray

foreach ($file in $files) {
    $name = [IO.Path]::GetFileName($file)
    for ($attempt = 1; ; $attempt++) {
        $output = & $tools.SignTool sign /v /fd SHA256 /tr $TimestampUrl /td SHA256 /d $Description `
            /dlib $tools.Dlib /dmdf (Resolve-Path -LiteralPath $MetadataFile).Path $file 2>&1
        if ($LASTEXITCODE -eq 0) { break }
        if ($attempt -ge $Attempts) {
            Write-Host "   FAILED $name" -ForegroundColor Red
            $output | ForEach-Object { Write-Host "   $_" -ForegroundColor DarkGray }
            exit $LASTEXITCODE
        }
        Write-Host "   retry $attempt/$Attempts for $name (exit $LASTEXITCODE)" -ForegroundColor Yellow
        Start-Sleep -Seconds (5 * $attempt)
    }

    $signature = Get-AuthenticodeSignature -LiteralPath $file
    if ($signature.Status -ne 'Valid' -or -not $signature.TimeStamperCertificate) {
        Write-Host "   FAILED $name (signature status: $($signature.Status), timestamp: $([bool]$signature.TimeStamperCertificate))" -ForegroundColor Red
        exit 1
    }
    Write-Host "   OK $name" -ForegroundColor Green
}
