# GalaxyCommands

A C# binary PowerShell module for importing and exporting AVEVA System Platform
Galaxy CSV files. It targets .NET Standard 2.0 and the PowerShell Standard API for
compatibility with Windows PowerShell 5.1 and PowerShell 7.

## Status

Initial implementation tested with synthetic dumps, not a live Galaxy. Run from the repository root.

## Build and load the module

```powershell
dotnet build ./src/GalaxyCommand.csproj -c Release
Import-Module ./src/bin/Release/netstandard2.0/GalaxyCommand.psd1
Get-Command -Module GalaxyCommand
```

## Galaxy patches

```powershell
$rows = Import-GalaxyCsv ./Dump.csv
$pumps = $rows | Where-Object Template -eq '$Pump'
$pump = $pumps | Where-Object TagName -eq '001'
$pump.Mode = '2'
$pump.'Mode(ChoiceGroup)' = 'Run'
$pump | Select-Object Template, TagName, Mode | Export-GalaxyCsv ./UDA.csv
$pump | Select-Object Template, TagName, 'Mode(ChoiceGroup)' | Export-GalaxyCsv ./Wizard.csv
$pumps | Select-Object Template, TagName, '*.InputSource' | Export-GalaxyCsv ./Inputs.csv
```

Import returns editable string properties. It strips trailing `Mx` annotations, so
`Mode.Expression(MxString)` becomes `Mode.Expression`. Wizard suffixes `(Option)` and
`(ChoiceGroup)` stay literal even without a matching UDA. Confirm these spellings against a real dump.
Keep `Template` and `TagName` when selecting. Filter first: a missing selected field produces
`$null`, which export rejects. Use `''` to clear a value intentionally.
Export writes all supplied properties literally in order, including unchanged values.
Rows of the same template must have the same ordered columns.
Use a fresh dump to avoid overwriting newer edits. There is no automatic change tracking.

## Standard editing sheets

For a shared schema, use `$rows | Select-Object Template, TagName, '*.InputSource'` or shorten headings:

```powershell
$columns = @('Template','TagName') + @($rows[0].PSObject.Properties | Where-Object Name -like '*.InputSource' | ForEach-Object {
    @{Name=($_.Name -replace '\.InputSource$',''); Expression=$_.Name}
})
$rows | Select-Object -Property $columns | Export-Csv ./Sheet.csv -NoTypeInformation

# Mixed templates: emit present attributes, even when empty.
$rows | ForEach-Object {
    $row = $_
    $row.PSObject.Properties | Where-Object Name -like '*.InputSource' | ForEach-Object {
        [pscustomobject]@{Template=$row.Template; TagName=$row.TagName; Attribute=$_.Name; Value=$_.Value}
    }
} | Export-Csv ./Report.csv -NoTypeInformation
```

## Smoke tests

```powershell
./tests/Smoke.Tests.ps1 -ManifestPath ./src/bin/Release/netstandard2.0/GalaxyCommand.psd1
```
