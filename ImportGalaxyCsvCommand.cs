using System;
using System.Management.Automation;

namespace GalaxyCommands;

[Cmdlet(VerbsData.Import, "GalaxyCsv")]
public sealed class ImportGalaxyCsvCommand : PSCmdlet
{
    [Parameter(Mandatory = true, Position = 0)]
    [ValidateNotNullOrEmpty]
    public string LiteralPath { get; set; } = string.Empty;

    protected override void ProcessRecord()
    {
        throw new NotImplementedException("Import-GalaxyCsv is not implemented yet.");
    }
}
