<p align="center">
  <img src="docs/assets/brand/billboard-icon.png" alt="Billboard" width="72" height="72">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/LISS_TECH-Billboard-E53935?style=for-the-badge&labelColor=000" alt="Billboard">
</p>

<h1 align="center">Billboard</h1>
<p align="center">
  <strong>Native endpoint notifications for Windows and macOS — Arabic/RTL, safe artwork, user input, and animated themes</strong>
</p>

<p align="center">
  <a href="https://www.powershellgallery.com/packages/LISSTech.Billboard"><img src="https://img.shields.io/powershellgallery/v/LISSTech.Billboard?style=for-the-badge&logo=powershell&logoColor=000&label=PSGallery&color=2671BE&labelColor=000" alt="PSGallery"></a>
  <img src="https://img.shields.io/badge/.NET_Framework-4.7.2-512BD4?style=for-the-badge&logo=dotnet&logoColor=000&labelColor=000" alt=".NET Framework 4.7.2">
  <img src="https://img.shields.io/badge/WPF_+_SwiftUI-Native_UI-4ECDC4?style=for-the-badge&labelColor=000" alt="Native UI">
  <img src="https://img.shields.io/badge/Platform-Windows_+_macOS-FFE66D?style=for-the-badge&labelColor=000" alt="Windows and macOS">
  <img src="https://img.shields.io/badge/License-Apache_2.0-FF6B35?style=for-the-badge&labelColor=000" alt="Apache 2.0">
  <img src="https://img.shields.io/badge/Signed-EV_Code_Signing-C7F464?style=for-the-badge&labelColor=000" alt="EV Code Signed">
</p>

<p align="center">
  <a href="#-quick-start"><b>Quick Start</b></a> · <a href="#%EF%B8%8F-architecture"><b>Architecture</b></a> · <a href="#-powershell-api"><b>PowerShell API</b></a> · <a href="#-notification-types"><b>Types</b></a> · <a href="#-macos-native-host"><b>macOS</b></a> · <a href="#-building"><b>Building</b></a> · <a href="#-project-structure"><b>Structure</b></a>
</p>

---

## 📑 Table of Contents

- [⚡ Quick Start](#-quick-start)
- [🏗️ Architecture](#%EF%B8%8F-architecture)
- [🎮 PowerShell API](#-powershell-api)
- [🎨 Notification Types](#-notification-types)
- [🍎 macOS Native Host](#-macos-native-host)
- [🔨 Building](#-building)
- [📁 Project Structure](#-project-structure)

---

## ⚡ Quick Start

```powershell
# Install from PSGallery
Install-Module LISSTech.Billboard

# Fire-and-forget toast
Show-Billboard (New-BillboardNotification -Type Info `
    -Title 'Chrome Updated' `
    -Message 'Google Chrome has been updated to version **131.0.6778**.' `
    -Branding (New-BillboardBranding 'Contoso IT'))

# Modal that waits for user response
$result = Request-Billboard (New-BillboardNotification -Type Question `
    -Title 'Restart Required' `
    -Message 'A security update requires a restart.' `
    -Buttons @(
        New-BillboardButton 'Restart Now' -Value restart -Style Primary
        New-BillboardButton 'Remind in 4 Hours' -Value defer -Style Ghost -Defer 4h
    ) `
    -Branding (New-BillboardBranding 'Contoso IT') `
    -Modal)

$result.Value  # "restart" or "defer"
```

---

## 🏗️ Architecture

```mermaid
%%{init: {'theme': 'base', 'themeVariables': {'fontFamily': 'monospace', 'fontSize': '13px', 'primaryColor': '#2E71B8', 'primaryBorderColor': '#000', 'primaryTextColor': '#000', 'lineColor': '#000'}}}%%
graph LR
    A["🎮 PowerShell Module<br/>.psm1 + .psd1"] --> B["📦 LISSTech.Billboard.dll<br/>BillboardService.Show()"]
    A -->|"-AsUser (SYSTEM)"| C["🖥️ Billboard.exe<br/>thin host"]
    C --> D["🔑 ServiceUI.exe<br/>user session"]
    D --> B
    B --> E["🪟 WPF Window<br/>toast or modal"]

    classDef blue fill:#2E71B8,stroke:#000,stroke-width:3px,color:#fff,font-weight:bold
    classDef red fill:#DA5657,stroke:#000,stroke-width:3px,color:#fff,font-weight:bold
    classDef amber fill:#C49A2A,stroke:#000,stroke-width:3px,color:#000,font-weight:bold
    classDef mint fill:#4ECDC4,stroke:#000,stroke-width:3px,color:#000,font-weight:bold

    class A blue
    class B mint
    class C amber
    class D red
    class E mint
```

| Layer | Role | Details |
|-------|------|---------|
| 🎮 **PowerShell module** | User-facing API | Builder cmdlets (`New-Billboard*`) compose configs. Action cmdlets (`Show-Billboard`, `Request-Billboard`) display them. |
| 📦 **DLL** | Core engine | `BillboardService.Show()` manages the WPF Application lifecycle, creates windows, returns results. All UI, models, themes, and resources live here. |
| 🖥️ **Exe host** | SYSTEM bridge | Thin wrapper for ServiceUI scenarios. CLI args → `Show()` → named pipe → exit code. |
| 🔑 **ServiceUI** | Session injection | Microsoft tool that launches processes in the logged-on user's desktop session from SYSTEM context. |

> [!TIP]
> In user sessions, `Show-Billboard` calls the DLL directly — no exe, no pipe, no overhead. The exe path is only used when running as SYSTEM (e.g., Intune remediations, N-central scripts).

---

## 🎮 PowerShell API

### Builder Cmdlets

| Cmdlet | Description |
|--------|-------------|
| `New-BillboardButton` | Create a button with label, value, style (`Primary`, `Ghost`, `Danger`), and optional defer duration |
| `New-BillboardBranding` | Set organization name and optional local or public HTTPS PNG/JPG/GIF logo |
| `New-BillboardInput` | Add one optional, required, or multiline text field to a modal |
| `New-BillboardNotification` | Compose a notification from type, title, message, buttons, branding, input, artwork, theme, and timeout |

### Action Cmdlets

| Cmdlet | Description |
|--------|-------------|
| `Show-Billboard` | Display a notification. Fire-and-forget for toasts, blocks for modals. Use `-AsUser` from SYSTEM. |
| `Request-Billboard` | Display and wait for user response. Returns `BillboardResult` with button, value, defer. |
| `Register-BillboardDeferral` | Schedule a re-show via Windows Task Scheduler after a defer duration. |

### Notification Flow

```mermaid
%%{init: {'theme': 'base', 'themeVariables': {'fontFamily': 'monospace', 'fontSize': '13px', 'primaryBorderColor': '#000', 'lineColor': '#000'}}}%%
graph LR
    A["🔘 New-BillboardButton"] --> D
    B["🏢 New-BillboardBranding"] --> D
    D["📋 New-BillboardNotification"] --> E{"Show or Request?"}
    E -->|"fire & forget"| F["📺 Show-Billboard"]
    E -->|"need response"| G["❓ Request-Billboard"]
    G --> H["📊 BillboardResult"]
    H -->|"defer?"| I["⏰ Register-BillboardDeferral"]

    classDef blue fill:#2E71B8,stroke:#000,stroke-width:2px,color:#fff,font-weight:bold
    classDef mint fill:#4ECDC4,stroke:#000,stroke-width:2px,color:#000,font-weight:bold
    classDef amber fill:#C49A2A,stroke:#000,stroke-width:2px,color:#000,font-weight:bold
    classDef red fill:#DA5657,stroke:#000,stroke-width:2px,color:#fff,font-weight:bold
    classDef decision fill:#FFE66D,stroke:#000,stroke-width:2px,color:#000,font-weight:bold

    class A,B blue
    class D mint
    class E decision
    class F,G amber
    class H,I red
```

### Parameters

```powershell
# Button styles: Primary, Ghost, Danger
New-BillboardButton 'OK' -Value ok -Style Primary

# Defer durations: 30m, 1h, 4h, 1d, 7d
New-BillboardButton 'Later' -Value defer -Style Ghost -Defer 4h

# Notification types: Info, Warn, Alert, Critical, Question
# Themes: Auto (default), Light, Dark, StarryNight, WaterLilies, GreatWave
# Timeout: seconds (0 = no auto-dismiss)
$input = New-BillboardInput -Label 'Reason' -Placeholder 'Tell us why' `
    -Required -MaxLength 500
New-BillboardNotification -Type Question -Title 'مطلوب رد' `
    -Message 'أدخل السبب ثم اختر **إرسال**.' -Input $input `
    -Theme StarryNight -Illustration 'https://example.com/art.png'
```

#### Restart-time input (Modern)

```powershell
$when = New-BillboardInput -Label 'Restart time' -Kind RestartTime -MinLeadMinutes 15 -MaxDays 7 -DefaultHour 20
New-BillboardNotification -Design Modern -Type Question -Title 'Time to restart' -Input $when `
    -Message 'When would you like to restart?' `
    -Buttons (New-BillboardButton 'Schedule restart' -Value schedule -Style Primary)
```

The box accepts `in 30 minutes`, `tonight 9 PM`, `tomorrow 7:30 AM`, `next tue 3:00pm`, `Saturday, 2pm`, `8:00 PM`
and similar (local time). As the user types, a line under the box confirms the time ("Restarts tomorrow at
7:30 AM") or explains the problem, and Primary buttons stay disabled until the time is valid (at least
`-MinLeadMinutes` from now, up to the end of the `-MaxDays`th day). The result carries the parsed time as
`RestartAt` (ISO 8601 local, e.g. `2026-12-21T15:14:00-05:00`).

### Result Object

```json
{
  "Button": "Submit",
  "Value": "submit",
  "Index": 0,
  "Input": "typed response",
  "Dismissed": false,
  "Timeout": false,
  "Defer": null,
  "Timestamp": "2026-04-07T23:41:07Z"
}
```

---

## 🎨 Notification Types

| Type | Color | Default Timeout | Use Case |
|------|-------|:-:|-------------|
| 🔵 **Info** | Blue `#2E71B8` | 10s | Software updates, policy changes, FYI notices |
| 🟡 **Warn** | Amber `#C49A2A` | 10s | Low disk space, certificate expiry, non-urgent issues |
| 🟠 **Alert** | Orange `#D4782E` | 15s | Password expiring, compliance deadlines |
| 🔴 **Critical** | Red `#DA5657` | none | Security incidents, endpoint protection disabled |
| 🔷 **Question** | Blue `#2E71B8` | none | Restart required, user decision needed |

Each type has:
- Dedicated **color scheme** (badge, border, accent, card background)
- Unique **badge icon** (info circle, triangle alert, bell, octagon X, help circle)
- Built-in or custom **illustration** from a local file or public HTTPS PNG/JPG/GIF (GIFs render their first frame)
- **Toast** (bottom-right, non-intrusive) and **modal** (centered, full-screen backdrop) modes
- Automatic **Arabic and right-to-left layout** for titles, messages, input, and buttons
- **Light**, **dark**, and animated painting-inspired `StarryNight`, `WaterLilies`, and `GreatWave` themes
- Optional required or multiline **modal user input**, returned as `BillboardResult.Input`

### Toast Options

These options apply to the non-modal toast only and are ignored for modals. Every default reproduces the original toast.

| Parameter / CLI flag | Default | Effect |
|---|---|---|
| `-ButtonLayout Stacked\|Compact` / `--button-layout` | `Stacked` | `Compact` uses sentence-case, ~32 px buttons: the primary button gets a full-width row and the rest sit side by side below it (or everything shares one row when it fits). |
| `-Width <int>` / `--width` | `420` | Toast width in DIPs (240–1200). |
| `-ShowInTaskbar` / `--show-in-taskbar` | off | Gives the toast a taskbar button (titled with the notification title). The toast still never takes focus. |
| `-FlashTaskbar` / `--flash-taskbar` | off | Flashes the taskbar button four times (`FLASHW_TRAY`), then leaves it highlighted, when the toast appears and once more when `-TopmostFrom` is reached. Never flashes repeatedly. Needs `-ShowInTaskbar` to be visible; a click on the toast stops the flash. |
| `-TopmostSeconds <int>` / `--topmost-seconds` | `-1` | `-1` topmost until closed, `0` never topmost, `N` topmost for N seconds then released. |
| `-ReleaseTopmostOnForeground` / `--release-topmost-on-foreground` | off | Drops topmost when another process takes the foreground. Stops applying once the `-TopmostFrom` raise has fired. |
| `-Monitor Primary\|Foreground` / `--monitor` | `Primary` | `Foreground` places the toast bottom-right on the monitor holding the foreground window (primary if there is none). |
| `-CountdownTo <DateTime>` / `--countdown-to <iso>` | none | `{remaining}` in the message is rendered as `m:ss` and refreshed live. At the target the toast stays and shows `0:00`; the calling script decides what happens next. |
| `-TopmostFrom <DateTime>` / `--topmost-from <iso>` | none | Sets topmost at that instant (for example T-2 minutes), superseding a pending `-TopmostSeconds` release. A time already in the past makes the toast topmost immediately. |

Header and identity options (toast and modal): `-HeaderLabel <text>` replaces the type label (for example `LISS Technologies`), `-FooterText <text>` replaces the footer line (default: "Sent by <brand>. Contact <brand> support ..."), `-BrandBadge` shows the brand logo in the header badge instead of the type glyph, and `-AppIconPath <path>` sets a custom `.ico`/`.png` for the window and taskbar icon (default: the built-in LISS mark). Toasts no longer show the dimmed header logo; modals keep it unless `-BrandBadge` is set. A toast grows to fit its content up to the work-area height; the message scrolls only when it still does not fit, and the buttons stay visible.

### Modern design

`-Design Modern` (CLI `--design modern`) switches a card to the revised look; the default `Classic` is unchanged. Modern uses Segoe UI Variable everywhere (no monospace), a fixed type scale (dialog title 24 px, card title 17 px, body 15/13.5 px), a capped text column (about 410 px on dialogs, 300 px on cards), paragraph spacing instead of blank-line gaps, and sentence-case buttons sized to their content with a hierarchy: `Primary` is filled, `Ghost` is outlined, `Link` is an accent text link.

| Parameter | Effect |
|---|---|
| `-Illustration restart` / any built-in or file | The leading visual: a 120 px column on dialogs, a 46 px icon on cards and notices. Default is the type glyph; `none` removes it. `restart` is a built-in clock-and-arrow vector. |
| `-CountdownRing` | With `-CountdownTo`: a ring with the live `m:ss` in the leading slot (warning colour). |
| `-TitleAside <text>` | Small muted label right-aligned on the title line (for example `Reminder 2`). |
| `-Hint <text>` | Muted line under the input (or under the body when there is no input). |
| `-Note <text>` | Muted note under the hint on dialogs; italic under the buttons on cards. |
| `-FooterText <text>` | Dialogs: support text in the footer row, left of the primary button. Cards: a muted line at the bottom. No default footer text, and no extra brand caption. |
| `New-BillboardButton -Style Link` | Accent text link (renders as `Ghost` in Classic). |

On a dialog the buttons sit bottom-right in the footer row (links first, filled primary last); on cards they sit in one row under the text with links below.

`DateTime` values without a time zone are local time. On the command line and in JSON, use ISO-8601 (`2026-12-18T09:55:00-05:00`, or `...Z`). The ✕ button still returns the normal `Dismissed` result.

```powershell
$deadline = (Get-Date).AddMinutes(10)
$toast = New-BillboardNotification Warn 'Restart required' 'Restarting in **{remaining}**.' `
    -Width 380 -ShowInTaskbar -FlashTaskbar -TopmostSeconds 0 `
    -ReleaseTopmostOnForeground -Monitor Foreground `
    -CountdownTo $deadline -TopmostFrom $deadline.AddMinutes(-2)
Request-Billboard $toast
```

> [!NOTE]
> Message text supports `**bold**`, `*italic*`, `` `code` ``, `- bullets`, `[links](https://...)`, and bare HTTPS URLs. Markdown images render as safe `[Image: alt text]`; they never fetch content.

---

## ⚙️ Exe Host

For SYSTEM/ServiceUI scenarios where the notification must appear in the user's desktop session:

```bash
# Basic toast
Billboard.exe --type info --title "Update" --message "New version available"

# Modal with buttons, defer, and pipe for IPC
Billboard.exe --type question --title "Restart?" --message "Save work" \
  --buttons "Restart Now:restart:primary;Later:snooze:ghost:defer=4h" \
  --modal --pipe Billboard.abc123

# Toast with taskbar button, live countdown, and a topmost raise 2 minutes before the deadline
Billboard.exe --type warn --title "Restart required" --message "Restarting in **{remaining}**." \
  --width 380 --show-in-taskbar --flash-taskbar --topmost-seconds 0 --monitor foreground \
  --countdown-to 2026-12-18T09:55:00-05:00 --topmost-from 2026-12-18T09:53:00-05:00

# Exit codes: 0=button clicked, 1=dismissed, 2=timeout, 100=error
```

The PowerShell module handles this automatically with `-AsUser`:

```powershell
# From a SYSTEM-context script (e.g., Intune remediation, N-central automation)
Show-Billboard $notification -AsUser
$result = Request-Billboard $notification -AsUser
```

For `-AsUser`, the module serializes the complete CLI argument vector into one
Base64 `--payload` token before invoking ServiceUI. This avoids reparsing
notification text at the `Start-Process → ServiceUI.exe → Billboard.exe`
boundaries and preserves spaces, line breaks, quotes, punctuation, Unicode, and
trailing backslashes.

## 🍎 macOS Native Host

The native macOS implementation lives in `src/LISSTech.Billboard.Mac`. It uses SwiftUI/AppKit on macOS 13 or newer and implements the same notification types, modal/toast layouts, input, RTL text, safe rich text and artwork, and painting-inspired themes without shipping a .NET runtime.

Install the signed package to place:

- `/Applications/LISSTech Billboard.app`
- `/usr/local/bin/lisstech-billboard-rmm`

Configuration is JSON. Keys may be camel case, snake case, or Pascal case; enum values are case-insensitive. `defer` is expressed in seconds.

```json
{
  "type": "question",
  "title": "Restart required",
  "message": "A security update is ready. Save your work.",
  "modal": true,
  "theme": "starryNight",
  "illustration": "https://cdn.example.com/restart.png",
  "branding": {
    "name": "Contoso IT",
    "logo": "/Library/Contoso/logo.png"
  },
  "input": {
    "label": "Reason",
    "placeholder": "Optional note",
    "maxLength": 500
  },
  "buttons": [
    { "label": "Restart now", "value": "restart", "style": "primary" },
    { "label": "Later", "value": "defer", "style": "ghost", "defer": 14400 }
  ]
}
```

Run directly in the logged-in user session:

```bash
"/Applications/LISSTech Billboard.app/Contents/MacOS/LISSTechBillboardMac" \
  --config /path/to/notification.json
```

Run from an RMM agent or LaunchDaemon executing as root:

```bash
result="$(/usr/local/bin/lisstech-billboard-rmm \
  --config /path/to/notification.json \
  --wait-seconds 3600)"
status=$? # 0=button, 1=dismissed, 2=timeout, 100=error
```

The helper resolves the active console user, launches the app in that user's bootstrap namespace, and returns the result through a root-created FIFO owned only by that user. It fails closed when no interactive console user exists. Result JSON uses lowercase keys and includes `button`, `value`, `index`, `input`, `dismissed`, `timeout`, `defer`, and `timestamp`.

For stdin automation, pass `--json`. For argument-safe transport, pass Base64 JSON with `--payload`.

---


## 🔨 Building

Requires: [just](https://github.com/casey/just), .NET SDK (targets .NET Framework 4.7.2).

```bash
just              # list all recipes
just build        # 🔨 build DLL + exe (Debug)
just test         # 🧪 run Windows xUnit tests
just smoke        # 🔍 visual smoke test — 20 variants via PS module
just release      # 🚀 test → build Release → sign (EV cert)
just publish      # 📤 release + publish to PSGallery
just bump         # 🔖 bump CalVer (YY.DOY.patch)
just clean        # 🧹 remove Release/ and obj/
```

Native macOS builds require macOS 13+, Xcode Command Line Tools, and Swift 5.9+:

```bash
just mac-test                       # Swift contract tests
VERSION=1.0.0 just mac-build        # universal arm64 + x86_64 app/helper
just mac-package 1.0.0              # installer package
scripts/notarize-macos.sh Release/macOS/LISSTech-Billboard-1.0.0.pkg
```

`mac-build` uses ad-hoc signing for local testing. Set `MACOS_APP_IDENTITY` to a Developer ID Application certificate and `MACOS_INSTALLER_IDENTITY` to a Developer ID Installer certificate for distribution. Notarization accepts `MACOS_NOTARY_PROFILE`, or `APPLE_ID`, `APPLE_TEAM_ID`, and `APPLE_APP_PASSWORD`.

### Release Pipeline

```mermaid
%%{init: {'theme': 'base', 'themeVariables': {'fontFamily': 'monospace', 'fontSize': '13px', 'primaryBorderColor': '#000', 'lineColor': '#000'}}}%%
graph LR
    A["🧪 test"] --> B["📦 assemble"]
    B --> C["🔏 sign"]
    C --> D["🚀 release"]
    D --> E["📤 PSGallery"]

    classDef mint fill:#4ECDC4,stroke:#000,stroke-width:2px,color:#000,font-weight:bold
    classDef blue fill:#2E71B8,stroke:#000,stroke-width:2px,color:#fff,font-weight:bold
    classDef amber fill:#C49A2A,stroke:#000,stroke-width:2px,color:#000,font-weight:bold
    classDef red fill:#DA5657,stroke:#000,stroke-width:2px,color:#fff,font-weight:bold
    classDef green fill:#C7F464,stroke:#000,stroke-width:2px,color:#000,font-weight:bold

    class A mint
    class B blue
    class C amber
    class D red
    class E green
```

### Module Output

```
📦 Release/LISSTech.Billboard/
├── 📂 Assembly/
│   ├── 📦 LISSTech.Billboard.dll
│   ├── 📦 System.Text.Json.dll
│   └── 📦 (dependency DLLs)
├── 📂 Bin/
│   ├── 🖥️ Billboard.exe
│   ├── ⚙️ Billboard.exe.config
│   └── 🔑 ServiceUI.exe
├── 📄 LISSTech.Billboard.psd1
└── 📄 LISSTech.Billboard.psm1
```

### Environment Variables

Configure via `.env` file (see `.env.example`):

| Variable | Required | Description |
|----------|:--------:|-------------|
| `BILLBOARD_SIGNING_PROVIDER` | ⬜ | `certificate` (default; EV certificate in the Windows store) or `artifact-signing` (Azure Artifact Signing). |
| `CODE_SIGNING_CERTIFICATE_THUMBPRINT` | ⬜ | SHA-1 thumbprint from Windows certificate store (`certificate` provider). Omit to skip signing. |
| `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET` | ⬜ | Service principal with the *Artifact Signing Certificate Profile Signer* role on the `liss-public-trust` profile (`artifact-signing` provider). |
| `PSGALLERY_API_KEY` | ⬜ | NuGet API key for [PSGallery](https://www.powershellgallery.com/account/apikeys). Required for `just publish`. |
| `MACOS_APP_IDENTITY` | ⬜ | Developer ID Application identity used for the native app and helper. |
| `MACOS_INSTALLER_IDENTITY` | ⬜ | Developer ID Installer identity used for the `.pkg`. |
| `MACOS_NOTARY_PROFILE` | ⬜ | `notarytool` keychain profile; preferred over Apple ID environment variables. |
| `MACOS_KEYCHAIN` | ⬜ | Path to the local keychain that stores the notary profile; no password or key material is exported. |

### Forgejo Signed Packages

The manual `release-sign` workflow builds the same immutable commit on two repository-scoped, capacity-one host runners:

| Package | Runner labels | Local signing material |
|---------|---------------|------------------------|
| Windows | `windows`, `billboard-windows-CST-ISLAB-PC3` | LISS Authenticode certificate in the Windows certificate store; the runner exposes only `CODE_SIGNING_CERTIFICATE_THUMBPRINT`. The hardware-token PIN must never be stored in Forgejo or a runner environment variable. |
| macOS | `macos`, `billboard-macos-CST-ISLAB-MAC2` | Developer ID Application and Installer identities in `/Users/ltac-ci/Library/Keychains/lisstech-release.keychain-db`, plus the `ltac-notary` notarytool profile. No certificate, private key, P12, Apple password, or notary credential is exported to Forgejo. |

Dispatch `.forgejo/workflows/release-sign.yml` from protected `trunk` or a protected `v*` tag. Supply the full commit object ID as `expected_commit` and the exact `ModuleVersion` as `version`. Both jobs reject a mismatched ref, commit, version, host, or signing identity; verify the signatures and timestamp/notarization before uploading 30-day artifacts and SHA-256 checksums.

#### Windows signing providers

`release-sign` takes a `signing_provider` input (default `certificate`):

| Provider | What signs | Requirements |
|----------|------------|--------------|
| `certificate` | `signtool`/`Set-AuthenticodeSignature` with the EV certificate in the runner's store (the fallback path). | `CODE_SIGNING_CERTIFICATE_THUMBPRINT` on the runner. |
| `artifact-signing` | `signtool` + `Azure.CodeSigning.Dlib.dll` against Azure Artifact Signing account `liss-codesigning`, profile `liss-public-trust` (East US), RFC 3161 timestamp `http://timestamp.acs.microsoft.com`. | Forgejo secrets `AZURE_TENANT_ID`, `AZURE_CLIENT_ID`, `AZURE_CLIENT_SECRET`; the .NET runtime named by the dlib (currently .NET 10, x64) installed on the runner. |

`artifact-signing` signs `LISSTech.Billboard.dll`, `Billboard.exe`, `LISSTech.Billboard.psd1` and `LISSTech.Billboard.psm1` (signtool signs PowerShell files through the PowerShell SIP). `Bin/ServiceUI.exe` is a vendor binary and keeps Microsoft's signature. `scripts/artifact-signing/Install-ArtifactSigningTools.ps1` pins and hash-verifies the SignTool and dlib NuGet packages; `scripts/artifact-signing/metadata.json` names the account and profile. Artifact Signing certificates live for three days, so the timestamp is what keeps signatures valid; the workflow rejects any file that is not `Valid` and timestamped, or whose signer is not `CN=LISS Technologies LLC` (the validated legal entity; one variable, `ARTIFACT_SIGNING_EXPECTED_CN`, in the workflow) issued by `Microsoft ID Verified CS`. Note the signer name differs from the EV certificate's `CN=LISS Consulting Corp.`.

Runner state is isolated under `C:\ForgejoRunners\billboard-windows` and `/Users/ltac-ci/ForgejoRunners/billboard-macos`. Restart the services with `Restart-Service LISSTechBillboardForgejoRunner` on Windows and `sudo launchctl kickstart -k system/com.lisstech.forgejo-runner.billboard` on macOS. Rotating a runner token requires deleting its `.runner` file, issuing a replacement repository-scoped registration in Forgejo, and restarting only that platform's service. Unlock the dedicated macOS keychain locally after a host reboot; do not automate that password through Forgejo.

---

## 📁 Project Structure

```
📦 LISSTech.Billboard
├── 📂 src/
│   ├── 📂 LISSTech.Billboard/               # 📦 Class library (DLL)
│   │   ├── 🎯 BillboardService.cs            #   Static Show() API + WPF lifecycle
│   │   ├── 📂 Models/                        #   BillboardConfig, ButtonDefinition, BrandingConfig, BillboardResult
│   │   ├── 📂 Services/                      #   CliParser, PipeServer, MarkdownParser, ImageService
│   │   ├── 📂 Controls/                      #   NotificationCard (WPF UserControl)
│   │   ├── 📂 Views/                         #   ToastWindow, ModalWindow
│   │   ├── 📂 Themes/                        #   Colors.xaml, Typography.xaml, Buttons.xaml
│   │   ├── 📂 Assets/Icons.xaml              #   Badge icon geometries
│   │   ├── 📂 Assets/Fonts/                  #   Inter font family (TTF)
│   │   ├── 📂 Assets/Illustrations/          #   Per-type illustrations (dark + light PNGs)
│   │   └── 📂 Assets/Brand/                  #   LISS logo
│   ├── 📂 LISSTech.Billboard.Host/          # 🖥️ Thin Windows exe host
│   │   └── 🎯 Program.cs                     #   CLI → BillboardService.Show() → pipe
│   └── 📂 LISSTech.Billboard.Mac/           # 🍎 Native SwiftUI app and root RMM helper
│       ├── 📂 Sources/                        #   Shared core, app, helper
│       └── 📂 Tests/                          #   macOS XCTest contracts
├── 📂 tests/
│   └── 📂 LISSTech.Billboard.Tests/         # 🧪 Windows xUnit tests
├── 📂 vendor/                                # 🔑 ServiceUI.exe
├── 📂 scripts/                               # 🛠️ Screenshot and macOS build/package/notarize scripts
├── 📄 LISSTech.Billboard.psm1               # 🎮 PowerShell module script
├── 📄 LISSTech.Billboard.psd1               # 📋 PowerShell module manifest
├── 📄 justfile                               # 🔨 Build recipes
├── 📄 .env.example                           # 🔐 Environment variable template
└── 📄 CLAUDE.md                              # 🤖 AI coding instructions
```

---

## 🔒 Safety & Signing

| Measure | Details |
|---------|---------|
| 🔏 **EV code signing** | DLL, exe, psm1, and psd1 are signed with a LISS Consulting EV certificate via DigiCert |
| 🛡️ **No focus theft** | Toasts use `WS_EX_NOACTIVATE` — they appear without stealing focus from the active window |
| 🔒 **Internal pipe** | `PipeName` is `internal` — only the exe host can set it, not external callers |
| 🍎 **macOS user bridge** | Root creates a mode-0600 FIFO owned by the active console user; the GUI verifies FIFO type and ownership before writing. |
| 📋 **Rich text safe** | Only HTTP/HTTPS links become clickable; Markdown images render alt text and never fetch |
| 🖼️ **Remote image limits** | Public HTTPS only; private/local networks, credentials, redirects to blocked hosts, non-PNG/JPG/GIF data, files over 8 MB, oversized dimensions, and excessive GIF frames are rejected |

---

<p align="center">
  <a href="https://www.powershellgallery.com/packages/LISSTech.Billboard"><img src="https://img.shields.io/powershellgallery/dt/LISSTech.Billboard?style=for-the-badge&label=Downloads&color=C7F464&labelColor=000" alt="Downloads"></a>
  <img src="https://img.shields.io/powershellgallery/v/LISSTech.Billboard?style=for-the-badge&label=CalVer&color=FF6B9D&labelColor=000" alt="CalVer">
  <img src="https://img.shields.io/badge/Code_Signed-EV_Certificate-4ECDC4?style=for-the-badge&labelColor=000" alt="Signed">
  <br/><br/>
  <img src="docs/assets/brand/billboard-icon.png" alt="Billboard" width="36" height="36">
  <br/>
  <sub><strong>LISS Consulting, Corp.</strong> · <em>Endpoint notifications that don't suck.</em></sub>
  <br/>
  <sub><a href="https://storyset.com">Illustrations by Storyset</a></sub>
</p>
