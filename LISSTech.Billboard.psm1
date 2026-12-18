$script:BinDir = Join-Path $PSScriptRoot 'Bin'
$script:BillboardExe = Join-Path $script:BinDir 'Billboard.exe'
$script:ServiceUIExe = Join-Path $script:BinDir 'ServiceUI.exe'

# ── Builder Cmdlets ──────────────────────────────────────────────────────────

function New-BillboardButton {
    [CmdletBinding()]
    [OutputType([LISSTech.Billboard.Models.ButtonDefinition])]
    param(
        [Parameter(Mandatory, Position = 0)]
        [string]$Label,

        [Parameter(Mandatory)]
        [string]$Value,

        [ValidateSet('Ghost', 'Primary', 'Danger', 'Link')]
        [string]$Style = 'Ghost',

        [string]$Defer
    )

    $button = [LISSTech.Billboard.Models.ButtonDefinition]::new()
    $button.GetType().GetProperty('Label').SetValue($button, $Label)
    $button.GetType().GetProperty('Value').SetValue($button, $Value)
    $button.GetType().GetProperty('Style').SetValue($button, [LISSTech.Billboard.Models.ButtonStyle]::$Style)

    if ($PSBoundParameters.ContainsKey('Defer') -and $Defer) {
        $button.GetType().GetProperty('Defer').SetValue($button, (ConvertTo-DeferTimeSpan $Defer))
    }

    return $button
}

function New-BillboardBranding {
    [CmdletBinding()]
    [OutputType([LISSTech.Billboard.Models.BrandingConfig])]
    param(
        [Parameter(Mandatory, Position = 0)]
        [string]$Name,

        [string]$Logo
    )

    $branding = [LISSTech.Billboard.Models.BrandingConfig]::new()
    $branding.GetType().GetProperty('Name').SetValue($branding, $Name)
    if ($PSBoundParameters.ContainsKey('Logo') -and $Logo) {
        $branding.GetType().GetProperty('Logo').SetValue($branding, $Logo)
    }

    return $branding
}

function New-BillboardInput {
    [CmdletBinding()]
    [OutputType([LISSTech.Billboard.Models.InputDefinition])]
    param(
        # Defaults to 'Response', or 'Restart time' for -Kind RestartTime.
        [ValidateNotNullOrEmpty()]
        [string]$Label,

        [string]$Placeholder,

        [string]$DefaultValue,

        [switch]$Required,

        [switch]$Multiline,

        [ValidateRange(1, 10000)]
        [int]$MaxLength = 1024,

        # Text (default) or RestartTime: a day and time validated live as the user types (Modern design).
        # A RestartTime result carries RestartAt: the parsed time, ISO 8601 local.
        [Alias('InputKind')]
        [ValidateSet('Text', 'RestartTime')]
        [string]$Kind = 'Text',

        # RestartTime: earliest time, minutes from now.
        [ValidateRange(0, 1440)]
        [int]$MinLeadMinutes = 15,

        # RestartTime: latest time, days from now (to the end of that day).
        [ValidateRange(1, 60)]
        [int]$MaxDays = 7,

        # RestartTime: hour (0-23) of the suggested time when no DefaultValue is given.
        [ValidateRange(0, 23)]
        [int]$DefaultHour = 20
    )

    if ($PSBoundParameters.ContainsKey('DefaultValue') -and $DefaultValue.Length -gt $MaxLength) {
        throw 'DefaultValue cannot exceed MaxLength.'
    }

    if (-not $PSBoundParameters.ContainsKey('Label')) {
        $Label = if ($Kind -eq 'RestartTime') { 'Restart time' } else { 'Response' }
    }

    $definition = [LISSTech.Billboard.Models.InputDefinition]::new()
    $definition.GetType().GetProperty('Label').SetValue($definition, $Label)
    $definition.GetType().GetProperty('Required').SetValue($definition, [bool]$Required)
    $definition.GetType().GetProperty('Multiline').SetValue($definition, [bool]$Multiline)
    $definition.GetType().GetProperty('MaxLength').SetValue($definition, $MaxLength)
    $definition.GetType().GetProperty('Kind').SetValue($definition, [LISSTech.Billboard.Models.InputKind]$Kind)
    $definition.GetType().GetProperty('MinLeadMinutes').SetValue($definition, $MinLeadMinutes)
    $definition.GetType().GetProperty('MaxDays').SetValue($definition, $MaxDays)
    $definition.GetType().GetProperty('DefaultHour').SetValue($definition, $DefaultHour)
    if ($PSBoundParameters.ContainsKey('Placeholder')) {
        $definition.GetType().GetProperty('Placeholder').SetValue($definition, $Placeholder)
    }
    if ($PSBoundParameters.ContainsKey('DefaultValue')) {
        $definition.GetType().GetProperty('DefaultValue').SetValue($definition, $DefaultValue)
    }

    return $definition
}

function New-BillboardNotification {
    [CmdletBinding()]
    [OutputType([LISSTech.Billboard.Models.BillboardConfig])]
    param(
        [Parameter(Mandatory, Position = 0)]
        [ValidateSet('Info', 'Warn', 'Alert', 'Critical', 'Question')]
        [string]$Type,

        [Parameter(Mandatory, Position = 1)]
        [string]$Title,

        [Parameter(Mandatory, Position = 2)]
        [string]$Message,

        [LISSTech.Billboard.Models.ButtonDefinition[]]$Buttons,

        [LISSTech.Billboard.Models.BrandingConfig]$Branding,

        [Alias('Input')]
        [LISSTech.Billboard.Models.InputDefinition]$ResponseInput,

        [ValidateSet('Auto', 'Light', 'Dark', 'StarryNight', 'WaterLilies', 'GreatWave')]
        [string]$Theme = 'Auto',

        [int]$Timeout,

        [switch]$Modal,

        [string]$Illustration,

        # Modern design options.
        [ValidateSet('Classic', 'Modern')]
        [string]$Design,

        [string]$TitleAside,

        [string]$Hint,

        [string]$Note,

        [switch]$CountdownRing,

        # Header / identity options.
        [string]$HeaderLabel,

        [string]$FooterText,

        [switch]$BrandBadge,

        [string]$AppIconPath,

        # Toast-only options (ignored for modal notifications).
        [ValidateSet('Stacked', 'Compact')]
        [string]$ButtonLayout,

        [ValidateRange(240, 1200)]
        [int]$Width,

        [switch]$ShowInTaskbar,

        [switch]$FlashTaskbar,

        [ValidateRange(-1, [int]::MaxValue)]
        [int]$TopmostSeconds,

        [switch]$ReleaseTopmostOnForeground,

        [ValidateSet('Primary', 'Foreground')]
        [string]$Monitor,

        [DateTime]$CountdownTo,

        [DateTime]$TopmostFrom
    )

    $buttonList = [System.Collections.Generic.List[LISSTech.Billboard.Models.ButtonDefinition]]::new()
    if ($Buttons) {
        foreach ($b in $Buttons) { $buttonList.Add($b) }
    }

    $config = [LISSTech.Billboard.Models.BillboardConfig]::new()
    $config.GetType().GetProperty('Type').SetValue($config, [LISSTech.Billboard.Models.NotificationType]::$Type)
    $config.GetType().GetProperty('Title').SetValue($config, $Title)
    $config.GetType().GetProperty('Message').SetValue($config, $Message)
    $config.GetType().GetProperty('Modal').SetValue($config, [bool]($Modal -or $ResponseInput))
    $config.GetType().GetProperty('Theme').SetValue($config, [LISSTech.Billboard.Models.ThemeMode]::$Theme)
    $config.GetType().GetProperty('Buttons').SetValue($config, $buttonList)

    if ($PSBoundParameters.ContainsKey('Timeout')) {
        $config.GetType().GetProperty('Timeout').SetValue($config, [Nullable[int]]$Timeout)
    }

    if ($Branding) {
        $config.GetType().GetProperty('Branding').SetValue($config, $Branding)
    }
    if ($ResponseInput) {
        $config.GetType().GetProperty('Input').SetValue($config, $ResponseInput)
    }


    if ($PSBoundParameters.ContainsKey('Illustration') -and $Illustration) {
        $config.GetType().GetProperty('Illustration').SetValue($config, $Illustration)
    }

    if ($PSBoundParameters.ContainsKey('Design')) {
        $config.GetType().GetProperty('Design').SetValue($config, [LISSTech.Billboard.Models.BillboardDesign]::$Design)
    }
    if ($PSBoundParameters.ContainsKey('TitleAside') -and $TitleAside) {
        $config.GetType().GetProperty('TitleAside').SetValue($config, $TitleAside)
    }
    if ($PSBoundParameters.ContainsKey('Hint') -and $Hint) {
        $config.GetType().GetProperty('Hint').SetValue($config, $Hint)
    }
    if ($PSBoundParameters.ContainsKey('Note') -and $Note) {
        $config.GetType().GetProperty('Note').SetValue($config, $Note)
    }
    if ($CountdownRing) {
        $config.GetType().GetProperty('CountdownRing').SetValue($config, $true)
    }
    if ($PSBoundParameters.ContainsKey('HeaderLabel') -and $HeaderLabel) {
        $config.GetType().GetProperty('HeaderLabel').SetValue($config, $HeaderLabel)
    }
    if ($PSBoundParameters.ContainsKey('FooterText') -and $FooterText) {
        $config.GetType().GetProperty('FooterText').SetValue($config, $FooterText)
    }
    if ($BrandBadge) {
        $config.GetType().GetProperty('BrandBadge').SetValue($config, $true)
    }
    if ($PSBoundParameters.ContainsKey('AppIconPath') -and $AppIconPath) {
        $config.GetType().GetProperty('AppIconPath').SetValue($config, $AppIconPath)
    }
    if ($PSBoundParameters.ContainsKey('ButtonLayout')) {
        $config.GetType().GetProperty('ButtonLayout').SetValue($config, [LISSTech.Billboard.Models.ToastButtonLayout]::$ButtonLayout)
    }
    if ($PSBoundParameters.ContainsKey('Width')) {
        $config.GetType().GetProperty('Width').SetValue($config, $Width)
    }
    if ($ShowInTaskbar) {
        $config.GetType().GetProperty('ShowInTaskbar').SetValue($config, $true)
    }
    if ($FlashTaskbar) {
        $config.GetType().GetProperty('FlashTaskbar').SetValue($config, $true)
    }
    if ($PSBoundParameters.ContainsKey('TopmostSeconds')) {
        $config.GetType().GetProperty('TopmostSeconds').SetValue($config, $TopmostSeconds)
    }
    if ($ReleaseTopmostOnForeground) {
        $config.GetType().GetProperty('ReleaseTopmostOnForeground').SetValue($config, $true)
    }
    if ($PSBoundParameters.ContainsKey('Monitor')) {
        $config.GetType().GetProperty('Monitor').SetValue($config, [LISSTech.Billboard.Models.ToastMonitor]::$Monitor)
    }
    if ($PSBoundParameters.ContainsKey('CountdownTo')) {
        $config.GetType().GetProperty('CountdownTo').SetValue($config, [Nullable[DateTime]]$CountdownTo)
    }
    if ($PSBoundParameters.ContainsKey('TopmostFrom')) {
        $config.GetType().GetProperty('TopmostFrom').SetValue($config, [Nullable[DateTime]]$TopmostFrom)
    }

    return $config
}

# ── Action Cmdlets ───────────────────────────────────────────────────────────

function Show-Billboard {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory, Position = 0)]
        [LISSTech.Billboard.Models.BillboardConfig]$Notification,

        [switch]$AsUser,
        [switch]$PassThru
    )

    if ($AsUser -and (Test-IsSystem)) {
        $existingIds = @(Get-Process -Name 'Billboard' -ErrorAction SilentlyContinue |
            Select-Object -ExpandProperty Id)
        $cliArgs = ConvertTo-CliArgs $Notification
        $exe, $cliArgs = Resolve-AsUserCommand $cliArgs -NoWait

        $quotedArgs = $cliArgs | ForEach-Object { if ($_ -match '\s') { "`"$_`"" } else { $_ } }
        $serviceUiProcess = Start-Process -FilePath $exe -ArgumentList $quotedArgs -NoNewWindow -PassThru

        if (-not $serviceUiProcess.WaitForExit(15000)) {
            throw 'ServiceUI did not finish launching Billboard within 15 seconds.'
        }

        $billboardProcess = $null
        $launchDeadline = [DateTime]::UtcNow.AddSeconds(10)
        do {
            $billboardProcess = Get-Process -Name 'Billboard' -ErrorAction SilentlyContinue |
                Where-Object { $_.Id -notin $existingIds -and $_.SessionId -ne 0 } |
                Select-Object -First 1
            if (-not $billboardProcess) { Start-Sleep -Milliseconds 100 }
        } while (-not $billboardProcess -and [DateTime]::UtcNow -lt $launchDeadline)

        if (-not $billboardProcess) {
            throw "ServiceUI did not create Billboard in an interactive user session (exit code $($serviceUiProcess.ExitCode)). Ensure a user is logged on and can read the module directory."
        }

        if ($PassThru) { return $billboardProcess }
        return
    }
    if ($AsUser -and [System.Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0) {
        throw '-AsUser requires LocalSystem when called from a non-interactive RMM session.'
    }


    if ($PassThru) {
        Write-Warning '-PassThru is only supported when -AsUser routes through ServiceUI from SYSTEM. Showing notification synchronously.'
    }

    [LISSTech.Billboard.BillboardService]::Show($Notification)
}

function Request-Billboard {
    [CmdletBinding()]
    [OutputType([LISSTech.Billboard.Models.BillboardResult])]
    param(
        [Parameter(Mandatory, Position = 0)]
        [LISSTech.Billboard.Models.BillboardConfig]$Notification,

        [switch]$AsUser
    )

    if ($AsUser -and (Test-IsSystem)) {
        $pipeName = New-BillboardPipeName
        $Notification.GetType().GetProperty('PipeName', [System.Reflection.BindingFlags]'NonPublic,Instance').SetValue($Notification, $pipeName)

        $cliArgs = ConvertTo-CliArgs $Notification
        $exe, $cliArgs = Resolve-AsUserCommand $cliArgs

        $quotedArgs = $cliArgs | ForEach-Object { if ($_ -match '\s') { "`"$_`"" } else { $_ } }
        $process = Start-Process -FilePath $exe -ArgumentList $quotedArgs -NoNewWindow -PassThru

        if ($process.WaitForExit(2000)) {
            throw "ServiceUI exited before Billboard connected (exit code $($process.ExitCode)). Ensure a user is logged on and can read the module directory."
        }

        $pipeTimeoutSeconds = if ($Notification.EffectiveTimeout -gt 0) {
            $Notification.EffectiveTimeout + 30
        } else {
            0
        }
        try {
            return Read-BillboardPipe -PipeName $pipeName -TimeoutSeconds $pipeTimeoutSeconds
        } catch {
            if (-not $process.HasExited -and -not $process.WaitForExit(15000)) {
                $process.Kill()
                $process.WaitForExit()
            }

            $exitCode = $process.ExitCode
            if ($exitCode -eq 100) {
                throw "Billboard exited with error (exit code 100). Pipe read also failed: $_"
            }
            if ($exitCode -notin @(0, 1, 2)) {
                throw "ServiceUI failed to run Billboard in the interactive user session (exit code $exitCode). Pipe read also failed: $_"
            }
            return [LISSTech.Billboard.Models.BillboardResult]::FromDismiss()
        }
    }
    if ($AsUser -and [System.Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0) {
        throw '-AsUser requires LocalSystem when called from a non-interactive RMM session.'
    }


    return [LISSTech.Billboard.BillboardService]::Show($Notification)
}

# ── Deferral ─────────────────────────────────────────────────────────────────

function Register-BillboardDeferral {
    [CmdletBinding()]
    param(
        [Parameter(Mandatory)]
        [string]$ScriptPath,

        [Parameter(Mandatory)]
        [TimeSpan]$Delay,

        [string]$TaskNamePrefix = 'LISSTech.Billboard.Defer'
    )

    $taskName = "${TaskNamePrefix}.$([guid]::NewGuid().ToString('N').Substring(0, 8))"
    $triggerTime = (Get-Date).Add($Delay)

    $trigger = New-ScheduledTaskTrigger -Once -At $triggerTime
    $action = New-ScheduledTaskAction -Execute 'pwsh.exe' -Argument "-NoProfile -ExecutionPolicy Bypass -File `"$ScriptPath`""
    $settings = New-ScheduledTaskSettingsSet -DeleteExpiredTaskAfter '00:05:00' -AllowStartIfOnBatteries -DontStopIfGoingOnBatteries
    $principal = New-ScheduledTaskPrincipal -UserId 'SYSTEM' -LogonType ServiceAccount -RunLevel Highest

    Register-ScheduledTask -TaskName $taskName -Trigger $trigger -Action $action `
        -Settings $settings -Principal $principal -Force | Out-Null

    Write-Verbose "Deferral scheduled: $taskName at $($triggerTime.ToString('yyyy-MM-dd HH:mm:ss'))"
}

# ── Internal Helpers ─────────────────────────────────────────────────────────

function ConvertTo-DeferTimeSpan {
    [OutputType([TimeSpan])]
    param([Parameter(Mandatory)][string]$Duration)

    $d = $Duration.Trim().ToLower()
    if ($d -match '^(\d+)m$') { return [TimeSpan]::FromMinutes([int]$Matches[1]) }
    if ($d -match '^(\d+)h$') { return [TimeSpan]::FromHours([int]$Matches[1]) }
    if ($d -match '^(\d+)d$') { return [TimeSpan]::FromDays([int]$Matches[1]) }
    throw "Invalid defer duration '$Duration'. Use format: 30m, 1h, 4h, 1d, 7d."
}

function ConvertTo-BillboardInstant {
    [OutputType([string])]
    param([Parameter(Mandatory)][DateTime]$Value)

    # Unspecified-kind values are local wall-clock times; ToUniversalTime treats them as such.
    return $Value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'", [System.Globalization.CultureInfo]::InvariantCulture)
}

function ConvertTo-CliArgs {
    [OutputType([string[]])]
    param([Parameter(Mandatory)][LISSTech.Billboard.Models.BillboardConfig]$Config)

    $cliArgs = [System.Collections.Generic.List[string]]::new()
    $cliArgs.Add('--type');    $cliArgs.Add($Config.Type.ToString().ToLower())
    $cliArgs.Add('--title');   $cliArgs.Add($Config.Title)
    $cliArgs.Add('--message'); $cliArgs.Add($Config.Message)

    if ($null -ne $Config.Timeout) {
        $cliArgs.Add('--timeout'); $cliArgs.Add($Config.Timeout.ToString())
    }
    if ($Config.Modal) { $cliArgs.Add('--modal') }
    if ($Config.Theme -ne [LISSTech.Billboard.Models.ThemeMode]::Auto) {
        $cliArgs.Add('--theme'); $cliArgs.Add($Config.Theme.ToString().ToLower())
    }
    if ($Config.Branding) {
        if ($Config.Branding.Name) {
            $cliArgs.Add('--msp-name'); $cliArgs.Add($Config.Branding.Name)
        }
        if ($Config.Branding.Logo) {
            $cliArgs.Add('--msp-logo'); $cliArgs.Add($Config.Branding.Logo)
        }
    }
    if ($Config.Illustration) {
        $cliArgs.Add('--illustration'); $cliArgs.Add($Config.Illustration)
    }
    if ($Config.Design -ne [LISSTech.Billboard.Models.BillboardDesign]::Classic) {
        $cliArgs.Add('--design'); $cliArgs.Add($Config.Design.ToString().ToLower())
    }
    if ($Config.TitleAside) {
        $cliArgs.Add('--title-aside'); $cliArgs.Add($Config.TitleAside)
    }
    if ($Config.Hint) {
        $cliArgs.Add('--hint'); $cliArgs.Add($Config.Hint)
    }
    if ($Config.Note) {
        $cliArgs.Add('--note'); $cliArgs.Add($Config.Note)
    }
    if ($Config.CountdownRing) { $cliArgs.Add('--countdown-ring') }
    if ($Config.HeaderLabel) {
        $cliArgs.Add('--header-label'); $cliArgs.Add($Config.HeaderLabel)
    }
    if ($Config.FooterText) {
        $cliArgs.Add('--footer-text'); $cliArgs.Add($Config.FooterText)
    }
    if ($Config.BrandBadge) { $cliArgs.Add('--brand-badge') }
    if ($Config.AppIconPath) {
        $cliArgs.Add('--app-icon'); $cliArgs.Add($Config.AppIconPath)
    }
    if ($Config.ButtonLayout -ne [LISSTech.Billboard.Models.ToastButtonLayout]::Stacked) {
        $cliArgs.Add('--button-layout'); $cliArgs.Add($Config.ButtonLayout.ToString().ToLower())
    }
    if ($Config.Width -ne [LISSTech.Billboard.Models.BillboardConfig]::DefaultToastWidth) {
        $cliArgs.Add('--width'); $cliArgs.Add($Config.Width.ToString())
    }
    if ($Config.ShowInTaskbar) { $cliArgs.Add('--show-in-taskbar') }
    if ($Config.FlashTaskbar) { $cliArgs.Add('--flash-taskbar') }
    if ($Config.TopmostSeconds -ne -1) {
        $cliArgs.Add('--topmost-seconds'); $cliArgs.Add($Config.TopmostSeconds.ToString())
    }
    if ($Config.ReleaseTopmostOnForeground) { $cliArgs.Add('--release-topmost-on-foreground') }
    if ($Config.Monitor -ne [LISSTech.Billboard.Models.ToastMonitor]::Primary) {
        $cliArgs.Add('--monitor'); $cliArgs.Add($Config.Monitor.ToString().ToLower())
    }
    if ($null -ne $Config.CountdownTo) {
        $cliArgs.Add('--countdown-to'); $cliArgs.Add((ConvertTo-BillboardInstant $Config.CountdownTo))
    }
    if ($null -ne $Config.TopmostFrom) {
        $cliArgs.Add('--topmost-from'); $cliArgs.Add((ConvertTo-BillboardInstant $Config.TopmostFrom))
    }
    if ($Config.Input) {
        $cliArgs.Add('--input-label'); $cliArgs.Add($Config.Input.Label)
        if ($null -ne $Config.Input.Placeholder) {
            $cliArgs.Add('--input-placeholder'); $cliArgs.Add($Config.Input.Placeholder)
        }
        if ($null -ne $Config.Input.DefaultValue) {
            $cliArgs.Add('--input-default'); $cliArgs.Add($Config.Input.DefaultValue)
        }
        if ($Config.Input.Required) { $cliArgs.Add('--input-required') }
        if ($Config.Input.Multiline) { $cliArgs.Add('--input-multiline') }
        $cliArgs.Add('--input-max-length'); $cliArgs.Add($Config.Input.MaxLength.ToString())
        if ([string]$Config.Input.Kind -ne 'Text') {
            $cliArgs.Add('--input-kind'); $cliArgs.Add(([string]$Config.Input.Kind).ToLowerInvariant())
            $cliArgs.Add('--input-min-lead-minutes'); $cliArgs.Add($Config.Input.MinLeadMinutes.ToString())
            $cliArgs.Add('--input-max-days'); $cliArgs.Add($Config.Input.MaxDays.ToString())
            $cliArgs.Add('--input-default-hour'); $cliArgs.Add($Config.Input.DefaultHour.ToString())
        }
    }
    $pipeName = $Config.GetType().GetProperty('PipeName', [System.Reflection.BindingFlags]'NonPublic,Instance').GetValue($Config)
    if ($pipeName) {
        $cliArgs.Add('--pipe'); $cliArgs.Add($pipeName)
    }
    if ($Config.Buttons.Count -gt 0) {
        $parts = foreach ($btn in $Config.Buttons) {
            $spec = "$($btn.Label):$($btn.Value):$($btn.Style.ToString().ToLower())"
            if ($btn.Defer) {
                $defer = if ($btn.Defer.TotalDays -ge 1) { "$([int]$btn.Defer.TotalDays)d" }
                    elseif ($btn.Defer.TotalHours -ge 1) { "$([int]$btn.Defer.TotalHours)h" }
                    else { "$([int]$btn.Defer.TotalMinutes)m" }
                $spec += ":defer=$defer"
            }
            $spec
        }
        $cliArgs.Add('--buttons'); $cliArgs.Add($parts -join ';')
    }

    return $cliArgs.ToArray()
}

function Test-IsSystem {
    [OutputType([bool])]
    param()
    $identity = [System.Security.Principal.WindowsIdentity]::GetCurrent()
    return $identity.User.Value -eq 'S-1-5-18'
}

function Resolve-AsUserCommand {
    [OutputType([object[]])]
    param(
        [Parameter(Mandatory)][string[]]$BillboardArgs,
        [switch]$NoWait
    )

    if (-not (Test-IsSystem)) {
        if ([System.Diagnostics.Process]::GetCurrentProcess().SessionId -eq 0) {
            throw '-AsUser requires LocalSystem when called from a non-interactive RMM session.'
        }
        Write-Warning '-AsUser specified from an interactive non-SYSTEM session. Launching Billboard directly.'
        return @($script:BillboardExe, $BillboardArgs)
    }
    $explorer = Get-Process -Name 'explorer' -ErrorAction SilentlyContinue |
        Where-Object { $_.SessionId -ne 0 } |
        Select-Object -First 1
    if (-not $explorer) {
        throw 'ServiceUI could not find an interactive Explorer session. A user must be logged on before using -AsUser.'
    }


    if (-not (Test-Path -LiteralPath $script:ServiceUIExe -PathType Leaf)) {
        throw [System.IO.FileNotFoundException]::new("ServiceUI.exe not found at '$script:ServiceUIExe'.")
    }
    if (-not (Test-Path -LiteralPath $script:BillboardExe -PathType Leaf)) {
        throw [System.IO.FileNotFoundException]::new("Billboard.exe not found at '$script:BillboardExe'.")
    }

    $payload = [LISSTech.Billboard.Services.CliParser]::EncodePayload($BillboardArgs)
    $wrappedArgs = [System.Collections.Generic.List[string]]::new()
    if ($NoWait) { $wrappedArgs.Add('-nowait') }
    $wrappedArgs.Add('-process:explorer.exe')
    $wrappedArgs.Add($script:BillboardExe)
    $wrappedArgs.Add('--payload')
    $wrappedArgs.Add($payload)
    return @($script:ServiceUIExe, $wrappedArgs.ToArray())
}

function New-BillboardPipeName {
    [OutputType([string])]
    param()
    return "LISSTech.Billboard.$([guid]::NewGuid().ToString('N').Substring(0, 8))"
}

function Read-BillboardPipe {
    [OutputType([LISSTech.Billboard.Models.BillboardResult])]
    param(
        [Parameter(Mandatory)][string]$PipeName,
        [ValidateRange(0, [int]::MaxValue)]
        [int]$TimeoutSeconds = 300
    )

    $pipe = $null
    $reader = $null
    try {
        $pipe = [System.IO.Pipes.NamedPipeClientStream]::new('.', $PipeName, [System.IO.Pipes.PipeDirection]::In)
        if ($TimeoutSeconds -eq 0) {
            $pipe.Connect()
        } else {
            $pipe.Connect($TimeoutSeconds * 1000)
        }
        $reader = [System.IO.StreamReader]::new($pipe, [System.Text.Encoding]::UTF8)
        $json = $reader.ReadToEnd()
        return $json | ConvertFrom-Json
    } finally {
        if ($reader) { $reader.Dispose() }
        if ($pipe)   { $pipe.Dispose() }
    }
}
