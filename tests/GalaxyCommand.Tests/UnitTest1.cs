using System.Management.Automation;
using GalaxyCommand.Commands;

namespace GalaxyCommand.Tests;

public class GalaxyCsvTests
{
    private PowerShell _shell = null!;
    private string _path = null!;

    [SetUp]
    public void Setup()
    {
        _path = Path.GetTempFileName();
        _shell = PowerShell.Create();
        _shell.AddCommand("Import-Module").AddParameter("Name", typeof(ImportGalaxyCsvCommand).Assembly.Location)
            .AddParameter("ErrorAction", ActionPreference.Stop).Invoke();
        _shell.Commands.Clear();
    }

    [TearDown]
    public void Cleanup()
    {
        _shell.Dispose();
        File.Delete(_path);
    }

    [Test]
    public void ImportMapsSectionsAndNormalizesTypedHeaders()
    {
        File.WriteAllText(_path, ":template= Pump \n:Tagname,Speed(MxInteger)\nP1,001\n:TEMPLATE=Valve\n:Tagname,Note\nV1,\n");
        
        var rows = _shell.AddCommand("Import-GalaxyCsv").AddParameter("LiteralPath", _path).Invoke();
        
        Assert.That(rows, Has.Count.EqualTo(2));
        Assert.That(rows[0].Properties["Template"].Value, Is.EqualTo("Pump"));
        Assert.That(rows[0].Properties["TagName"].Value, Is.EqualTo("P1"));
        Assert.That(rows[0].Properties["Speed"].Value, Is.EqualTo("001"));
        Assert.That(rows[1].Properties["Template"].Value, Is.EqualTo("Valve"));
        Assert.That(rows[1].Properties["Note"].Value, Is.EqualTo(""));
    }

    [Test]
    public void ExportGroupsPipelineRowsAndRoundTripsQuotedText()
    {
        _shell.AddScript("""
            [pscustomobject]@{Template='Pump';TagName='P1';Note="one, `"two`"`nthree"}
            [pscustomobject]@{Template='Valve';TagName='V1'}
            [pscustomobject]@{Template='pump';TagName='P2';Note=''}
            """)
            .AddCommand("Export-GalaxyCsv")
            .AddArgument(_path)
            .Invoke();
        
        Assert.That(File.ReadAllLines(_path), Does.Contain(":Tagname,Note"));
        _shell.Commands.Clear();
        var rows = _shell.AddCommand("Import-GalaxyCsv").AddArgument(_path).Invoke();
        Assert.That(rows.Select(row => row.Properties["TagName"].Value), Is.EqualTo(new[] { "P1", "P2", "V1" }));
        Assert.That(rows[0].Properties["Note"].Value, Is.EqualTo("one, \"two\"\nthree"));
        Assert.That(rows[1].Properties["Note"].Value, Is.EqualTo(""));
    }

    [TestCase("plain csv", "No :TEMPLATE=")]
    [TestCase(":TEMPLATE=Pump", "Expected a template name")]
    [TestCase(":TEMPLATE=Pump\nName", "Expected :Tagname")]
    [TestCase(":TEMPLATE=Pump\n:Tagname,Speed,speed(MxInteger)", "Duplicate")]
    [TestCase(":TEMPLATE=Pump\n:Tagname,Template", "reserved")]
    [TestCase(":TEMPLATE=Pump\n:Tagname,Speed\nP1", "Invalid tag or field count")]
    [TestCase(":TEMPLATE=Pump\n:Tagname,Speed\n ,1", "Invalid tag or field count")]
    public void ImportRejectsMalformedCsv(string csv, string message)
    {
        File.WriteAllText(_path, csv);
        _shell.AddCommand("Import-GalaxyCsv").AddArgument(_path);
        Assert.That(() => _shell.Invoke(), Throws.InstanceOf<RuntimeException>().With.Message.Contains(message));
    }

    [TestCase("[pscustomobject]@{TagName='P1'}", "Template and TagName")]
    [TestCase("[pscustomobject]@{Template='Pump';TagName=' '}", "Template and TagName")]
    [TestCase("[pscustomobject]@{Template='Pump';TagName='P1';Note=$null}", "Null value")]
    [TestCase("[pscustomobject]@{Template='Pump';TagName='P1';':Tagname'='x'}", "Invalid Galaxy header")]
    [TestCase("[pscustomobject]@{Template='Pump';TagName='P1'}; [pscustomobject]@{Template='Pump';TagName='P2';Speed=1}", "Incompatible columns")]
    public void ExportRejectsInvalidRows(string script, string message)
    {
        _shell.AddScript(script).AddCommand("Export-GalaxyCsv").AddArgument(_path);
        Assert.That(() => _shell.Invoke(), Throws.InstanceOf<RuntimeException>().With.Message.Contains(message));
    }
}