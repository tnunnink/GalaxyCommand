param(
    [Parameter(Mandatory = $true)]
    [string] $ManifestPath
)

$ErrorActionPreference = 'Stop'
Test-ModuleManifest -Path $ManifestPath | Out-Null
Import-Module $ManifestPath -Force
if (((Get-Command -Module GalaxyCommand).Name | Sort-Object) -join ',' -cne 'Export-GalaxyCsv,Import-GalaxyCsv') { throw 'Unexpected commands' }
if ((Get-Command Export-GalaxyCsv).Parameters.ContainsKey('Property')) { throw 'Legacy export parameter' }

$rows = @(Import-GalaxyCsv (Join-Path $PSScriptRoot 'Dump.csv') -WarningVariable warnings -WarningAction SilentlyContinue)
if ($rows.Count -ne 3 -or $warnings.Count -ne 0) { throw 'Section or warning count' }
if (($rows[0].PSObject.Properties.Name -join ',') -cne 'Template,TagName,Description,A.InputSource,Mode,Mode(ChoiceGroup)' -or $rows[0].Mode -isnot [string]) { throw 'Normalized properties' }
if ($rows[2].'Enabled(Option)' -cne 'true' -or $rows[2].'Mode(ChoiceGroup)' -cne 'Auto' -or $rows[2].'Mode.Expression' -cne 'Ready') { throw 'Standalone wizard or script' }
if ($rows[0].TagName -cne '001' -or $rows[0].'A.InputSource' -cne '007') { throw 'String fidelity' }
if ($rows[0].Description -notmatch 'first, "line"\r?\n:TEMPLATE=inside') { throw 'Quoted field' }
if ($rows[1].'A.InputSource' -cne '' -or $rows[2].'B.InputSource' -ne 'later') { throw 'Mixed inputs' }
if (($rows | ConvertTo-Csv -NoTypeInformation)[0] -match 'Schema') { throw 'Schema leaked' }

$outputPath = Join-Path ([System.IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString() + '.csv')
try {
    foreach ($header in 'Mode(MxInteger),mode(MxString)', 'template(MxString)', 'TAGNAME', ':Tagname', '(MxString)') {
        [IO.File]::WriteAllText($outputPath, ":TEMPLATE=T`n:Tagname,$header`n")
        try { Import-GalaxyCsv $outputPath; throw "Accepted $header" }
        catch { if ($_.Exception.Message -notlike '*empty Galaxy header*') { throw } }
    }
    $inputs = @($rows | Select-Object Template,TagName,'*.InputSource')
    $inputs | Export-GalaxyCsv $outputPath
    $text = [IO.File]::ReadAllText($outputPath)
    if (($text.TrimEnd() -replace '\r','') -cne (@(
        ':TEMPLATE=$Pump', ':Tagname,A.InputSource', '001,007', '002,',
        ':TEMPLATE=$Valve', ':Tagname,B.InputSource', '003,later'
    ) -join "`n")) { throw "Unexpected patch: $text" }
    $inputs[0].'A.InputSource' = 'copy'
    $rows[0].Description = 'new, value'
    $rows[1].'A.InputSource' = 'updated'
    $rows | Where-Object Template -eq '$Pump' | Export-GalaxyCsv $outputPath
    $full = [IO.File]::ReadAllText($outputPath)
    if (($full.TrimEnd() -replace '\r','') -cne (@(':TEMPLATE=$Pump', ':Tagname,Description,A.InputSource,Mode,Mode(ChoiceGroup)', '001,"new, value",007,1,Run', '002,second,updated,2,Stop') -join "`n")) { throw $full }
    foreach ($field in 'Mode','Mode(ChoiceGroup)') {
        $rows[0] | Select-Object Template,TagName,$field | Export-GalaxyCsv $outputPath
        $expected = if ($field -eq 'Mode') { '1' } else { 'Run' }
        if (([IO.File]::ReadAllText($outputPath).TrimEnd() -replace '\r','') -cne (@(':TEMPLATE=$Pump', ":Tagname,$field", "001,$expected") -join "`n")) { throw $field }
    }
    try { $rows[2] | Select-Object Template,TagName,Mode | Export-GalaxyCsv $outputPath; throw 'Accepted null' }
    catch { if ($_.Exception.Message -notlike '*Null value*') { throw } }
    foreach ($identity in 'Template','TagName') {
        try { $rows[0] | Select-Object $identity | Export-GalaxyCsv $outputPath; throw 'Accepted missing identity' }
        catch { if ($_.Exception.Message -notlike '*must not be blank*') { throw } }
    }
    $plain = [pscustomobject]@{ Template='T'; TagName='A'; X='' }
    $plain | Export-GalaxyCsv $outputPath
    if (![IO.File]::ReadAllText($outputPath).Contains(':Tagname,X')) { throw 'Literal header' }
    try { $plain,($plain | Select-Object Template,TagName) | Export-GalaxyCsv $outputPath; throw 'Accepted missing cell' }
    catch { if ($_.Exception.Message -notlike '*Incompatible columns*') { throw } }
} finally {
    if (Test-Path -LiteralPath $outputPath) { Remove-Item -LiteralPath $outputPath }
}
Write-Host 'Galaxy CSV smoke tests passed.'
