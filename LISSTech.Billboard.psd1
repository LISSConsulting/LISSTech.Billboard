@{
    RootModule        = 'LISSTech.Billboard.psm1'
    ModuleVersion     = '26.352.1'
    GUID              = 'f3a7c2e1-8b4d-4f6a-9c5e-1d2b3a4f5e6c'
    Author            = 'LISS Consulting, Corp.'
    CompanyName       = 'LISS Consulting, Corp.'
    Copyright         = '(c) 2026 LISS Consulting, Corp. All rights reserved.'
    Description       = 'Rich WPF notifications for Windows endpoints — toast and modal layouts, Arabic and RTL text, safe rich links and remote artwork, optional user input, and light, dark, and painting-inspired themes. Builder cmdlets compose notifications from buttons, branding, input, and deferral options. Show-Billboard fires and forgets; Request-Billboard blocks and returns the user''s choice. Works in user sessions via direct DLL calls or from SYSTEM context via ServiceUI. Designed for RMM, MDM, and endpoint management scripts.'

    PowerShellVersion      = '5.1'
    CompatiblePSEditions   = @('Desktop')
    ProcessorArchitecture  = 'Amd64'

    RequiredAssemblies = @('Assembly\LISSTech.Billboard.dll')

    FunctionsToExport = @(
        'New-BillboardButton'
        'New-BillboardBranding'
        'New-BillboardInput'
        'New-BillboardNotification'
        'Show-Billboard'
        'Request-Billboard'
        'Register-BillboardDeferral'
    )

    CmdletsToExport   = @()
    VariablesToExport  = @()
    AliasesToExport    = @()

    FileList = @(
        'LISSTech.Billboard.psd1'
        'LISSTech.Billboard.psm1'
        'Assembly\LISSTech.Billboard.dll'
        'Bin\Billboard.exe'
        'Bin\ServiceUI.exe'
    )

    PrivateData = @{
        PSData = @{
            Tags         = @('Windows', 'WPF', 'Notification', 'Toast', 'Modal', 'Endpoint', 'RMM', 'MDM', 'MSP', 'ServiceUI', 'Branding', 'DarkMode')
            LicenseUri   = 'https://github.com/LISSConsulting/LISSTech.Billboard/blob/trunk/LICENSE'
            ProjectUri   = 'https://github.com/LISSConsulting/LISSTech.Billboard'
            ReleaseNotes = 'Adds -Design Modern: Segoe UI type scale, capped text column, leading icon / restart illustration / countdown ring, sentence-case content-sized buttons (filled, outlined, link), muted -Hint / -Note / -TitleAside, and a divider footer row on dialogs with the support text in the UI font. Classic (default) is unchanged. Includes compact toast buttons, -FooterText and fit-to-content toast height. Every shipped binary and PowerShell file is Authenticode-signed (Azure Artifact Signing, CN=LISS Technologies LLC) and timestamped.'
        }
    }
}
