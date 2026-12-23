# Contributing

Building and testing from source needs PowerShell 7.4+ and the .NET 10 SDK.

## Build and test

From the repository root:

```powershell
dotnet build .\src\GalaxyCommand.csproj -c Release
Import-Module .\src\bin\Release\netstandard2.0\GalaxyCommand.psd1
.\tests\Smoke.Tests.ps1 -ManifestPath .\src\bin\Release\netstandard2.0\GalaxyCommand.psd1
```

## Releases

The GitHub Actions workflow tests and packages the module on pushes and pull requests.
To publish a release:

1. Update `ModuleVersion` in `src/GalaxyCommand.psd1` and commit.
2. Push a matching version tag such as `v0.1.0`. The workflow rejects tags that don't
   match the manifest version.

The workflow attaches the validated ZIP to a GitHub Release and publishes the same
package to PowerShell Gallery. This needs a repository Actions secret named
`PSGALLERY_API_KEY`. Gallery versions are immutable, so publish each version once.

To run the same packaging and validation locally:

```powershell
.\build\Build-Module.ps1
```
