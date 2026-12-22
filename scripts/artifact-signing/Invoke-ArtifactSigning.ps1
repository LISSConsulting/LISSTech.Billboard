#Requires -Version 5.1
<#
.SYNOPSIS
    Authenticode-signs the assembled Windows release with Azure Artifact Signing (SignTool + dlib).
.DESCRIPTION
    Signs, in place, every unsigned file shipped under Release/LISSTech.Billboard: all PE files (.dll, .exe)
    and all PowerShell files (.ps1, .psm1, .psd1, .ps1xml, signed through the PowerShell SIP). At minimum:
        Assembly/LISSTech.Billboard.dll, Bin/Billboard.exe, LISSTech.Billboard.psd1, LISSTech.Billboard.psm1

    Files that already carry a valid signature (Bin/ServiceUI.exe from the Microsoft Deployment Toolkit and
    the Microsoft-signed NuGet dependencies) keep their publisher's signature and are never re-signed.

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

# Every shipped PE (dll/exe) and PowerShell file (ps1/psm1/psd1/ps1xml). Files that already carry a valid
# signature are third-party binaries (the Microsoft-signed System.Text.Json dependency set and the vendor
# ServiceUI.exe from the Microsoft Deployment Toolkit); re-signing would replace the publisher's signature,
# so they are left alone. Freshly built output is never signed, so everything LISSTech builds is included.
$peExtensions = '.dll', '.exe'
$scriptExtensions = '.ps1', '.psm1', '.psd1', '.ps1xml'
$files = @()
$skipped = @()
foreach ($item in Get-ChildItem -LiteralPath $root -Recurse -File | Sort-Object FullName) {
    $extension = $item.Extension.ToLowerInvariant()
    if ($extension -in $peExtensions) {
        $stream = [IO.File]::OpenRead($item.FullName)
        try { $isPe = $stream.Length -ge 2 -and $stream.ReadByte() -eq 0x4D -and $stream.ReadByte() -eq 0x5A } finally { $stream.Dispose() }
        if (-not $isPe) { continue }
    } elseif ($extension -notin $scriptExtensions) {
        continue
    }
    if ((Get-AuthenticodeSignature -LiteralPath $item.FullName).Status -eq 'Valid') { $skipped += $item.FullName; continue }
    $files += $item.FullName
}
foreach ($required in 'Assembly/LISSTech.Billboard.dll', 'Bin/Billboard.exe', 'LISSTech.Billboard.psd1', 'LISSTech.Billboard.psm1') {
    if ((Join-Path $root $required) -notin $files) { throw "Required artifact is missing or already signed by someone else: $required" }
}

$tools = & (Join-Path $PSScriptRoot 'Install-ArtifactSigningTools.ps1')
$metadata = Get-Content -LiteralPath $MetadataFile -Raw | ConvertFrom-Json

Write-Host "`nSigning binaries and module with Artifact Signing" -ForegroundColor Cyan
Write-Host "   Account:  $($metadata.CodeSigningAccountName)" -ForegroundColor DarkGray
Write-Host "   Profile:  $($metadata.CertificateProfileName)" -ForegroundColor DarkGray
Write-Host "   Endpoint: $($metadata.Endpoint)" -ForegroundColor DarkGray
foreach ($path in $skipped) { Write-Host "   keep $($path.Substring($root.Length + 1)) (already signed by its publisher)" -ForegroundColor DarkGray }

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
