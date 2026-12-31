using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Collections.Immutable;
using System.Text.RegularExpressions;

namespace CompetitiveVerifierCsResolver.Resolve;

internal partial class UrlFinder : CSharpSyntaxWalker
{
    private readonly CancellationToken cancellationToken;

    private readonly ImmutableHashSet<string>.Builder urlsBuilder = ImmutableHashSet.CreateBuilder<string>();
    public ImmutableHashSet<string> Urls => urlsBuilder.ToImmutable();

    public UrlFinder(CancellationToken cancellationToken) : base(SyntaxWalkerDepth.Trivia)
    {
        this.cancellationToken = cancellationToken;
    }

    public override void VisitTrivia(SyntaxTrivia trivia)
    {
        var text = trivia.SyntaxTree?.GetText(cancellationToken).ToString(trivia.Span);
        if (text is null) return;
        foreach (var url in EnumerateEmbeddedUrls(text))
        {
            urlsBuilder.Add(url);
        }
    }


    [GeneratedRegex(@"https?://[^\s""<>`]*")]
    private static partial Regex EmbeddedUrlsRegex();
    static IEnumerable<string> EnumerateEmbeddedUrls(string content)
    {
        var regex = EmbeddedUrlsRegex();
        foreach (var m in regex.Matches(content).AsEnumerable())
        {
            yield return TrimTrailingPunctuation(m.Value);
        }
    }

    /// <summary>
    /// Removes punctuation that belongs to the surrounding text. Balanced brackets are part of the URL.
    /// </summary>
    static string TrimTrailingPunctuation(string url)
    {
        int length = url.Length;
        while (length > 0)
        {
            var rest = url.AsSpan(0, length);
            var trim = rest[^1] switch
            {
                '.' or ',' or ';' or ':' or '!' or '?' or '\'' => true,
                ')' => rest.Count('(') < rest.Count(')'),
                ']' => rest.Count('[') < rest.Count(']'),
                '}' => rest.Count('{') < rest.Count('}'),
                _ => false,
            };
            if (!trim) break;
            length--;
        }
        return url[..length];
    }
}
