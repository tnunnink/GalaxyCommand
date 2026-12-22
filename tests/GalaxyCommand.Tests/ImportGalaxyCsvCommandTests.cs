using System.Management.Automation;

namespace GalaxyCommand.Tests;

public class ImportGalaxyCsvCommandTests : PowerShellTestBase
{

    [Test]
    public void ImportMapsSectionsAndNormalizesTypedHeaders()
    {
        File.WriteAllText(Path, ":template= Pump \n:Tagname,Speed(MxInteger)\nP1,001\n:TEMPLATE=Valve\n:Tagname,Note\nV1,\n");
        
        var rows = Shell.AddCommand("Import-GalaxyCsv").AddParameter("LiteralPath", Path).Invoke();
        
        Assert.That(rows, Has.Count.EqualTo(2));
        Assert.That(rows[0].Properties["Template"].Value, Is.EqualTo("Pump"));
        Assert.That(rows[0].Properties["TagName"].Value, Is.EqualTo("P1"));
        Assert.That(rows[0].Properties["Speed"].Value, Is.EqualTo("001"));
        Assert.That(rows[1].Properties["Template"].Value, Is.EqualTo("Valve"));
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
        File.WriteAllText(Path, csv);
        Shell.AddCommand("Import-GalaxyCsv").AddArgument(Path);
        Assert.That(() => Shell.Invoke(), Throws.InstanceOf<RuntimeException>().With.Message.Contains(message));
    }

}