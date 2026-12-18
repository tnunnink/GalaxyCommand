param(
    [Parameter(Mandatory = $true)]
    [string] $ManifestPath
)

$ErrorActionPreference = 'Stop'
Test-ModuleManifest -Path $ManifestPath | Out-Null
Import-Module $ManifestPath -Force

foreach ($name in @('Import-AvevaCsv', 'Export-AvevaCsv')) {
    if (-not (Get-Command -Name $name -Module GalaxyCommands -ErrorAction SilentlyContinue)) {
        throw "Missing exported command: $name"
    }
}

$outputPath = Join-Path ([System.IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString() + '.csv')
try {
    Import-AvevaCsv -LiteralPath 'input.csv'
    throw 'Import-AvevaCsv unexpectedly succeeded.'
}
catch [System.NotImplementedException] {
    if ($_.Exception.Message -ne 'Import-AvevaCsv is not implemented yet.') { throw }
}

try {
    [pscustomobject]@{ TagName = 'P_101' } | Export-AvevaCsv -LiteralPath $outputPath
    throw 'Export-AvevaCsv unexpectedly succeeded.'
}
catch [System.NotImplementedException] {
    if ($_.Exception.Message -ne 'Export-AvevaCsv is not implemented yet.') { throw }
}

if (Test-Path -LiteralPath $outputPath) {
    throw 'Export-AvevaCsv unexpectedly created a file.'
}
Write-Host 'Scaffold smoke tests passed.'
