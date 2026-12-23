[CmdletBinding()]
param(
    [string] $Tag = ''
)

$ErrorActionPreference = 'Stop'

$repositoryRoot = [System.IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$manifestPath = Join-Path $repositoryRoot 'src\GalaxyCommand.psd1'
$manifest = Import-PowerShellDataFile -Path $manifestPath
$version = [string] $manifest.ModuleVersion

if ($version -notmatch '^\d+\.\d+\.\d+$') {
    throw "ModuleVersion '$version' must use the major.minor.patch format."
}

if (-not [string]::IsNullOrWhiteSpace($Tag) -and $Tag -cne "v$version") {
    throw "Release tag '$Tag' must match the manifest version tag 'v$version'."
}

$solutionPath = Join-Path $repositoryRoot 'src\GalaxyCommand.slnx'
& dotnet test $solutionPath --configuration Release
if ($LASTEXITCODE -ne 0) {
    throw "dotnet test failed with exit code $LASTEXITCODE."
}

$buildOutput = Join-Path $repositoryRoot 'src\bin\Release\netstandard2.0'
if (-not (Test-Path -LiteralPath (Join-Path $buildOutput 'GalaxyCommand.dll'))) {
    throw "Release module build output was not found at '$buildOutput'."
}

$artifactDirectory = Join-Path $repositoryRoot 'artifacts'
$archivePath = Join-Path $artifactDirectory "GalaxyCommand-v$version.zip"
$stagingRoot = Join-Path ([System.IO.Path]::GetTempPath()) "GalaxyCommand-package-$([guid]::NewGuid().ToString('N'))"
$modulePath = Join-Path $stagingRoot "GalaxyCommand\$version"

New-Item -ItemType Directory -Path $artifactDirectory -Force | Out-Null
New-Item -ItemType Directory -Path $modulePath -Force | Out-Null

try {
    Get-ChildItem -LiteralPath $buildOutput -File |
        Where-Object Extension -ne '.pdb' |
        Copy-Item -Destination $modulePath
    Copy-Item -LiteralPath (Join-Path $repositoryRoot 'LICENSE') -Destination $modulePath

    if (-not (Test-Path -LiteralPath (Join-Path $modulePath 'GalaxyCommand.psd1'))) {
        throw 'The module manifest was not copied into the package.'
    }

    Compress-Archive -Path (Join-Path $stagingRoot 'GalaxyCommand') -DestinationPath $archivePath -Force

    $verificationRoot = Join-Path $stagingRoot 'verification'
    Expand-Archive -LiteralPath $archivePath -DestinationPath $verificationRoot
    $packagedManifest = Join-Path $verificationRoot "GalaxyCommand\$version\GalaxyCommand.psd1"
    if (-not (Test-Path -LiteralPath $packagedManifest)) {
        throw 'The versioned module manifest was not found in the generated archive.'
    }

    $previousManifestPath = $env:GALAXYCOMMAND_TEST_MANIFEST
    $previousVersion = $env:GALAXYCOMMAND_TEST_VERSION
    try {
        $env:GALAXYCOMMAND_TEST_MANIFEST = $packagedManifest
        $env:GALAXYCOMMAND_TEST_VERSION = $version
        $verificationScript = @'
$ErrorActionPreference = 'Stop'
$manifest = Test-ModuleManifest -Path $env:GALAXYCOMMAND_TEST_MANIFEST
if ($manifest.Version.ToString() -ne $env:GALAXYCOMMAND_TEST_VERSION) {
    throw "Unexpected packaged module version '$($manifest.Version)'."
}
Import-Module -Name $env:GALAXYCOMMAND_TEST_MANIFEST -Force
$commands = @(Get-Command -Module GalaxyCommand | Select-Object -ExpandProperty Name | Sort-Object)
if (($commands -join ',') -cne 'Export-GalaxyCsv,Import-GalaxyCsv') {
    throw "Unexpected packaged commands: $($commands -join ',')."
}
'@
        & (Get-Command pwsh -ErrorAction Stop).Source -NoLogo -NoProfile -NonInteractive -Command $verificationScript
        if ($LASTEXITCODE -ne 0) {
            throw "Fresh PowerShell module validation failed with exit code $LASTEXITCODE."
        }
    }
    finally {
        if ($null -eq $previousManifestPath) {
            Remove-Item Env:\GALAXYCOMMAND_TEST_MANIFEST -ErrorAction SilentlyContinue
        }
        else {
            $env:GALAXYCOMMAND_TEST_MANIFEST = $previousManifestPath
        }
        if ($null -eq $previousVersion) {
            Remove-Item Env:\GALAXYCOMMAND_TEST_VERSION -ErrorAction SilentlyContinue
        }
        else {
            $env:GALAXYCOMMAND_TEST_VERSION = $previousVersion
        }
    }

    Write-Output "Built and validated $archivePath"
}
finally {
    if (Test-Path -LiteralPath $stagingRoot) {
        Remove-Item -LiteralPath $stagingRoot -Recurse -Force
    }
}