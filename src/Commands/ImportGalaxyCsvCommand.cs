using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Management.Automation;
using System.Linq;
using System.IO;
using System.Text.RegularExpressions;
using CsvHelper;
using JetBrains.Annotations;
using Microsoft.PowerShell.Commands;

namespace GalaxyCommand.Commands;

/// <summary>
/// Imports Galaxy-formatted CSV data and writes each parsed data row as a PowerShell object.
/// </summary>
/// <remarks>
/// Reads an RFC 4180 CSV file containing one or more Galaxy template sections identified by
/// the Galaxy template marker. For each template section, the command reads the template name,
/// column headers, and subsequent records, then emits objects containing the template name and
/// values mapped to the section's column names.
/// </remarks>
/// <exception cref="System.IO.InvalidDataException">
/// Thrown when the input file does not contain a template section, when a row has an invalid
/// field count, or when a required tag value is missing.
/// </exception>
[Cmdlet(VerbsData.Import, "GalaxyCsv", DefaultParameterSetName = PathParameterSet)]
[PublicAPI]
public sealed class ImportGalaxyCsvCommand : PSCmdlet
{
    private const string PathParameterSet = "Path";
    private const string LiteralPathParameterSet = "LiteralPath";

    /// <summary>
    /// Gets or sets the path to one or more Galaxy-formatted CSV files to import.
    /// </summary>
    /// <remarks>
    /// Accepts provider-qualified PowerShell paths and supports values supplied from the pipeline or by property name.
    /// </remarks>
    [Parameter(
        Position = 0,
        ParameterSetName = PathParameterSet,
        Mandatory = true,
        ValueFromPipeline = true,
        ValueFromPipelineByPropertyName = true)]
    [ValidateNotNullOrEmpty]
    public string[] Path { get; set; } = [];

    /// <summary>
    /// Gets or sets the literal path to one or more Galaxy-formatted CSV files to import.
    /// </summary>
    /// <remarks>
    /// Accepts exact PowerShell paths without wildcard expansion and supports values supplied from the pipeline or by property name.
    /// </remarks>
    [Parameter(
        ParameterSetName = LiteralPathParameterSet,
        Mandatory = true,
        ValueFromPipelineByPropertyName = true)]
    [Alias("PSPath", "LP")]
    [ValidateNotNullOrEmpty]
    public string[] LiteralPath { get; set; } = [];

    /// <summary>
    /// Processes the specified Galaxy CSV file and writes each parsed template data row to the PowerShell pipeline.
    /// </summary>
    /// <remarks>
    /// Resolves the configured path, reads the CSV content using RFC 4180 rules, detects Galaxy template sections,
    /// maps each data row to the active section's column names, and emits the resulting objects.
    /// </remarks>
    /// <exception cref="InvalidDataException">
    /// Thrown when no template section is found, a template section is malformed, a row has an invalid field count,
    /// or a required tag value is missing.
    /// </exception>
    protected override void ProcessRecord()
    {
        var resolvedPaths = ResolveInputPaths();

        foreach (var filePath in resolvedPaths)
        {
            ProcessFile(filePath);
        }
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="filePath"></param>
    /// <exception cref="InvalidDataException"></exception>
    private void ProcessFile(string filePath)
    {
        using var reader = File.OpenText(filePath);
        using var csv = CsvReader.Create(reader, new CsvReaderOptions
        {
            Mode = CsvMode.Rfc4180,
            HasHeader = false,
            Separator = ',',
            AllowLineBreaksInQuotes = true,
            SkipEmptyLines = true
        }, true);

        string[]? names = null;
        var template = string.Empty;

        while (csv.Read())
        {
            var fields = Enumerable.Range(0, csv.FieldCount).Select(csv.GetString).ToArray();

            if (fields.Length == 1 && fields[0].StartsWith(GalaxyStrings.Marker, StringComparison.OrdinalIgnoreCase))
            {
                template = ReadTemplate(fields, csv);
                names = ReadHeader(csv);
                continue;
            }

            if (names is null) continue;
            var row = CreateRow(fields, names, template, csv);
            WriteObject(row);
        }

        if (names == null) throw new InvalidDataException("No :TEMPLATE= section found.");
    }

    /// <summary>
    /// Reads the template name from a Galaxy CSV template marker row and advances the CSV reader to the following header row.
    /// </summary>
    /// <param name="fields">The fields from the current CSV row, where the first field contains the template marker and name.</param>
    /// <param name="csv">The CSV reader positioned on the template marker row.</param>
    /// <return>The trimmed template name from the current template section.</return>
    /// <exception cref="InvalidDataException">Thrown when the template name is empty or the marker row is not followed by a header row.</exception>
    private static string ReadTemplate(string[] fields, CsvReader csv)
    {
        var template = fields[0].Substring(GalaxyStrings.Marker.Length).Trim();

        if (template.Length == 0 || !csv.Read())
            throw new InvalidDataException("Expected a template name followed by a header row.");

        return template;
    }

    /// <summary>
    /// Reads and validates the column names from the current Galaxy CSV header row.
    /// </summary>
    /// <param name="csv">The CSV reader positioned on the header row for the current template section.</param>
    /// <return>An array of normalized property names corresponding to the CSV columns.</return>
    /// <exception cref="InvalidDataException">Thrown when the first header is not the expected tag header, or when a header is empty, reserved, or duplicated.</exception>
    private static string[] ReadHeader(CsvReader csv)
    {
        if (!GalaxyStrings.Comparer.Equals(csv.GetString(0), GalaxyStrings.Tag))
            throw new InvalidDataException($"Expected {GalaxyStrings.Tag} as the first header.");

        var names = new string[csv.FieldCount];
        names[0] = GalaxyStrings.TagName;
        var seen = GalaxyStrings.ReservedNames();

        for (var i = 1; i < names.Length; i++)
        {
            var header = csv.GetString(i);
            names[i] = Regex.Replace(header, @"\(Mx[^()]+\)\z", "", RegexOptions.IgnoreCase);
            if (string.IsNullOrWhiteSpace(names[i]) || !seen.Add(names[i]))
                throw new InvalidDataException($"Duplicate, reserved or empty Galaxy header: '{header}'.");
        }

        return names;
    }

    /// <summary>
    /// Creates a PowerShell object for a single Galaxy CSV data row.
    /// </summary>
    /// <param name="fields">The field values read from the current CSV row.</param>
    /// <param name="names">The property names corresponding to the field values.</param>
    /// <param name="template">The name of the template section containing the row.</param>
    /// <param name="csv">The CSV reader providing row context for validation errors.</param>
    /// <return>A PowerShell object containing the template name and the row values as note properties.</return>
    /// <exception cref="InvalidDataException">Thrown when the row has an invalid field count or an empty tag field.</exception>
    private static PSObject CreateRow(string[] fields, string[] names, string template, CsvReader csv)
    {
        if (fields.Length != names.Length || string.IsNullOrWhiteSpace(fields[0]))
            throw new InvalidDataException($"Invalid tag or field count in {template} at row {csv.RowNumber}.");

        var row = new PSObject();
        row.Properties.Add(new PSNoteProperty("Template", template));
        for (var i = 0; i < names.Length; i++)
            row.Properties.Add(new PSNoteProperty(names[i], fields[i]));
        return row;
    }

    /// <summary>
    /// Resolves the command input paths to file system paths according to the active parameter set.
    /// </summary>
    /// <remarks>
    /// Uses literal path resolution for the literal path parameter set and wildcard-aware provider path resolution otherwise.
    /// Validates that each resolved path belongs to the file system provider and refers to an existing file before returning it.
    /// Non-empty input values that fail resolution or validation are reported as path-related errors.
    /// </remarks>
    /// <return>
    /// A sequence of resolved file system paths for the supplied command input.
    /// </return>
    private IEnumerable<string> ResolveInputPaths()
    {
        var paths = new List<string>();
        var inputList = ParameterSetName == LiteralPathParameterSet ? LiteralPath : Path;
        var isLiteral = ParameterSetName == LiteralPathParameterSet;

        foreach (var path in inputList)
        {
            if (string.IsNullOrWhiteSpace(path)) continue;

            try
            {
                var resolved = isLiteral
                    ? [SessionState.Path.GetUnresolvedProviderPathFromPSPath(path, out var provider, out _)]
                    : SessionState.Path.GetResolvedProviderPathFromPSPath(path, out provider);

                EnsureFileSystemProvider(provider);
                EnsureFilesExist(resolved);
                paths.AddRange(resolved);
            }
            catch (PipelineStoppedException)
            {
                throw;
            }
            catch (Exception ex)
            {
                WriteError(new ErrorRecord(ex, "Failed to resolve path", ErrorCategory.ObjectNotFound, path));
            }
        }

        return paths;
    }

    /// <summary>
    /// Verifies that the specified PowerShell provider is the file system provider.
    /// </summary>
    /// <remarks>
    /// Terminates the command when the resolved path belongs to a non-file-system provider, because Galaxy CSV import
    /// requires paths that can be accessed through the local file system.
    /// </remarks>
    /// <param name="provider">
    /// The provider associated with the resolved PowerShell path.
    /// </param>
    /// <exception cref="InvalidOperationException">
    /// Thrown as a terminating error when the provider is not the file system provider.
    /// </exception>
    private void EnsureFileSystemProvider(ProviderInfo provider)
    {
        if (provider.ImplementingType != typeof(FileSystemProvider))
        {
            ThrowTerminatingError(new ErrorRecord(
                new InvalidOperationException(
                    $"Cannot import from provider '{provider.Name}'. Only FileSystem paths are supported."),
                "InvalidProvider",
                ErrorCategory.InvalidArgument,
                provider));
        }
    }

    /// <summary>
    /// Verifies that each specified file path exists before processing continues.
    /// </summary>
    /// <param name="paths">
    /// The file paths to validate.
    /// </param>
    /// <remarks>
    /// Writes a terminating PowerShell error when any path does not refer to an existing file.
    /// </remarks>
    private void EnsureFilesExist(Collection<string> paths)
    {
        foreach (var path in paths)
        {
            if (!File.Exists(path))
            {
                ThrowTerminatingError(new ErrorRecord(
                    new FileNotFoundException($"Cannot find path '{path}' because it does not exist.", path),
                    "PathNotFound",
                    ErrorCategory.ObjectNotFound,
                    path));
            }
        }
    }
}