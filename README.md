# GalaxyCommand

A C# binary PowerShell module for importing and exporting AVEVA System Platform
Galaxy CSV files. It targets .NET Standard 2.0 and the PowerShell Standard API for
compatibility with Windows PowerShell 5.1 and PowerShell 7.

## Status

Version `0.1.0` works with CSV files offline. Testing has used synthetic dumps, not a live Galaxy.
Review patches against a fresh dump before applying them in System Platform.

## Build and load the module

With the .NET SDK installed, run these commands in PowerShell from the repository root:

```powershell
dotnet build ./src/GalaxyCommand.csproj -c Release
Import-Module ./src/bin/Release/netstandard2.0/GalaxyCommand.psd1
Get-Command -Module GalaxyCommand
```

## Import-GalaxyCsv

Use `-Path` for one or more files or wildcard patterns. Use `-LiteralPath` (`-LP` or
`-PSPath`) when characters such as brackets are part of the file name.

```powershell
$rows = Import-GalaxyCsv -Path ./Dumps/*.csv
$rows = Import-GalaxyCsv -LiteralPath './Dump[1].csv'
```

Each `:TEMPLATE=` section supplies its own header. Import emits one object per data row
and rejects duplicate or empty headers, blank tags, and rows with the wrong field count.

## Export-GalaxyCsv

Pipe objects to one file system destination. `-Path` rejects wildcards; use `-LiteralPath`
for names containing brackets. Export buffers rows until the pipeline finishes.

- Existing writable files are replaced by default. Use `-NoClobber` (alias `-NoOverwrite`) to prevent replacement.
- Use `-WhatIf` to preview the write or `-Confirm` to prompt before writing.
- `-Force` clears the read-only flag **before** confirmation, even with `-WhatIf`. `-NoClobber` takes precedence.

## Create a Galaxy patch

Adjust the template, tag, and attribute names to match your dump.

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

Keep `Template` and `TagName` nonblank. Export groups rows by template and combines
their attribute names in first-seen order. **Missing and `$null` attributes become empty
fields**, not skipped updates. If two tags of the same template need different sets of
changes, export separate patches. Select only the attributes you intend to write:
export includes unchanged values and does not restore stripped `Mx` annotations.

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

## Install and distribute

PowerShell Gallery installation is supported with PowerShell 7.4 or later:

```powershell
Install-PSResource -Name GalaxyCommand -Scope CurrentUser
Import-Module GalaxyCommand
```

For offline installation, download the ZIP attached to a [GitHub release](https://github.com/tnunnink/GalaxyCommands/releases), then extract its `GalaxyCommand\<version>` folder under a directory in `$env:PSModulePath`, for example `Documents\PowerShell\Modules\GalaxyCommand\<version>`. Import it with `Import-Module GalaxyCommand`.

The ZIP is a self-contained **module package**, including the manifest, compiled module, runtime dependencies, and license. A PowerShell module runs inside a PowerShell host; .NET single-file publishing is for executable applications and does not turn this module into a standalone executable. Keeping the module files together is the supported and simpler distribution format.

## Automated releases

The GitHub Actions workflow tests and packages the module on pushes and pull requests. To publish a release, update `ModuleVersion` in `src/GalaxyCommand.psd1`, commit the change, and push a matching version tag such as `v0.1.0`. The workflow rejects tags that do not exactly match the manifest version, then attaches the validated ZIP to a GitHub Release and publishes the same package to PowerShell Gallery.

Add a repository Actions secret named `PSGALLERY_API_KEY` containing a PowerShell Gallery publishing key before pushing a release tag. The Gallery package version is immutable, so publish each module version only once.

To run the same release packaging and validation locally from the repository root in PowerShell 7:

```powershell
./build/Build-Module.ps1
```
