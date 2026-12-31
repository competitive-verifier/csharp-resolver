using CompetitiveVerifierCsResolver.Resolve;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace CompetitiveVerifierCsResolver;

public class ImplicitDependencyTest
{
    private const string Extensions = """
        public static class E
        {
            public static System.Collections.Generic.IEnumerator<int> GetEnumerator(this A a) => null;
            public static void Deconstruct(this A a, out int x, out int y) => x = y = 0;
            public static void Add(this B b, int x) { }
            public static System.Runtime.CompilerServices.TaskAwaiter GetAwaiter(this A a) => default;
        }
        """;

    [Test]
    [Arguments("class C { void M(A a) { foreach (var x in a) { } } }")]
    [Arguments("class C { void M(A a) { var (x, y) = a; } }")]
    [Arguments("class C { void M(A a) { int x, y; (x, y) = a; } }")]
    [Arguments("class C { void M(A[] a) { foreach (var (x, y) in a) { } } }")]
    [Arguments("class C { void M(A a) { var (x, (y, z)) = (1, a); } }")]
    [Arguments("class C { object M() => new B { 1 }; }")]
    [Arguments("class C { async void M(A a) => await a; }")]
    public async Task ImplicitlyCalledExtension(string main, CancellationToken cancellationToken)
    {
        SyntaxTree Parse(string code, string path)
            => CSharpSyntaxTree.ParseText(code, path: path, cancellationToken: cancellationToken);

        var tree = Parse(main, "Main.cs");
        var compilation = CSharpCompilation.Create("a",
            [
                tree,
                Parse(Extensions, "Extensions.cs"),
                Parse("""
                    public class A { }
                    public class B : System.Collections.IEnumerable { public System.Collections.IEnumerator GetEnumerator() => null; }
                    """, "Types.cs"),
            ],
            [MetadataReference.CreateFromFile(typeof(object).Assembly.Location)],
            new(OutputKind.DynamicallyLinkedLibrary));
        var finder = new TypeFinder(compilation.GetSemanticModel(tree), cancellationToken);
        finder.Visit(await tree.GetRootAsync(cancellationToken));

        await Assert.That(finder.UsedFiles).Contains("Extensions.cs");
    }
}
