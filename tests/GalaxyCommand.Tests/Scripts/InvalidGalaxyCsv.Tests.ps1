param(
    [Parameter(Mandatory = $true)]
    [string] $InvalidFixtureRoot
)

$ErrorActionPreference = 'Stop'
$expectedMessages = @{
    'no-template.csv' = 'No :TEMPLATE= section found.'
    'missing-header.csv' = 'Expected a template name followed by a header row.'
    'invalid-header.csv' = 'Expected :Tagname as the first header.'
    'wrong-field-count.csv' = 'Invalid tag or field count'
    'empty-tag.csv' = 'Invalid tag or field count'
    'duplicate-header.csv' = 'Duplicate, reserved or empty Galaxy header'
}

foreach ($fixtureName in $expectedMessages.Keys) {
    $fixturePath = Join-Path $InvalidFixtureRoot $fixtureName
    $importError = $null
    try {
        Import-GalaxyCsv -LiteralPath $fixturePath -ErrorAction Stop | Out-Null
    }
    catch {
        $importError = $_
    }

    if ($null -eq $importError) {
        throw "Invalid fixture was accepted: $fixtureName"
    }

    if ($importError.ToString() -notlike "*$($expectedMessages[$fixtureName])*" ) {
        throw "Unexpected import error for $fixtureName`: $($importError.ToString())"
    }
}

Write-Output 'Galaxy CSV invalid-input tests passed.'