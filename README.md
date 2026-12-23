# GalaxyCommand

PowerShell cmdlets for reading and writing AVEVA System Platform Galaxy CSV files.

Import a Galaxy dump as plain PowerShell objects, filter and edit them with the tools
you already know, and export a CSV ready for the Galaxy import. GalaxyCommand works on
files only. It never connects to a live Galaxy or applies changes.

Requires PowerShell 7.4 or later.

## Install

```powershell
Install-PSResource -Name GalaxyCommand -Scope CurrentUser
Import-Module GalaxyCommand
```

Offline: download the ZIP from the
[latest release](https://github.com/tnunnink/GalaxyCommand/releases), extract the
`GalaxyCommand\<version>` folder into a directory on `$env:PSModulePath` (for example
`Documents\PowerShell\Modules`), then run `Import-Module GalaxyCommand`.

## Quick start

```powershell
$rows = Import-GalaxyCsv -LiteralPath .\GalaxyDump.csv

$pump = $rows | Where-Object { $_.Template -eq '$Pump' -and $_.TagName -eq '001' }
$pump.Mode = '2'

$pump | Select-Object Template, TagName, Mode |
    Export-GalaxyCsv -LiteralPath .\Pump-001-patch.csv -NoClobber
```

Each row becomes an object with a property per column, so `Template` and `TagName`
identify the instance and every other attribute is a property you can read or set.
Always export to a new file and leave the original dump untouched.

## Use cases

The examples use a `$Pump` template and a `Mode` attribute. Substitute your own names.

### Change one attribute on one tag

The quick start above. Select only `Template`, `TagName` and the attribute you
changed, so the patch contains just that edit.

### Update every instance of a template

```powershell
$pumps = $rows | Where-Object Template -eq '$Pump'
$pumps | ForEach-Object { $_.Mode = '2' }

$pumps | Select-Object Template, TagName, Mode |
    Export-GalaxyCsv -LiteralPath .\AllPumps-patch.csv -NoClobber
```

Narrow the filter to target a subset, for example
`Where-Object { $_.Template -eq '$Pump' -and $_.TagName -like 'Area1_*' }`.

### Audit a value across a dump

No export needed. Query the rows directly:

```powershell
# How many instances of each template?
$rows | Group-Object Template | Select-Object Name, Count

# Which pumps are not in mode 1?
$rows | Where-Object { $_.Template -eq '$Pump' -and $_.Mode -ne '1' } |
    Format-Table TagName, Mode
```

### Edit in Excel and bring it back

Use a regular CSV as an editing sheet, then convert it back to a Galaxy CSV:

```powershell
# Out: a plain sheet of the columns you want to edit
$rows | Where-Object Template -eq '$Pump' |
    Select-Object Template, TagName, Mode |
    Export-Csv .\Pumps-sheet.csv -NoTypeInformation

# Back: read the edited sheet and write a Galaxy CSV
Import-Csv .\Pumps-sheet.csv |
    Export-GalaxyCsv -LiteralPath .\Pumps-patch.csv -NoClobber
```

### Check your patch

Read the output back like any other Galaxy CSV:

```powershell
Import-GalaxyCsv -LiteralPath .\Pump-001-patch.csv | Format-Table Template, TagName, Mode
```

This confirms the file reads back correctly. It doesn't validate values against a live
Galaxy, so review the patch under your site's change-control process before importing.

## Things to know

- **Values are strings.** `001` keeps its leading zeros; set values as strings.
- **Missing attributes export as empty fields**, which blank the value on import.
  Select only the attributes you mean to change. If tags of one template need different
  sets of changes, export separate patches.
- **`Mx` annotations are stripped on import.** `Mode.Expression(MxString)` becomes
  `Mode.Expression`, and export does not restore it. Wizard suffixes such as
  `(Option)` and `(ChoiceGroup)` are kept as written. Confirm spellings against a real
  dump, and quote such names: `Select-Object 'Mode(ChoiceGroup)'`.
- **Export replaces existing files** unless you pass `-NoClobber`. Use `-WhatIf` to
  preview the write.
- **`Template` and `TagName` must be non-blank** on every exported row.

## Cmdlet reference

### Import-GalaxyCsv

```powershell
Import-GalaxyCsv -Path '.\Dumps\*.csv'
Import-GalaxyCsv -LiteralPath '.\Dump[1].csv'
```

`-Path` accepts files and wildcards. `-LiteralPath` (aliases `-LP`, `-PSPath`) takes an
exact path, which you need when file names contain brackets. Each `:TEMPLATE=` section
supplies its own header. Import emits one object per data row and rejects duplicate or
empty headers, blank tags and rows with the wrong field count.

### Export-GalaxyCsv

Pipe objects to a single file. `-Path` rejects wildcards; use `-LiteralPath` for names
with brackets. Rows are grouped by template, with attribute columns in first-seen
order.

| Parameter | Effect |
| --- | --- |
| `-NoClobber` (`-NoOverwrite`) | Fail instead of replacing an existing file. Takes precedence over `-Force`. |
| `-Force` | Clear the read-only flag before writing. This happens before confirmation, even with `-WhatIf`. |
| `-WhatIf` / `-Confirm` | Preview or prompt before writing. |

## Contributing

See [CONTRIBUTING.md](CONTRIBUTING.md) for building, testing and releasing.
