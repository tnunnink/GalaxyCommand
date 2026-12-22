using System.Management.Automation;
using GalaxyCommand.Commands;

namespace GalaxyCommand.Tests;

public abstract class PowerShellTestBase
{
    protected PowerShell Shell = null!;
    protected string Path = null!;

    [SetUp]
    public void Setup()
    {
        Path = System.IO.Path.GetTempFileName();
        Shell = PowerShell.Create();

        Shell.AddCommand("Import-Module")
            .AddParameter("Name", typeof(ImportGalaxyCsvCommand).Assembly.Location)
            .AddParameter("ErrorAction", ActionPreference.Stop)
            .Invoke();

        Shell.Commands.Clear();
    }

    [TearDown]
    public void Cleanup()
    {
        Shell.Dispose();
        File.Delete(Path);
    }
}