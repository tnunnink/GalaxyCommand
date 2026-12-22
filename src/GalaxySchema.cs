using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Management.Automation;
using CsvHelper;
using GalaxyCommand.Extensions;

namespace GalaxyCommand;

/// <summary>
/// Represents an accumulated Galaxy CSV schema for a single template.
/// </summary>
/// <param name="template">The template name associated with the schema.</param>
/// <remarks>
/// The schema collects rows that share the same template, tracks non-reserved property names as CSV headers,
/// and writes the template marker, header row, and appended records to a CSV writer.
/// </remarks>
public class GalaxySchema(string template)
{
    /// <summary>
    /// Stores the schema template name used when writing the template marker record.
    /// </summary>
    private readonly string _template = template;

    /// <summary>
    /// Stores the ordered header fields written to the schema output,
    /// beginning with the tag name column and extended with discovered row properties.
    /// </summary>
    private readonly List<string> _headers = [];

    /// <summary>
    /// Tracks non-reserved row property names that have already been added to the schema headers.
    /// </summary>
    private readonly HashSet<string> _seen = new(GalaxyStrings.Comparer);

    /// <summary>
    /// Stores the schema rows appended for later output to the CSV writer.
    /// </summary>
    private readonly List<PSObject> _rows = [];

    /// <summary>
    /// Appends a row to the schema and records any non-reserved property names as headers.
    /// </summary>
    /// <param name="row">The PowerShell object row to add to the schema.</param>
    public void Append(PSObject row)
    {
        ValidateTemplate(row);
        ValidateTagName(row);

        foreach (var property in row.Properties)
        {
            if (GalaxyStrings.IsReserved(property.Name)) continue;

            if (_seen.Add(property.Name))
                _headers.Add(property.Name);
        }

        _rows.Add(row);
    }

    /// <summary>
    /// Writes the schema template marker, headers, and appended rows to the specified CSV writer.
    /// </summary>
    /// <param name="writer">The CSV writer used to output the schema records.</param>
    public void Write(CsvWriter writer)
    {
        writer.WriteField(GalaxyStrings.Marker + _template);
        writer.EndRecord();

        writer.WriteField(GalaxyStrings.Tag);
        _headers.ForEach(writer.WriteField);
        writer.EndRecord();

        foreach (var row in _rows)
        {
            writer.WriteField(row.GetRequiredPropertyValue(GalaxyStrings.TagName));

            foreach (var header in _headers)
            {
                var value = row.Properties[header]?.Value ?? string.Empty;
                writer.WriteField(Convert.ToString(value, CultureInfo.InvariantCulture));
            }

            writer.EndRecord();
        }

        writer.EndRecord();
    }

    /// <summary>
    /// Validates that the row belongs to the current schema template.
    /// </summary>
    /// <param name="row">The PowerShell object row whose template value is checked.</param>
    /// <exception cref="InvalidOperationException">Thrown when the row template does not match the schema template.</exception>
    private void ValidateTemplate(PSObject row)
    {
        var template = row.GetRequiredPropertyValue(GalaxyStrings.Template);

        if (!GalaxyStrings.Comparer.Equals(template, _template))
            throw new InvalidOperationException(
                $"Cannot add row with template '{template}' to schema group for template '{_template}'.");
    }

    /// <summary>
    /// Validates that the row contains a non-empty tag name value.
    /// </summary>
    /// <param name="row">The PowerShell object row to validate.</param>
    /// <exception cref="InvalidDataException">Thrown when the tag name value is null, empty, or whitespace.</exception>
    private static void ValidateTagName(PSObject row)
    {
        row.GetRequiredPropertyValue(GalaxyStrings.TagName);
    }
}