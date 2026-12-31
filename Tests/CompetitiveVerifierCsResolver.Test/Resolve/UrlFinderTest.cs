using CompetitiveVerifierCsResolver.Resolve;
using Microsoft.CodeAnalysis.CSharp;

namespace CompetitiveVerifierCsResolver;

public class UrlFinderTest
{
    [Test]
    [Arguments("// http://example.com/a", "http://example.com/a")]
    [Arguments("// see http://example.com/a.", "http://example.com/a")]
    [Arguments("// http://example.com/a, and", "http://example.com/a")]
    [Arguments("// (http://example.com/a)", "http://example.com/a")]
    [Arguments("// [a](http://example.com/a).", "http://example.com/a")]
    [Arguments("// http://example.com/a_(b)", "http://example.com/a_(b)")]
    [Arguments("// 'http://example.com/a'", "http://example.com/a")]
    [Arguments("// `http://example.com/a`", "http://example.com/a")]
    [Arguments("// http://example.com/it's", "http://example.com/it's")]
    [Arguments("// http://example.com/a?b=1&c=2#d", "http://example.com/a?b=1&c=2#d")]
    [Arguments("/// <see href=\"http://example.com/a\"/>", "http://example.com/a")]
    [Arguments("/// <summary>http://example.com/a</summary>", "http://example.com/a")]
    public async Task Extract(string comment, string expected, CancellationToken cancellationToken)
    {
        var tree = CSharpSyntaxTree.ParseText(comment + "\nclass C { }", cancellationToken: cancellationToken);
        var finder = new UrlFinder(cancellationToken);
        finder.Visit(await tree.GetRootAsync(cancellationToken));

        await Assert.That(finder.Urls).IsEquivalentTo(new[] { expected });
    }
}
