# GalaxyCommands

A planned C# binary PowerShell module for importing and exporting AVEVA System Platform
Galaxy CSV files. It targets .NET Standard 2.0 and the PowerShell Standard API for
compatibility with Windows PowerShell 5.1 and PowerShell 7.

## Status

This is an initial scaffold, not a working CSV implementation. `Import-GalaxyCsv` and
`Export-GalaxyCsv` deliberately throw a not-implemented error; they do not read or write files.
The object representation and changed-only export behavior have not been defined yet.

## Build and load the module

```powershell
dotnet build -c Release
Import-Module ./bin/Release/netstandard2.0/GalaxyCommands.psd1
Get-Command -Module GalaxyCommands
```

The planned commands are `Import-GalaxyCsv -LiteralPath <file>` and
`Export-GalaxyCsv -LiteralPath <file>`, with export accepting objects from the pipeline.
Their parameters and behavior may change as the implementation develops.

## Check the scaffold

```powershell
./tests/Smoke.Tests.ps1 -ManifestPath ./bin/Release/netstandard2.0/GalaxyCommands.psd1
```
