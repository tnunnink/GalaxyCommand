using System;
using System.Management.Automation;

namespace GalaxyCommands;

[Cmdlet(VerbsData.Export, "GalaxyCsv")]
public sealed class ExportGalaxyCsvCommand : PSCmdlet
{
    [Parameter(Mandatory = true, ValueFromPipeline = true)]
    public PSObject InputObject { get; set; } = null!;

    [Parameter(Mandatory = true, Position = 0)]
    [ValidateNotNullOrEmpty]
    public string LiteralPath { get; set; } = string.Empty;

    protected override void BeginProcessing()
    {
        throw new NotImplementedException("Export-GalaxyCsv is not implemented yet.");
    }
}
