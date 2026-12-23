namespace GalaxyCommand.Tests;

public class GalaxyCsvScriptTests : PowerShellTestBase
{
    [Test]
    public void ValidFixturesRoundTripThroughImportAndExportCommands()
    {
        var fixturePath = System.IO.Path.Combine(TestContext.CurrentContext.TestDirectory, "TestData", "Import");
        var scriptPath = System.IO.Path.Combine(TestContext.CurrentContext.TestDirectory, "Scripts",
            "ImportExportRoundTrip.Tests.ps1");

        var output = Shell.AddScript(File.ReadAllText(scriptPath))
            .AddArgument(fixturePath)
            .AddArgument(Path)
            .Invoke();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Shell.Streams.Error, Is.Empty);
            Assert.That(output.Select(item => item.BaseObject.ToString()),
                Is.EqualTo(new[] { "Galaxy CSV import/export round-trip tests passed." }));
        }
    }

    [Test]
    public void InvalidFixturesAreRejectedByImportCommand()
    {
        var fixturePath =
            System.IO.Path.Combine(TestContext.CurrentContext.TestDirectory, "TestData", "Import", "Invalid");
        var scriptPath = System.IO.Path.Combine(TestContext.CurrentContext.TestDirectory, "Scripts",
            "InvalidGalaxyCsv.Tests.ps1");

        var output = Shell.AddScript(File.ReadAllText(scriptPath))
            .AddArgument(fixturePath)
            .Invoke();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(Shell.Streams.Error, Is.Empty);
            Assert.That(output.Select(item => item.BaseObject.ToString()),
                Is.EqualTo(new[] { "Galaxy CSV invalid-input tests passed." }));
        }
    }
}