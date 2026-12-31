using System.Collections.Immutable;

namespace CompetitiveVerifierCsResolver.Models;

internal static class MsBuildProperties
{
    /// <summary>
    /// Parses <c>key=value</c> pairs separated by semicolons. Later values win.
    /// </summary>
    public static ImmutableDictionary<string, string> Parse(IEnumerable<string> tokens)
    {
        var builder = ImmutableDictionary.CreateBuilder<string, string>();
        foreach (var property in tokens.SelectMany(t => t.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)))
        {
            var index = property.IndexOf('=');
            if (index <= 0)
                throw new FormatException($"Invalid property: '{property}'. Specify it as key=value.");

            builder[property[..index]] = property[(index + 1)..];
        }
        return builder.ToImmutable();
    }
}
