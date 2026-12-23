@{
    RootModule = 'GalaxyCommand.dll'
    ModuleVersion = '0.1.0'
    GUID = '3ced7d57-bf39-49e5-9a05-4d3d8a8a5197'
    Author = 'Timothy Nunnink'
    CompanyName = 'Timothy Nunnink'
    Copyright = '(c) 2026 Timothy Nunnink'
    Description = 'PowerShell commands for AVEVA System Platform.'
    PowerShellVersion = '7.4'
    CompatiblePSEditions = @('Core')
    FunctionsToExport = @()
    CmdletsToExport = @('Import-GalaxyCsv', 'Export-GalaxyCsv')
    VariablesToExport = @()
    AliasesToExport = @()
    PrivateData = @{
        PSData = @{
            LicenseUri = 'https://opensource.org/license/mit/'
            ProjectUri = 'https://github.com/tnunnink/GalaxyCommands'
            Tags = @('AVEVA', 'SystemPlatform', 'Galaxy', 'CSV')
        }
    }
}
