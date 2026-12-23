# Galaxy CSV samples

These standalone PowerShell examples demonstrate importing the valid CSV fixtures and exporting selected rows. They use the module built by the project and resolve fixture paths relative to the scripts, so they can be launched from any working directory.

From the project root (`src`), build the module and run the samples in PowerShell 7:

```powershell
dotnet build .\GalaxyCommand.csproj
pwsh -NoProfile -File ..\tests\GalaxyCommand.Tests\Samples\Import-Examples.ps1
pwsh -NoProfile -File ..\tests\GalaxyCommand.Tests\Samples\Export-ValveExample.ps1
```

For a Release build, add `-c Release` to `dotnet build` and pass `-Configuration Release` to each script.

`Import-Examples.ps1` displays imported values from the single-template and quoted-values fixtures. `Export-ValveExample.ps1` imports the multi-template fixture, exports only the Valve rows to a uniquely named temporary CSV, imports that file to display the result, and removes it afterward.