using System.Text;

namespace CompetitiveVerifierResolverTestLogger;

internal static class ClassNameParser
{
    /// <summary>
    /// Removes fixture and test case arguments, such as <c>(1, "a.b")</c>.
    /// </summary>
    public static string RemoveArguments(string name)
    {
        var builder = new StringBuilder(name.Length);
        var depth = 0;
        var quote = '\0';
        for (int i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (quote != '\0')
            {
                if (c == '\\') i++;
                else if (c == quote) quote = '\0';
            }
            else if (c == '(') depth++;
            else if (c == ')' && depth > 0) depth--;
            else if (depth == 0) builder.Append(c);
            else if (c is '"' or '\'') quote = c;
        }
        return builder.ToString();
    }

    public static string FromFullyQualifiedName(string fullyQualifiedName)
    {
        var name = RemoveArguments(fullyQualifiedName);
        var index = name.LastIndexOf('.');
        return index < 0 ? name : name.Substring(0, index);
    }
}
