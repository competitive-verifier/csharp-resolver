using CompetitiveVerifierCsResolver.Resolve;
using Microsoft.CodeAnalysis.CSharp;

namespace CompetitiveVerifierCsResolver;

public class NestedTypeTest
{
    [Test]
    public async Task DefinesBothReflectionAndSourceNames(CancellationToken cancellationToken)
    {
        var tree = CSharpSyntaxTree.ParseText("""
            namespace Ns;
            public class Outer { public class Inner { public class Deep<T> { } } }
            """, cancellationToken: cancellationToken);
        var compilation = CSharpCompilation.Create("a", [tree]);
        var finder = new TypeFinder(compilation.GetSemanticModel(tree), cancellationToken);
        finder.Visit(await tree.GetRootAsync(cancellationToken));

        await Assert.That(finder.DefinedTypeNames).IsEquivalentTo(new[]
        {
            "Ns.Outer",
            "Ns.Outer.Inner",
            "Ns.Outer+Inner",
            "Ns.Outer.Inner.Deep<T>",
            "Ns.Outer+Inner+Deep<T>",
        });
    }
}
