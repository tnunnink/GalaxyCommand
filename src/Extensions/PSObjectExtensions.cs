using System.IO;
using System.Management.Automation;

namespace GalaxyCommand.Extensions;

/// <summary>
/// Provides extension methods for working with PowerShell objects.
/// </summary>
/// <remarks>
/// This class contains helper methods that simplify retrieving and validating values from instances of <see cref="System.Management.Automation.PSObject" />.
/// </remarks>
// ReSharper disable once InconsistentNaming
internal static class PSObjectExtensions
{
    /// <summary>
    /// Gets the string value of a required property from the specified PowerShell object.
    /// </summary>
    /// <param name="pso">The PowerShell object that contains the property.</param>
    /// <param name="name">The name of the required property.</param>
    /// <returns>The string value of the specified property.</returns>
    /// <exception cref="InvalidDataException">Thrown when the specified property value is null.</exception>
    internal static string GetRequiredPropertyValue(this PSObject pso, string name)
    {
        var value = pso.Properties[name]?.Value?.ToString();

        if (value is null || string.IsNullOrWhiteSpace(value))
            throw new InvalidDataException($"Property name '{name}' is required.");

        return value;
    }
}