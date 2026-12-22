using System;
using System.Collections.Generic;

namespace GalaxyCommand;

/// <summary>
/// Defines shared template markers, tag names, and name comparison rules.
/// </summary>
internal static class GalaxyStrings
{
    /// <summary>
    /// Compares names using ordinal rules without regard to case.
    /// </summary>
    internal static readonly StringComparer Comparer = StringComparer.OrdinalIgnoreCase;

    /// <summary>
    /// The prefix that introduces a template value.
    /// </summary>
    internal const string Marker = ":TEMPLATE=";

    /// <summary>
    /// The colon-prefixed form of the tag name field.
    /// </summary>
    internal const string Tag = ":Tagname";

    /// <summary>
    /// The template field name.
    /// </summary>
    internal const string Template = nameof(Template);

    /// <summary>
    /// The tag name field without the leading colon.
    /// </summary>
    internal const string TagName = nameof(TagName);

    /// <summary>
    /// Creates a new case-insensitive set of reserved template and tag names.
    /// </summary>
    internal static HashSet<string> ReservedNames() => new(Comparer) { Template, TagName, Tag };

    /// <summary>
    /// Determines whether the specified name is a reserved template or tag name field.
    /// </summary>
    /// <param name="name">The name to compare with the reserved field names.</param>
    /// <returns>
    /// <see langword="true" /> if the specified name matches a reserved field name
    /// using case-insensitive ordinal comparison; otherwise, <see langword="false" />.
    /// </returns>
    internal static bool IsReserved(string name) => name.StartsWith(":", StringComparison.Ordinal) || ReservedNames().Contains(name);
}