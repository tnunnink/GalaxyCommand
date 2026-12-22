using System.Management.Automation;

namespace GalaxyCommand.Tests;

public class ExportGalaxyCsvCommandTests : PowerShellTestBase
{
    private void Export(string script)
    {
        Shell.AddScript(script).AddCommand("Export-GalaxyCsv").AddParameter("Path", Path).Invoke();
        Assert.That(Shell.Streams.Error, Is.Empty);
        Shell.Commands.Clear();
    }

    [Test]
    public void ExportGroupsPipelineRowsAndRoundTripsQuotedText()
    {
        Export("""
            [pscustomobject]@{Template='Pump';TagName='P1';Note="one, `"two`"`nthree"}
            [pscustomobject]@{Template='Valve';TagName='V1'}
            [pscustomobject]@{Template='pump';TagName='P2';Note=''}
            """);
        
        Assert.That(File.ReadAllLines(Path), Does.Contain(":Tagname,Note"));
        
        var rows = Shell.AddCommand("Import-GalaxyCsv").AddArgument(Path).Invoke();
        
        using (Assert.EnterMultipleScope())
        {
            Assert.That(rows.Select(row => row.Properties["TagName"].Value), Is.EqualTo(new[] { "P1", "P2", "V1" }));
            Assert.That(rows[0].Properties["Note"].Value, Is.EqualTo("one, \"two\"\nthree"));
            Assert.That(rows[1].Properties["Note"].Value, Is.EqualTo(""));
        }
    }

    [Test]
    public void ExportUnionsAttributesAcrossInstancesUnderSameTemplate()
    {
        Export("""
            [pscustomobject]@{Template='Pump';TagName='P1'}
            [pscustomobject]@{Template='pump';TagName='P2';Speed=1}
            """);
        Assert.That(File.ReadAllLines(Path).Where(line => line.Length > 0),
            Is.EqualTo(new[] { ":TEMPLATE=Pump", ":Tagname,Speed", "P1,", "P2,1" }));
    }

    [Test]
    public void ExportWritesNullAsEmptyCell()
    {
        Export("[pscustomobject]@{Template='Pump';TagName='P1';Note=$null}");
        Assert.That(File.ReadAllLines(Path), Does.Contain(":Tagname,Note").And.Contain("P1,"));
    }

    [Test]
    public void ExportIgnoresReservedTagHeader()
    {
        Export("[pscustomobject]@{Template='Pump';TagName='P1';':Tagname'='x';':TEMPLATE='='x';':Other'='x';Speed=1}");
        Assert.That(File.ReadAllLines(Path), Does.Contain(":Tagname,Speed").And.Contain("P1,1"));
    }

    [TestCase("[pscustomobject]@{TagName='P1'}", "Template")]
    [TestCase("[pscustomobject]@{Template=' ';TagName='P1'}", "Template")]
    [TestCase("[pscustomobject]@{Template='Pump'}", "TagName")]
    [TestCase("[pscustomobject]@{Template='Pump';TagName=' '}", "TagName")]
    public void ExportRejectsInvalidRows(string script, string property)
    {
        Assert.That(() => Export(script), Throws.InstanceOf<RuntimeException>()
            .With.Message.Contains($"Property name '{property}' is required."));
    }
}