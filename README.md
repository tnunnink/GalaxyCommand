# GalaxyCommand

GalaxyCommand is a PowerShell module for reading and writing AVEVA System Platform
Galaxy CSV files. It works with files on disk; it does not connect to a live Galaxy
or apply changes to System Platform.

## Before you start

- Use PowerShell 7.4 or later. Windows PowerShell 5.1 is not supported.
- Have a Galaxy CSV export available. Keep the original export unchanged and write
  proposed changes to a separate CSV file.
- You need the .NET 10 SDK only when building or testing from source; users of an
  installed or downloaded module do not need the SDK.

The examples below use a pump template named `$Pump`, a tag named `001`, and the
`Mode` attribute. Replace these with the exact template, tag, and attribute names in
your own export. The sample value `2` is illustrative; use a value approved for your
template and operating procedure.

## Install the module

After the release is available in PowerShell Gallery, install it for your Windows
user (no administrator rights required), then load it into the current session:

```powershell
Install-PSResource -Name GalaxyCommand -Scope CurrentUser
Import-Module GalaxyCommand
Get-Command -Module GalaxyCommand
```

For an offline machine, download the ZIP attached to a
[GitHub release](https://github.com/tnunnink/GalaxyCommands/releases). Extract its
`GalaxyCommand\<version>` folder under a directory listed in `$env:PSModulePath`, for
example `Documents\PowerShell\Modules\GalaxyCommand\<version>`, then run
`Import-Module GalaxyCommand`.

The ZIP is a self-contained **module package**: it includes the manifest, compiled
module, runtime dependencies, and license. A PowerShell module runs inside a
PowerShell host; .NET single-file publishing is for executable applications and does
not make this module a standalone executable.

## First workflow: make and verify a CSV patch

Start PowerShell in a working folder containing your exported CSV. Relative paths in
PowerShell are resolved from the current folder, shown by `Get-Location`.

### 1. Import and inspect the dump

Set the input and output paths. The output name is deliberately different from the
input so the source dump stays untouched.

```powershell
$sourcePath = '.\GalaxyDump.csv'
$outputPath = '.\Pump-001-patch.csv'

if (-not (Test-Path -LiteralPath $sourcePath)) {
    throw "Can't find '$sourcePath'. Check the current folder with Get-Location."
}

$rows = Import-GalaxyCsv -LiteralPath $sourcePath
$rows | Group-Object -Property Template | Select-Object Name, Count | Format-Table -AutoSize
```

`$rows` now holds the imported objects in memory. The table shows which templates
were found and how many rows each has. `-LiteralPath` treats the path exactly as
written, which is useful when file names contain wildcard characters such as brackets.

### 2. Find exactly one pump

Set the template and tag to values present in the table and your dump. The check stops
the example if the match is missing or ambiguous instead of silently editing the wrong
number of rows.

```powershell
$templateName = '$Pump'
$tagName = '001'
$pump = @($rows | Where-Object {
    $_.Template -eq $templateName -and $_.TagName -eq $tagName
})

if ($pump.Count -ne 1) {
    throw "Expected one row for template '$templateName' and tag '$tagName'; found $($pump.Count)."
}

$pump[0] | Select-Object Template, TagName, Mode | Format-List
```

In PowerShell, variables start with `$`; the `|` character passes results to the next
command. `Where-Object` filters rows, and `Select-Object` controls which properties
are displayed or written. Single quotes around `'$Pump'` keep the dollar sign as part
of the template name rather than treating it as a variable.

### 3. Change one value and export only that field

This changes the in-memory object, not the source CSV or a live Galaxy. Select only
the identifiers and attribute you intend to include in the patch.

```powershell
$pump[0].Mode = '2'

$pump[0] |
    Select-Object Template, TagName, Mode |
    Export-GalaxyCsv -LiteralPath $outputPath -NoClobber
```

`-NoClobber` makes the export fail rather than replace an existing output file. Pick
a new output name if the file already exists. To preview the write without creating
the file, use `-WhatIf` on the export command.

### 4. Read back and review the patch

Import the generated file just like any other Galaxy CSV and inspect what it contains:

```powershell
$patch = Import-GalaxyCsv -LiteralPath $outputPath
$patch | Format-Table Template, TagName, Mode -AutoSize
```

The result should contain one row with the selected template, tag, and new `Mode`
value. This confirms the CSV file can be read back; it does **not** validate the value
against a live Galaxy or apply the change. Review the patch and follow your site's
normal change-control and import procedure before using it in System Platform.

## Import-GalaxyCsv details

Use `-Path` for one or more files or wildcard patterns. Use `-LiteralPath` (`-LP` or
`-PSPath`) when you want an exact path or a file name contains wildcard characters.

```powershell
$rows = Import-GalaxyCsv -Path '.\Dumps\*.csv'
$rows = Import-GalaxyCsv -LiteralPath '.\Dump[1].csv'
```

Each `:TEMPLATE=` section supplies its own header. Import emits one object per data row
and rejects duplicate or empty headers, blank tags, and rows with the wrong field count.
Imported attribute values are strings, so values such as `001` keep their leading zeros.

## Export-GalaxyCsv details

Pipe objects to one file-system destination. `-Path` rejects wildcards; use
`-LiteralPath` for names containing brackets. Export buffers rows until the pipeline
finishes.

- Existing writable files are replaced by default. Use `-NoClobber` (alias
  `-NoOverwrite`) to prevent replacement.
- Use `-WhatIf` to preview the write or `-Confirm` to prompt before writing.
- `-Force` clears the read-only flag **before** confirmation, even with `-WhatIf`.
  `-NoClobber` takes precedence.

## Attribute names and patch behavior

Import returns editable string properties. It strips trailing `Mx` annotations, so
`Mode.Expression(MxString)` becomes `Mode.Expression`. Wizard suffixes `(Option)` and
`(ChoiceGroup)` stay literal even without a matching UDA. Confirm these spellings
against a real dump.

Keep `Template` and `TagName` nonblank. Export groups rows by template and combines
their attribute names in first-seen order. **Missing and `$null` attributes become
empty fields**, not skipped updates. If two tags of the same template need different
sets of changes, export separate patches. Select only the attributes you intend to
write: export includes unchanged values and does not restore stripped `Mx` annotations.

For example, to include a wizard choice rather than the UDA value, select that
property explicitly:

```powershell
$pump[0] | Select-Object Template, TagName, 'Mode(ChoiceGroup)' |
    Export-GalaxyCsv -LiteralPath '.\Pump-wizard-patch.csv' -NoClobber
```

## Standard editing sheets

For a shared schema, use `$rows | Select-Object Template, TagName, '*.InputSource'` or
shorten headings:

```powershell
$columns = @('Template','TagName') + @($rows[0].PSObject.Properties | Where-Object Name -like '*.InputSource' | ForEach-Object {
    @{Name=($_.Name -replace '\.InputSource$',''); Expression=$_.Name}
})
$rows | Select-Object -Property $columns | Export-Csv '.\Sheet.csv' -NoTypeInformation

# Mixed templates: emit present attributes, even when empty.
$rows | ForEach-Object {
    $row = $_
    $row.PSObject.Properties | Where-Object Name -like '*.InputSource' | ForEach-Object {
        [pscustomobject]@{Template=$row.Template; TagName=$row.TagName; Attribute=$_.Name; Value=$_.Value}
    }
} | Export-Csv '.\Report.csv' -NoTypeInformation
```

## Troubleshooting

- **`Import-GalaxyCsv` is not recognized:** run `Import-Module GalaxyCommand`, then
  check `Get-Command -Module GalaxyCommand`. If you built from source, import the
  manifest shown in [Build and test](#build-and-test-from-source).
- **The CSV path is not found:** run `Get-Location` and
  `Test-Path -LiteralPath '.\GalaxyDump.csv'`. Relative paths are based on the current
  folder, not the folder where the module was installed.
- **No pump was found:** check the template and tag spelling against the imported
  rows. `Group-Object Template` lists available templates; use the exact tag from the
  dump.
- **The output file already exists:** `-NoClobber` protects it from replacement. Use a
  different output file name after reviewing any existing file.

## Build and test from source

From the repository root in PowerShell, build and load the Release module:

```powershell
dotnet build .\src\GalaxyCommand.csproj -c Release
Import-Module .\src\bin\Release\netstandard2.0\GalaxyCommand.psd1
Get-Command -Module GalaxyCommand
```

Run the smoke tests against that build with:

```powershell
.\tests\Smoke.Tests.ps1 -ManifestPath .\src\bin\Release\netstandard2.0\GalaxyCommand.psd1
```

## Automated releases

The GitHub Actions workflow tests and packages the module on pushes and pull requests.
To publish a release, update `ModuleVersion` in `src/GalaxyCommand.psd1`, commit the
change, and push a matching version tag such as `v0.1.0`. The workflow rejects tags
that do not exactly match the manifest version, then attaches the validated ZIP to a
GitHub Release and publishes the same package to PowerShell Gallery.

Add a repository Actions secret named `PSGALLERY_API_KEY` containing a PowerShell
Gallery publishing key before pushing a release tag. The Gallery package version is
immutable, so publish each module version only once.

To run the same release packaging and validation locally from the repository root in
PowerShell 7:

```powershell
.\build\Build-Module.ps1
```
