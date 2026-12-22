using System;
using System.Management.Automation;
using System.Collections.Generic;
using System.IO;
using CsvHelper;
using GalaxyCommand.Extensions;
using JetBrains.Annotations;
using Microsoft.PowerShell.Commands;

namespace GalaxyCommand.Commands;

/// <summary>
/// PowerShell cmdlet that exports pipeline objects to a Galaxy CSV file.
/// </summary>
/// <remarks>
/// The command reads input objects containing Galaxy metadata, including a template name and tag name,
/// collects non-reserved object properties as Galaxy attributes, and writes the accumulated data as
/// template-based CSV sections. Output is written after all pipeline input has been processed.
/// The command supports PowerShell confirmation semantics through ShouldProcess, including WhatIf and Confirm.
/// </remarks>
[Cmdlet(VerbsData.Export, "GalaxyCsv", DefaultParameterSetName = PathParameterSet, SupportsShouldProcess = true)]
[PublicAPI]
public sealed class ExportGalaxyCsvCommand : PSCmdlet
{
    private const string PathParameterSet = "Path";
    private const string LiteralPathParameterSet = "LiteralPath";

    /// <summary>
    /// Stores the accumulated Galaxy CSV schemas keyed by template name.
    /// </summary>
    /// <remarks>
    /// Template names are compared using the Galaxy string comparer so that rows for the same template are grouped consistently regardless of casing.
    /// </remarks>
    private readonly Dictionary<string, GalaxySchema> _schemas = new(GalaxyStrings.Comparer);

    /// <summary>
    /// Gets or sets the pipeline object containing the Galaxy CSV row data to export.
    /// </summary>
    /// <remarks>
    /// The object must provide non-empty Template and TagName values used to determine the output section and tag record.
    /// </remarks>
    [Parameter(Mandatory = true, ValueFromPipeline = true, ValueFromPipelineByPropertyName = true)]
    public PSObject? InputObject { get; set; }

    /// <summary>
    /// Specifies the PowerShell path to the output Galaxy CSV file.
    /// </summary>
    /// <remarks>
    /// Relative paths are resolved against the current PowerShell location, and wildcard characters are not accepted.
    /// </remarks>
    [Parameter(Position = 0, ParameterSetName = PathParameterSet, Mandatory = true)]
    [ValidateNotNullOrEmpty]
    public string? Path { get; set; }

    /// <summary>
    /// Gets or sets the literal output file path used for exporting Galaxy CSV data without wildcard interpretation.
    /// </summary>
    [Parameter(Position = 0, ParameterSetName = LiteralPathParameterSet, Mandatory = true)]
    [ValidateNotNullOrEmpty]
    public string? LiteralPath { get; set; }

    /// <summary>
    /// Gets or sets property that sets force parameter.
    /// </summary>
    [Parameter]
    public SwitchParameter Force { get; set; }

    /// <summary>
    /// Gets or sets property that prevents file overwrite.
    /// </summary>
    [Parameter]
    [Alias("NoOverwrite")]
    public SwitchParameter NoClobber { get; set; }

    /// <summary>
    /// Processes the current pipeline object and adds it to the Galaxy schema associated with its template.
    /// </summary>
    /// <remarks>
    /// Objects without a current input value are ignored. The template value is read from the required template
    /// property, then used to find or create the accumulated schema for that template before appending the object.
    /// </remarks>
    protected override void ProcessRecord()
    {
        if (InputObject is not { } pso) return;

        var template = pso.GetRequiredPropertyValue(GalaxyStrings.Template);

        if (_schemas.TryGetValue(template, out var existing))
        {
            existing.Append(pso);
            return;
        }

        var schema = new GalaxySchema(template);
        schema.Append(pso);
        _schemas[template] = schema;
    }

    /// <summary>
    /// Writes all collected Galaxy CSV sections to the resolved output path after pipeline input has been processed.
    /// </summary>
    /// <remarks>
    /// Each section is emitted with a template marker record followed by the header and data records accumulated during
    /// processing. Field count validation is disabled to support Galaxy CSV sections with varying record shapes.
    /// </remarks>
    protected override void EndProcessing()
    {
        var resolvedPath = ResolvePathForExport();

        if (File.Exists(resolvedPath))
        {
            if (NoClobber)
            {
                ThrowTerminatingError(new ErrorRecord(
                    new IOException($"The file '{resolvedPath}' already exists and -NoClobber was specified."),
                    "FileExistsAndNoClobberSpecified",
                    ErrorCategory.ResourceExists,
                    resolvedPath));
                return;
            }

            // Handle read-only files if -Force was specified
            var fileInfo = new FileInfo(resolvedPath);
            if (fileInfo.IsReadOnly)
            {
                if (Force)
                {
                    fileInfo.IsReadOnly = false;
                }
                else
                {
                    ThrowTerminatingError(new ErrorRecord(
                        new UnauthorizedAccessException(
                            $"The file '{resolvedPath}' is read-only. Use -Force to overwrite."),
                        "FileIsReadOnly",
                        ErrorCategory.PermissionDenied,
                        resolvedPath));
                    return;
                }
            }
        }

        // Supports -WhatIf and -Confirm out of the box
        if (!ShouldProcess(resolvedPath, "Export Galaxy CSV"))
            return;

        using var writer = File.CreateText(resolvedPath);
        using var csv = CsvWriter.Create(writer, new CsvWriterOptions { ValidateFieldCount = false }, true);

        foreach (var schema in _schemas.Values)
        {
            schema.Write(csv);
        }
    }

    /// <summary>
    /// Resolves the configured export path to an unresolved file system provider path.
    /// </summary>
    /// <remarks>
    /// The method accepts either Path or LiteralPath, rejects empty values, rejects wildcard characters for non-literal paths,
    /// and ensures the resolved provider is the file system provider before returning the target path.
    /// </remarks>
    /// <return>
    /// The unresolved file system path to use as the export destination.
    /// </return>
    /// <exception cref="ArgumentException">
    /// The export path is empty, whitespace, or contains wildcard characters when specified through Path.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The resolved path targets a non-file-system PowerShell provider.
    /// </exception>
    private string ResolvePathForExport()
    {
        var path = Path ?? LiteralPath ?? string.Empty;
        var isLiteralPath = Path is null && LiteralPath is not null;

        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Path cannot be empty.", nameof(path));

        // 1. Reject wildcards if not literal (can't export to *.csv)
        if (!isLiteralPath && WildcardPattern.ContainsWildcardCharacters(path))
            throw new ArgumentException("Export path cannot contain wildcard characters.", nameof(path));

        // 2. Resolve relative to PowerShell's current location ($PWD) and get provider info
        var resolvedPath = SessionState.Path.GetUnresolvedProviderPathFromPSPath(path, out var provider, out _);

        // 3. Ensure it's a file system path, not Registry / Cert drive
        if (provider.ImplementingType != typeof(FileSystemProvider))
            throw new InvalidOperationException(
                $"Cannot export to provider '{provider.Name}'. Only FileSystem paths are supported.");

        return resolvedPath;
    }
}