using System.Management.Automation;
using CsvHelper;

namespace GalaxyCommand.Tests;

public class GalaxySchemaTests
{
    private static PSObject Row(string template, string? tag)
    {
        var row = new PSObject();
        row.Properties.Add(new PSNoteProperty("Template", template));
        row.Properties.Add(new PSNoteProperty("TagName", tag));
        return row;
    }

    [Test]
    public void WritePreservesDiscoveryOrderAndPadsMissingAndNullValues()
    {
        var schema = new GalaxySchema("Pump");
        var first = Row("Pump", "P1");
        first.Properties.Add(new PSNoteProperty("Speed", 1));
        first.Properties.Add(new PSNoteProperty("Note", null));
        schema.Append(first);
        var second = Row("pump", "P2");
        second.Properties.Add(new PSNoteProperty("Area", "A"));
        second.Properties.Add(new PSNoteProperty("speed", 2));
        schema.Append(second);

        using var output = new StringWriter();
        using (var writer = CsvWriter.Create(output, new CsvWriterOptions { ValidateFieldCount = false }, true))
            schema.Write(writer);

        Assert.That(output.ToString().ReplaceLineEndings("\n").TrimEnd('\n'),
            Is.EqualTo(":TEMPLATE=Pump\n:Tagname,Speed,Note,Area\nP1,1,,\nP2,2,,A"));
    }

    [Test]
    public void AppendRejectsDifferentTemplate()
    {
        var schema = new GalaxySchema("Pump");
        Assert.That(() => schema.Append(Row("Valve", "V1")), Throws.InvalidOperationException);
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase(" ")]
    public void AppendRequiresTagName(string? tag)
    {
        var schema = new GalaxySchema("Pump");
        Assert.That(() => schema.Append(Row("Pump", tag)), Throws.TypeOf<InvalidDataException>().With.Message.Contains("TagName"));
    }
}