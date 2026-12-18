param(
    [Parameter(Mandatory = $true)]
    [string] $ManifestPath
)

$ErrorActionPreference = 'Stop'
Test-ModuleManifest -Path $ManifestPath | Out-Null
Import-Module $ManifestPath -Force

foreach ($name in @('Import-GalaxyCsv', 'Export-GalaxyCsv')) {
    if (-not (Get-Command -Name $name -Module GalaxyCommands -ErrorAction SilentlyContinue)) {
        throw "Missing exported command: $name"
    }
}

$outputPath = Join-Path ([System.IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString() + '.csv')
try {
    Import-GalaxyCsv -LiteralPath 'input.csv'
    throw 'Import-GalaxyCsv unexpectedly succeeded.'
}
catch [System.NotImplementedException] {
    if ($_.Exception.Message -ne 'Import-GalaxyCsv is not implemented yet.') { throw }
}

try {
    [pscustomobject]@{ TagName = 'P_101' } | Export-GalaxyCsv -LiteralPath $outputPath
    throw 'Export-GalaxyCsv unexpectedly succeeded.'
}
catch [System.NotImplementedException] {
    if ($_.Exception.Message -ne 'Export-GalaxyCsv is not implemented yet.') { throw }
}

if (Test-Path -LiteralPath $outputPath) {
    throw 'Export-GalaxyCsv unexpectedly created a file.'
}
Write-Host 'Scaffold smoke tests passed.'
