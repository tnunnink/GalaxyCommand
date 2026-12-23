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

Write-Host 'Single-template import:'
Import-GalaxyCsv -LiteralPath (Join-Path $fixtureRoot 'single-template.csv') |
    Select-Object Template, TagName, Speed, 'A.InputSource', Description, Mode |
    Format-Table -AutoSize

Write-Host "`nQuoted-values import (including a multiline CSV field):"
Import-GalaxyCsv -LiteralPath (Join-Path $fixtureRoot 'quoted-values.csv') |
    Select-Object Template, TagName, Description, Notes |
    Format-List