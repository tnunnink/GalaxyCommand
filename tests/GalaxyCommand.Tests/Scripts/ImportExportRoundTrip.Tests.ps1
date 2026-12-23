param(
    [Parameter(Mandatory = $true)]
    [string] $FixtureRoot,
    [Parameter(Mandatory = $true)]
    [string] $OutputPath
)

$ErrorActionPreference = 'Stop'

$single = @(Import-GalaxyCsv -LiteralPath (Join-Path $FixtureRoot 'single-template.csv'))
if ($single.Count -ne 2 -or $single[0].TagName -cne 'P-001' -or $single[0].Speed -cne '001' -or
    $single[0].'A.InputSource' -cne '007' -or $single[1].Description -cne '' -or $single[1].Mode -cne 'Stop') {
    throw 'Single-template fixture values were not imported correctly.'
}

$multi = @(Import-GalaxyCsv -LiteralPath (Join-Path $FixtureRoot 'multi-template.csv'))
if ($multi.Count -ne 3 -or $multi[0].Template -cne 'Pump' -or $multi[1].Template -cne 'Valve' -or
    $multi[1].'Mode(ChoiceGroup)' -cne 'Auto' -or $multi[1].'Mode.Expression' -cne 'Ready' -or
    $multi[2].'Enabled(Option)' -cne 'false') {
    throw 'Multi-template fixture values were not imported correctly.'
}

$quoted = @(Import-GalaxyCsv -LiteralPath (Join-Path $FixtureRoot 'quoted-values.csv'))
$normalizedNotes = $quoted[0].Notes -replace "`r`n?", "`n"
if ($quoted.Count -ne 2 -or $quoted[0].Description -cne 'first, "quoted" line' -or
    $normalizedNotes -cne "first line`n:TEMPLATE=inside" -or $quoted[1].Description -cne 'ordinary value') {
    throw 'Quoted-values fixture was not imported correctly.'
}

foreach ($fixtureName in 'single-template.csv', 'multi-template.csv', 'quoted-values.csv') {
    $rows = @(Import-GalaxyCsv -LiteralPath (Join-Path $FixtureRoot $fixtureName))
    $rows | Export-GalaxyCsv -LiteralPath $OutputPath
    $roundTripped = @(Import-GalaxyCsv -LiteralPath $OutputPath)

    if ($roundTripped.Count -ne $rows.Count) {
        throw "Row count changed after round-trip for $fixtureName."
    }

    for ($index = 0; $index -lt $rows.Count; $index++) {
        $original = $rows[$index]
        $actual = $roundTripped[$index]
        if ($actual.Template -cne $original.Template -or $actual.TagName -cne $original.TagName) {
            throw "Template or tag changed after round-trip for $fixtureName at row $index."
        }

        if (($actual.PSObject.Properties.Name -join ',') -cne ($original.PSObject.Properties.Name -join ',')) {
            throw "Properties changed after round-trip for $fixtureName at row $index."
        }

        foreach ($property in $original.PSObject.Properties) {
            if ($actual.PSObject.Properties[$property.Name].Value -cne $property.Value) {
                throw "Property '$($property.Name)' changed after round-trip for $fixtureName at row $index."
            }
        }
    }
}

Write-Output 'Galaxy CSV import/export round-trip tests passed.'