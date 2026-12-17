set shell := ["pwsh", "-NoProfile", "-Command"]
set dotenv-load

# Paths
release_dir  := justfile_directory() / "Release/LISSTech.Billboard"
assembly_dir := release_dir / "Assembly"
bin_dir      := release_dir / "Bin"

# Code signing provider: "certificate" (EV certificate in the Windows store; default) or
# "artifact-signing" (Azure Artifact Signing; needs AZURE_TENANT_ID, AZURE_CLIENT_ID, AZURE_CLIENT_SECRET)
signing_provider   := env("BILLBOARD_SIGNING_PROVIDER", "certificate")

# Code signing, certificate provider (set CODE_SIGNING_CERTIFICATE_THUMBPRINT in .env or environment)
signing_thumbprint := env("CODE_SIGNING_CERTIFICATE_THUMBPRINT", "")
timestamp_url      := "http://timestamp.digicert.com"
sign_description   := "LISSTech Billboard"

# PSGallery (set PSGALLERY_API_KEY in .env or environment)
psgallery_key := env("PSGALLERY_API_KEY", "")

[private]
default:
    @just --list

# ── Version ─────────────────────────────────────────────────────────────────

# Bump version (CalVer YY.DOY.patch) in module manifest
[script('pwsh', '-NoProfile')]
[extension('.ps1')]
bump:
    $ErrorActionPreference = 'Stop'
    $psd = '{{ justfile_directory() }}/LISSTech.Billboard.psd1'
    $content = Get-Content $psd -Raw
    if ($content -match "ModuleVersion\s*=\s*'([^']+)'") {
        $current = $Matches[1]
    } else {
        Write-Error "Could not read version from psd1"
        exit 1
    }

    $parts = $current -split '\.'
    $yy = (Get-Date).Year % 100
    $doy = (Get-Date).DayOfYear
    if ([int]$parts[0] -eq $yy -and [int]$parts[1] -eq $doy) {
        $patch = [int]$parts[2] + 1
    } else {
        $patch = 0
    }
    $new = "$yy.$doy.$patch"

    Write-Host "`n🔖 Bumping version: $current → $new" -ForegroundColor Cyan
    $content = $content -replace "ModuleVersion\s*=\s*'[^']+'", "ModuleVersion     = '$new'"
    Set-Content $psd $content -NoNewline
    Write-Host "   ✅ LISSTech.Billboard.psd1 updated" -ForegroundColor Green

# ── Build ───────────────────────────────────────────────────────────────────

# Build DLL + exe (Debug)
[script('pwsh', '-NoProfile')]
[extension('.ps1')]
build:
    $ErrorActionPreference = 'Stop'
    Write-Host "`n🔨 Building LISSTech.Billboard (Debug)" -ForegroundColor Cyan
    & dotnet build 'src/LISSTech.Billboard/LISSTech.Billboard.csproj' -c Debug -nologo -v:q
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & dotnet build 'src/LISSTech.Billboard.Host/LISSTech.Billboard.Host.csproj' -c Debug -nologo -v:q
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Write-Host "   ✅ Build complete" -ForegroundColor Green

# Build Release and assemble PS module in Release/
[private]
[script('pwsh', '-NoProfile')]
[extension('.ps1')]
assemble:
    $ErrorActionPreference = 'Stop'
    $outDir = '{{ release_dir }}'
    $assemblyDir = '{{ assembly_dir }}'
    $binDir = '{{ bin_dir }}'

    if (Test-Path $outDir) { Remove-Item $outDir -Recurse -Force }
    New-Item -ItemType Directory -Path $assemblyDir -Force | Out-Null
    New-Item -ItemType Directory -Path $binDir -Force | Out-Null

    Write-Host "`n📦 Assembling module (Release)" -ForegroundColor Cyan

    # DLL + deps → Assembly/
    & dotnet publish 'src/LISSTech.Billboard/LISSTech.Billboard.csproj' -c Release -o $assemblyDir -nologo -v:q
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Get-ChildItem $assemblyDir -Filter '*.pdb' | Remove-Item -Force

    # Exe → Bin/ (strip DLL deps — exe resolves them from Assembly/ via AssemblyResolve)
    & dotnet publish 'src/LISSTech.Billboard.Host/LISSTech.Billboard.Host.csproj' -c Release -o $binDir -nologo -v:q
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    Get-ChildItem $binDir -Exclude 'Billboard.exe', 'Billboard.exe.config' | Remove-Item -Force

    $serviceUI = '{{ justfile_directory() }}/vendor/ServiceUI.exe'
    if (Test-Path $serviceUI) {
        Copy-Item $serviceUI $binDir -Force
    } else {
        Write-Warning "ServiceUI.exe not found at $serviceUI — skipping"
    }

    Copy-Item 'LISSTech.Billboard.psd1' $outDir -Force
    Copy-Item 'LISSTech.Billboard.psm1' $outDir -Force

    $dll = Get-Item (Join-Path $assemblyDir 'LISSTech.Billboard.dll')
    $exe = Get-Item (Join-Path $binDir 'Billboard.exe')
    Write-Host ("   LISSTech.Billboard.dll  {0,6:N0} KB" -f ($dll.Length / 1KB)) -ForegroundColor DarkGray
    Write-Host ("   Billboard.exe           {0,6:N0} KB" -f ($exe.Length / 1KB)) -ForegroundColor DarkGray
    Write-Host "   LISSTech.Billboard.psd1" -ForegroundColor DarkGray
    Write-Host "   LISSTech.Billboard.psm1" -ForegroundColor DarkGray
    Write-Host "   Module assembled at: $outDir" -ForegroundColor Green

# ── Test ────────────────────────────────────────────────────────────────────

# Run xUnit tests
[script('pwsh', '-NoProfile')]
[extension('.ps1')]
test:
    $ErrorActionPreference = 'Stop'
    Write-Host "`n🧪 Running tests" -ForegroundColor Cyan
    & dotnet test 'tests/LISSTech.Billboard.Tests/LISSTech.Billboard.Tests.csproj' --nologo -v:q
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    & '{{ justfile_directory() }}/tests/Test-PowerShellTransport.ps1'

# Visual smoke test — 20 variants (5 types × 2 modes × 2 themes) via PS module
[script('pwsh', '-NoProfile')]
[extension('.ps1')]
smoke:
    $ErrorActionPreference = 'Stop'
    $moduleDir = '{{ release_dir }}'
    $manifest = Join-Path $moduleDir 'LISSTech.Billboard.psd1'
    if (-not (Test-Path $manifest)) {
        Write-Host "`n❌ Module not found — run 'just release' first." -ForegroundColor Red
        exit 1
    }

    Import-Module $manifest -Force

    Write-Host "`n🔍 Visual smoke test" -ForegroundColor Cyan

    $branding = New-BillboardBranding 'LISS Consulting'
    $types   = @('Info', 'Warn', 'Alert', 'Critical', 'Question')
    $themes  = @('Light', 'Dark')
    $modes   = @($false, $true)

    $scenarios = @{
        Info = @{
            Title   = 'Microsoft Teams Updated'
            Message = 'Microsoft Teams has been updated to version **1.7.00.26264**. No action is required — the update has already been applied. New features include improved meeting controls and faster file sharing.'
        }
        Warn = @{
            Title   = 'Storage Running Low'
            Message = "Your system drive **C:\\** has **4.2 GB** of free space remaining. When free space drops below 2 GB, system performance may degrade and Windows updates will stop installing.`n`n- Clear temporary files via *Disk Cleanup*`n- Move large files to **OneDrive** or a network share`n- Contact the helpdesk if you need assistance"
        }
        Alert = @{
            Title   = 'Password Expiring Soon'
            Message = 'Your Active Directory password will expire in **3 days** (April 11, 2026). Please change your password before it expires to avoid being locked out of your account and VPN access.'
        }
        Critical = @{
            Title   = 'Endpoint Protection Disabled'
            Message = "**Microsoft Defender** real-time protection has been disabled on this device. This leaves your system vulnerable to malware and other threats.`n`nIf you did not disable it intentionally, your device may already be compromised. Contact the helpdesk **immediately**."
        }
        Question = @{
            Title   = 'Restart Required'
            Message = 'A security update for **Windows 11** requires a restart to finish installing. This update patches a critical vulnerability (CVE-2026-21001) and should be applied as soon as possible.'
        }
    }

    $variants = [System.Collections.Generic.List[hashtable]]::new()
    foreach ($type in $types) {
        foreach ($theme in $themes) {
            foreach ($modal in $modes) {
                $variants.Add(@{ Type = $type; Theme = $theme; Modal = $modal })
            }
        }
    }

    $total = $variants.Count
    for ($i = 0; $i -lt $total; $i++) {
        $v = $variants[$i]
        $s = $scenarios[$v.Type]
        $mode = if ($v.Modal) { 'modal' } else { 'toast' }
        $label = '{0}/{1}  {2} · {3} · {4}' -f ($i + 1), $total, $v.Type.ToLower(), $mode, $v.Theme.ToLower()
        Write-Host "   $label" -ForegroundColor DarkGray

        $params = @{
            Type     = $v.Type
            Title    = $s.Title
            Message  = $s.Message
            Branding = $branding
            Theme    = $v.Theme
            Timeout  = 4
        }
        if ($v.Modal) { $params.Modal = $true }

        if ($v.Type -eq 'Question') {
            $params.Timeout = 0
            $params.Buttons = @(
                New-BillboardButton 'Restart Now' -Value restart -Style Primary
                New-BillboardButton 'Remind in 4 Hours' -Value defer -Style Ghost -Defer 4h
            )
            $result = Request-Billboard (New-BillboardNotification @params)
            $clicked = if ($result.Timeout) { 'timeout' } elseif ($result.Dismissed) { 'dismissed' } else { $result.Button }
            Write-Host "      → $clicked" -ForegroundColor DarkGray
        } else {
            $null = Show-Billboard (New-BillboardNotification @params)
        }
    }

    Write-Host "   ✅ All $total variants shown." -ForegroundColor Green
    Write-Host ""

# ── Sign ────────────────────────────────────────────────────────────────────

# Sign DLLs, exe, and PS module files in Release/ (provider: BILLBOARD_SIGNING_PROVIDER)
[script('pwsh', '-NoProfile')]
[extension('.ps1')]
sign:
    $ErrorActionPreference = 'Stop'
    $provider = '{{ signing_provider }}'
    if (-not $provider) { $provider = 'certificate' }
    if ($provider -eq 'artifact-signing') {
        & '{{ justfile_directory() }}/scripts/artifact-signing/Invoke-ArtifactSigning.ps1' `
            -ReleaseDir '{{ release_dir }}' -Description '{{ sign_description }}'
        exit $LASTEXITCODE
    }
    if ($provider -ne 'certificate') {
        Write-Host "`n❌ Unknown BILLBOARD_SIGNING_PROVIDER '$provider' (use 'certificate' or 'artifact-signing')" -ForegroundColor Red
        exit 1
    }
    $thumbprint = '{{ signing_thumbprint }}'
    if (-not $thumbprint) {
        Write-Host "`n⏭️  Skipping signing (no certificate)" -ForegroundColor Yellow
        exit 0
    }

    $cert = Get-ChildItem Cert:\CurrentUser\My, Cert:\LocalMachine\My -CodeSigningCert |
        Where-Object Thumbprint -eq $thumbprint |
        Select-Object -First 1
    if (-not $cert) {
        Write-Host "`n❌ Certificate with thumbprint $thumbprint not found" -ForegroundColor Red
        exit 1
    }

    $cn = $cert.Subject -replace '^CN=', '' -replace ',.*', ''
    Write-Host "`n🔏 Signing binaries and module" -ForegroundColor Cyan
    Write-Host "   Certificate: $cn" -ForegroundColor DarkGray
    Write-Host "   Thumbprint:  $($thumbprint.Substring(0,8))..." -ForegroundColor DarkGray

    $outDir = '{{ release_dir }}'
    $assemblyDir = '{{ assembly_dir }}'
    $binDir = '{{ bin_dir }}'
    $tsUrl = '{{ timestamp_url }}'
    $desc = '{{ sign_description }}'

    # PowerShell files (Authenticode)
    foreach ($file in @(
        (Join-Path $outDir 'LISSTech.Billboard.psd1'),
        (Join-Path $outDir 'LISSTech.Billboard.psm1')
    )) {
        $name = [System.IO.Path]::GetFileName($file)
        Set-AuthenticodeSignature -FilePath $file -Certificate $cert `
            -TimestampServer $tsUrl -HashAlgorithm SHA256 | Out-Null
        if ((Get-AuthenticodeSignature $file).Status -ne 'Valid') {
            Write-Host "   ❌ $name" -ForegroundColor Red; exit 1
        }
        Write-Host "   ✅ $name" -ForegroundColor Green
    }

    # Binaries (signtool)
    foreach ($file in @(
        (Join-Path $assemblyDir 'LISSTech.Billboard.dll'),
        (Join-Path $binDir 'Billboard.exe')
    )) {
        $name = [System.IO.Path]::GetFileName($file)
        $out = & signtool sign /sha1 $thumbprint /d $desc /fd sha256 /tr $tsUrl /td sha256 /a /ph $file 2>&1
        if ($LASTEXITCODE -ne 0) {
            Write-Host "   ❌ $name" -ForegroundColor Red
            Write-Host $out -ForegroundColor DarkGray
            exit $LASTEXITCODE
        }
        Write-Host "   ✅ $name" -ForegroundColor Green
    }

# ── Release ─────────────────────────────────────────────────────────────────

# Build Release, sign, and assemble final module
[script('pwsh', '-NoProfile')]
[extension('.ps1')]
release: test assemble sign
    $dll = Get-Item '{{ assembly_dir }}/LISSTech.Billboard.dll'
    $exe = Get-Item '{{ bin_dir }}/Billboard.exe'
    $version = (Import-PowerShellDataFile '{{ release_dir }}/LISSTech.Billboard.psd1').ModuleVersion
    Write-Host ""
    Write-Host "🚀 Release complete" -ForegroundColor Green
    Write-Host ("   LISSTech.Billboard.dll  {0,6:N0} KB" -f ($dll.Length / 1KB)) -ForegroundColor DarkGray
    Write-Host ("   Billboard.exe           {0,6:N0} KB" -f ($exe.Length / 1KB)) -ForegroundColor DarkGray
    Write-Host "   Version                 $version" -ForegroundColor DarkGray
    Write-Host ""

# ── Publish ─────────────────────────────────────────────────────────────────

# Build, sign, and publish to PowerShell Gallery
publish: release publish-gallery

# Publish module to PowerShell Gallery (standalone, for retries)
[script('pwsh', '-NoProfile')]
[extension('.ps1')]
publish-gallery:
    $ErrorActionPreference = 'Stop'
    $psKey = '{{ psgallery_key }}'
    if (-not $psKey) {
        Write-Host "`n❌ PSGALLERY_API_KEY not set" -ForegroundColor Red
        exit 1
    }

    $moduleDir = '{{ release_dir }}'
    $manifest = Join-Path $moduleDir 'LISSTech.Billboard.psd1'
    if (-not (Test-Path $manifest)) {
        Write-Host "`n❌ Module not found — run 'just release' first." -ForegroundColor Red
        exit 1
    }

    $version = (Import-PowerShellDataFile $manifest).ModuleVersion
    Write-Host "`n📤 Publishing LISSTech.Billboard v$version to PSGallery" -ForegroundColor Cyan

    Publish-Module -Path $moduleDir -NuGetApiKey $psKey -ErrorAction Stop
    Write-Host "   ✅ LISSTech.Billboard v$version published" -ForegroundColor Green
    Write-Host ""

# ── macOS ───────────────────────────────────────────────────────────────────

# Build universal native app and RMM helper (run on macOS)
[script('bash')]
mac-build:
    ./scripts/build-macos.sh

# Run native macOS Swift tests (run on macOS)
[script('bash')]
mac-test:
    swift test --package-path src/LISSTech.Billboard.Mac

# Assemble macOS installer package (run after mac-build)
[script('bash')]
mac-package version="1.0.0":
    ./scripts/package-macos.sh '{{ version }}'

# ── Clean ───────────────────────────────────────────────────────────────────

# Remove Release/ and obj/ directories
[script('pwsh', '-NoProfile')]
[extension('.ps1')]
clean:
    $ErrorActionPreference = 'Stop'
    Write-Host "`n🧹 Cleaning" -ForegroundColor Cyan
    @('Release', 'src/LISSTech.Billboard/obj', 'src/LISSTech.Billboard/bin',
      'src/LISSTech.Billboard.Host/obj', 'src/LISSTech.Billboard.Host/bin',
      'tests/LISSTech.Billboard.Tests/obj', 'tests/LISSTech.Billboard.Tests/bin',
      'src/LISSTech.Billboard.Mac/.build'
    ) | ForEach-Object {
        if (Test-Path $_) {
            Remove-Item $_ -Recurse -Force
            Write-Host "   Removed $_" -ForegroundColor DarkGray
        }
    }
