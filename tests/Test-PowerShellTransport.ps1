$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path $PSScriptRoot -Parent
$assemblyPath = Join-Path $repositoryRoot 'src/LISSTech.Billboard/bin/Debug/net472/LISSTech.Billboard.dll'
$modulePath = Join-Path $repositoryRoot 'LISSTech.Billboard.psm1'

if (-not ('DelayedBillboardPipeServer' -as [type])) {
    Add-Type -TypeDefinition @'
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

public static class DelayedBillboardPipeServer
{
    public static Task WriteAfterDelayAsync(string pipeName, string json, int delayMilliseconds)
    {
        return Task.Run(async () =>
        {
            await Task.Delay(delayMilliseconds).ConfigureAwait(false);
            using (var pipe = new NamedPipeServerStream(
                pipeName,
                PipeDirection.Out,
                1,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous))
            {
                await pipe.WaitForConnectionAsync().ConfigureAwait(false);
                using (var writer = new StreamWriter(pipe, new UTF8Encoding(false)))
                {
                    await writer.WriteAsync(json).ConfigureAwait(false);
                }
            }
        });
    }
}
'@
}

[Reflection.Assembly]::LoadFrom($assemblyPath) | Out-Null
$module = Import-Module $modulePath -Force -PassThru

try {
    $notification = New-BillboardNotification `
        -Type Alert `
        -Title 'Persistent alert' `
        -Message 'This notification must not dismiss automatically.' `
        -Timeout 0 `
        -Modal

    $cliArgs = @(& $module {
        param($Config)
        ConvertTo-CliArgs $Config
    } $notification)

    $parsed = [LISSTech.Billboard.Services.CliParser]::Parse([string[]]$cliArgs)
    if ($parsed.Timeout -ne 0 -or $parsed.EffectiveTimeout -ne 0) {
        throw "Explicit zero timeout was not preserved by the host argument transport."
    }

    Write-Host 'Passed: explicit zero timeout survives the PowerShell-to-host transport.'

    $countdownTo = [DateTime]::new(2026, 12, 18, 9, 55, 0, [DateTimeKind]::Local)
    $topmostFrom = [DateTime]::new(2026, 12, 18, 9, 53, 0, [DateTimeKind]::Unspecified)
    $toast = New-BillboardNotification `
        -Type Warn `
        -Title 'Restart soon' `
        -Message 'Restarting in **{remaining}**.' `
        -HeaderLabel 'LISS Technologies' `
        -BrandBadge `
        -FooterText 'LISS Technologies support: helpdesk@lissconsulting.com · +1 844 454 7743' `
        -AppIconPath 'C:\ProgramData\LISS\icon.ico' `
        -ButtonLayout Compact `
        -Design Modern `
        -TitleAside 'Reminder 2' `
        -Hint 'Type a day and time.' `
        -Note 'We will give you a heads-up.' `
        -CountdownRing `
        -Width 380 `
        -ShowInTaskbar `
        -FlashTaskbar `
        -TopmostSeconds 30 `
        -ReleaseTopmostOnForeground `
        -Monitor Foreground `
        -CountdownTo $countdownTo `
        -TopmostFrom $topmostFrom

    $toastArgs = @(& $module {
        param($Config)
        ConvertTo-CliArgs $Config
    } $toast)
    $roundTripped = [LISSTech.Billboard.Services.CliParser]::Parse([string[]]$toastArgs)
    if ($roundTripped.HeaderLabel -ne 'LISS Technologies' -or $roundTripped.FooterText -ne 'LISS Technologies support: helpdesk@lissconsulting.com · +1 844 454 7743' -or -not $roundTripped.BrandBadge -or $roundTripped.AppIconPath -ne 'C:\ProgramData\LISS\icon.ico' `
        -or $roundTripped.Design -ne [LISSTech.Billboard.Models.BillboardDesign]::Modern -or $roundTripped.TitleAside -ne 'Reminder 2' -or $roundTripped.Hint -ne 'Type a day and time.' -or $roundTripped.Note -ne 'We will give you a heads-up.' -or -not $roundTripped.CountdownRing -or $roundTripped.ButtonLayout -ne [LISSTech.Billboard.Models.ToastButtonLayout]::Compact -or $roundTripped.Width -ne 380 -or -not $roundTripped.ShowInTaskbar -or -not $roundTripped.FlashTaskbar `
        -or $roundTripped.TopmostSeconds -ne 30 -or -not $roundTripped.ReleaseTopmostOnForeground `
        -or $roundTripped.Monitor -ne [LISSTech.Billboard.Models.ToastMonitor]::Foreground `
        -or $roundTripped.CountdownTo.ToUniversalTime() -ne $countdownTo.ToUniversalTime() `
        -or $roundTripped.TopmostFrom.ToUniversalTime() -ne $topmostFrom.ToUniversalTime()) {
        throw "Toast options did not survive ConvertTo-CliArgs -> CliParser: $($toastArgs -join ' ')"
    }

    $plain = New-BillboardNotification -Type Info -Title 'Plain' -Message 'Defaults'
    $plainArgs = @(& $module {
        param($Config)
        ConvertTo-CliArgs $Config
    } $plain)
    if ($plainArgs -match '^--(design|title-aside|hint|note|countdown-ring|footer-text|button-layout|header-label|brand-badge|app-icon|width|show-in-taskbar|flash-taskbar|topmost-seconds|release-topmost-on-foreground|monitor|countdown-to|topmost-from)$') {
        throw "Default notification emitted toast option flags: $($plainArgs -join ' ')"
    }

    Write-Host 'Passed: toast options round-trip through the PowerShell-to-host transport; defaults emit nothing.'

    $pipeName = "LISSTech.Billboard.Test.$([guid]::NewGuid().ToString('N'))"
    $expectedJson = '{"button":"Thanks, Marcin!","value":"dismissed","index":0,"dismissed":false,"timeout":false}'
    $serverTask = [DelayedBillboardPipeServer]::WriteAfterDelayAsync($pipeName, $expectedJson, 250)
    $result = & $module {
        param($Name)
        Read-BillboardPipe -PipeName $Name -TimeoutSeconds 0
    } $pipeName
    $null = $serverTask.GetAwaiter().GetResult()

    if ($result.Value -ne 'dismissed' -or $result.Button -ne 'Thanks, Marcin!') {
        throw 'An unlimited pipe wait did not return the delayed Billboard response.'
    }

    Write-Host 'Passed: timeout zero waits for a delayed named-pipe response.'
}
finally {
    Remove-Module $module -Force
}
