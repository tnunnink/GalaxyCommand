param(
    [ValidateSet('Debug', 'Release')]
    [string] $Configuration = 'Debug'
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\..\..'))
$fixtureRoot = Join-Path $PSScriptRoot '..\TestData\Import'
$manifestPath = Join-Path $repositoryRoot "src\bin\$Configuration\netstandard2.0\GalaxyCommand.psd1"

if (-not (Test-Path -LiteralPath $manifestPath)) {
    throw "GalaxyCommand module was not found at '$manifestPath'. Build the project first."
}

Import-Module -Name $manifestPath -Force

$outputPath = Join-Path ([System.IO.Path]::GetTempPath()) "GalaxyCommand-Valve-$([guid]::NewGuid().ToString('N')).csv"
try {
    Import-GalaxyCsv -LiteralPath (Join-Path $fixtureRoot 'multi-template.csv') |
        Where-Object Template -eq 'Valve' |
        Export-GalaxyCsv -LiteralPath $outputPath

    Write-Host 'Exported Valve rows read back from the temporary CSV:'
    Import-GalaxyCsv -LiteralPath $outputPath |
        Select-Object Template, TagName, 'Enabled(Option)', 'Mode(ChoiceGroup)', 'Mode.Expression' |
        Format-Table -AutoSize
}
finally {
    if (Test-Path -LiteralPath $outputPath) {
        Remove-Item -LiteralPath $outputPath
    }
}