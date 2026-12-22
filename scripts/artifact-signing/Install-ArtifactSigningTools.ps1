#Requires -Version 5.1
<#
.SYNOPSIS
    Installs the pinned SignTool and Artifact Signing dlib from NuGet and returns their paths.
.DESCRIPTION
    Downloads Microsoft.Windows.SDK.BuildTools (signtool.exe) and Microsoft.ArtifactSigning.Client
    (Azure.CodeSigning.Dlib.dll) from nuget.org, verifies each .nupkg against a pinned SHA-256 and
    extracts it into a per-version cache directory. Nothing is installed system-wide.

    To bump a package: change the version, download the .nupkg, record `Get-FileHash -Algorithm SHA256`
    below, and re-run a release.

    The dlib runs inside signtool.exe and needs the .NET runtime named by its runtimeconfig.json
    (Microsoft.NETCore.App, roll-forward Major). The script verifies that a matching runtime is installed
    and fails with an actionable message if not.
.OUTPUTS
    PSCustomObject with SignTool and Dlib (full paths).
#>
[CmdletBinding()]
param(
    [string]$CacheDir = (Join-Path ([IO.Path]::GetTempPath()) 'lisstech-artifact-signing-tools')
)

$ErrorActionPreference = 'Stop'
$ProgressPreference = 'SilentlyContinue'

$packages = @(
    @{
        Id      = 'Microsoft.Windows.SDK.BuildTools'
        Version = '10.0.28000.3231'
        Sha256  = '8a4264ae5b6294fbe74718f954fe276a5ee88c0df2b2483a6e5f53ce2be963d0'
    },
    @{
        Id      = 'Microsoft.ArtifactSigning.Client'
        Version = '1.0.151'
        Sha256  = '35375a4bc4e1102da729fc3d8d9925f774c3baae6b8b7ff6398d948ca9ab0d8a'
    }
)

if (-not [Environment]::Is64BitOperatingSystem) { throw 'Artifact Signing tools require a 64-bit Windows host.' }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12

New-Item -ItemType Directory -Path $CacheDir -Force | Out-Null

foreach ($package in $packages) {
    $name = "$($package.Id).$($package.Version)"
    $target = Join-Path $CacheDir $name
    $marker = Join-Path $target '.verified'
    if (Test-Path -LiteralPath $marker -PathType Leaf) { continue }

    if (Test-Path -LiteralPath $target) { Remove-Item -LiteralPath $target -Recurse -Force }
    $nupkg = Join-Path $CacheDir "$name.nupkg"
    $url = 'https://api.nuget.org/v3-flatcontainer/{0}/{1}/{0}.{1}.nupkg' -f $package.Id.ToLowerInvariant(), $package.Version
    Write-Host "   Downloading $name"
    Invoke-WebRequest -Uri $url -OutFile $nupkg -UseBasicParsing

    $actual = (Get-FileHash -Algorithm SHA256 -LiteralPath $nupkg).Hash.ToLowerInvariant()
    if ($actual -ne $package.Sha256) {
        Remove-Item -LiteralPath $nupkg -Force
        throw "SHA-256 mismatch for $name (expected $($package.Sha256), got $actual)."
    }

    [IO.Compression.ZipFile]::ExtractToDirectory($nupkg, $target)
    Remove-Item -LiteralPath $nupkg -Force
    Set-Content -LiteralPath $marker -Value $package.Sha256 -Encoding ascii
}

$signTool = Get-ChildItem -Path (Join-Path $CacheDir "Microsoft.Windows.SDK.BuildTools.$($packages[0].Version)\bin") `
    -Recurse -Filter signtool.exe |
    Where-Object { $_.FullName -match '[\\/]x64[\\/]signtool\.exe$' } |
    Sort-Object FullName -Descending | Select-Object -First 1
if (-not $signTool) { throw 'x64 signtool.exe was not found in the Windows SDK Build Tools package.' }

$dlibDir = Join-Path $CacheDir "Microsoft.ArtifactSigning.Client.$($packages[1].Version)\bin\x64"
$dlib = Join-Path $dlibDir 'Azure.CodeSigning.Dlib.dll'
if (-not (Test-Path -LiteralPath $dlib -PathType Leaf)) { throw "Azure.CodeSigning.Dlib.dll was not found at $dlib." }

# The dlib is hosted by signtool.exe; confirm the required .NET runtime exists.
$runtimeConfig = Get-Content -LiteralPath (Join-Path $dlibDir 'Azure.CodeSigning.Dlib.runtimeconfig.json') -Raw | ConvertFrom-Json
$requiredMajor = [int](([string]$runtimeConfig.runtimeOptions.framework.version).Split('.')[0])
$runtimes = @()
foreach ($dotnetExe in @((Get-Command dotnet -ErrorAction SilentlyContinue).Source, (Join-Path $env:ProgramFiles 'dotnet\dotnet.exe')) |
        Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Select-Object -Unique) {
    $runtimes += @(& $dotnetExe --list-runtimes 2>$null | Where-Object { $_ -like 'Microsoft.NETCore.App *' })
}
$hasRuntime = $runtimes | Where-Object { ([int](($_ -split ' ')[1].Split('.')[0])) -ge $requiredMajor }
if (-not $hasRuntime) {
    throw "The Artifact Signing dlib needs the Microsoft.NETCore.App $requiredMajor.x runtime (x64) on this host; install it system-wide (winget install Microsoft.DotNet.Runtime.$requiredMajor) and re-run."
}

[pscustomobject]@{
    SignTool = $signTool.FullName
    Dlib     = $dlib
}
