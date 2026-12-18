using System;
using System.Management.Automation;

namespace GalaxyCommands;

[Cmdlet(VerbsData.Import, "AvevaCsv")]
public sealed class ImportAvevaCsvCommand : PSCmdlet
{
    [Parameter(Mandatory = true, Position = 0)]
    [ValidateNotNullOrEmpty]
    public string LiteralPath { get; set; } = string.Empty;

    protected override void ProcessRecord()
    {
        throw new NotImplementedException("Import-AvevaCsv is not implemented yet.");
    }
}
