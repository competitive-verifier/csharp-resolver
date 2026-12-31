using CompetitiveVerifierProblem.Diagnostics;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace CompetitiveVerifierProblem;


[Generator]
public partial class ProblemGenerator : IIncrementalGenerator
{
    static readonly SymbolDisplayFormat NameAndContainingTypesAndNamespacesFormat = new(
                globalNamespaceStyle: SymbolDisplayGlobalNamespaceStyle.Omitted,
                typeQualificationStyle: SymbolDisplayTypeQualificationStyle.NameAndContainingTypesAndNamespaces);
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        context.RegisterPostInitializationOutput(PostInitialization);
        context.RegisterSourceOutput(context.CompilationProvider, (ctx, compilation) =>
        {
            if (compilation.Options.OutputKind != OutputKind.ConsoleApplication)
            {
                ctx.ReportDiagnostic(DiagnosticDescriptors.VERIFY0001_ShouldBeConsoleApp());
            }
        });

        var baseSolver = context.CompilationProvider
            .Select(static (compilation, token) =>
            {
                token.ThrowIfCancellationRequested();
                return compilation.GetTypeByMetadataName("CompetitiveVerifier.ProblemSolver");
            })
            .WithComparer(SymbolEqualityComparer.Default);

        var classessAndDiagnostics = context.SyntaxProvider
            .CreateSyntaxProvider(
                static (node, token) => node is ClassDeclarationSyntax classDec && classDec.BaseList is not null,
                static (context, token) =>
                {
                    token.ThrowIfCancellationRequested();
                    var syntax = (ClassDeclarationSyntax)context.Node;
                    return context.SemanticModel.GetDeclaredSymbol(syntax, token);
                }
            )
            .Combine(baseSolver)
            .SelectMany(static (tup, token) => SelectSolver(tup.Left, tup.Right, token))
            .Collect()
            .Select(static (arr, token) => new GenerateParameters(arr));

        context.RegisterImplementationSourceOutput(classessAndDiagnostics, ImplementationSource);

        static ImmutableArray<INamedTypeSymbol> SelectSolver(INamedTypeSymbol? typeDec, INamedTypeSymbol? baseSolver, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (typeDec?.IsAbstract == false && GetBaseTypes(typeDec).Contains(baseSolver, SymbolEqualityComparer.Default))
                return ImmutableArray.Create(typeDec);

            return ImmutableArray<INamedTypeSymbol>.Empty;
        }

        static IEnumerable<ITypeSymbol> GetBaseTypes(ITypeSymbol type)
        {
            for (var current = type?.BaseType; current is not null; current = current.BaseType)
            {
                yield return current;
            }
        }
    }
    record GenerateParameters(ImmutableArray<INamedTypeSymbol> Classes);
    private void ImplementationSource(SourceProductionContext context, GenerateParameters parameters)
    {
        ((string FullName, IEnumerable<string> Names)? Names, IEnumerable<Diagnostic> Diagnostics) GetNames(INamedTypeSymbol s)
        {
            if (s.IsAbstract) return (null, []);

            var fullName = s.ToDisplayString(NameAndContainingTypesAndNamespacesFormat);

            if (!s.Constructors.Select(c => c.Parameters.Length).Contains(0))
            {
                return (
                            null,
                            s.Locations.Select(loc => DiagnosticDescriptors.VERIFY0002_WithoutDefaultConstructor(fullName, loc))
                       );
            }

            if (s.IsGenericType)
            {
                return (
                            null,
                            s.Locations.Select(DiagnosticDescriptors.VERIFY0003_GenericTypeArguments)
                       );
            }

            // Type.FullName, which Enumerate() writes into the command, joins nested types with '+'.
            var reflectionName = s.Name;
            var outermost = s;
            while (outermost.ContainingType is { } containing)
            {
                reflectionName = containing.Name + "+" + reflectionName;
                outermost = containing;
            }
            if (outermost.ContainingNamespace is { IsGlobalNamespace: false } ns)
                reflectionName = ns.ToDisplayString() + "." + reflectionName;

            return ((fullName, new HashSet<string> { fullName, reflectionName, s.Name }), Array.Empty<Diagnostic>());
        }

        var fullNames = new HashSet<string>();
        var namesDic = new Dictionary<string, List<string>>(); // Key: name, Value: FullName

        var classesCallToJson = new StringBuilder();
        var solverSelector = new StringBuilder();
        foreach (var (namesTup, diags) in parameters.Classes.Select(GetNames).OrderBy(t => t.Names?.FullName, StringComparer.Ordinal))
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            foreach (var diag in diags)
                context.ReportDiagnostic(diag);
            if (namesTup is (string fullName, IEnumerable<string> names))
            {
                foreach (var name in names)
                {
                    if (!namesDic.TryGetValue(name, out var lst))
                        namesDic[name] = lst = [];
                    lst.Add(fullName);
                }

                Debug.Assert(!fullNames.Contains(fullName));
                fullNames.Add(fullName);
            }
        }

        foreach (var fullName in fullNames)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            namesDic.Remove(fullName);
            classesCallToJson.AppendLine($"new {fullName}(),");
            solverSelector.Append("case ").Append(Literal(fullName)).Append(":return new ").Append(fullName).AppendLine("();");
        }

        foreach (var (name, full) in namesDic)
        {
            context.CancellationToken.ThrowIfCancellationRequested();
            Debug.Assert(full.Count > 0);
            if (fullNames.Contains(name))
            {
                Debug.Assert(fullNames.IsSupersetOf(full));
            }
            else if (full.Count == 1)
            {
                var fullName = full[0];
                solverSelector.Append("case ").Append(Literal(name)).Append(":return new ").Append(fullName).AppendLine("();");
            }
            else
            {
                solverSelector
                    .Append("case ").Append(Literal(name)).Append($":throw new global::System.ArgumentException(\"")
                    .Append(name).Append(" is ambiguous");

                full.Sort(StringComparer.Ordinal);
                foreach (var fullName in full)
                {
                    solverSelector.Append(", ").Append(fullName);
                }
                solverSelector.AppendLine(".\", nameof(className));");
            }
        }

        context.AddSource("Main.impl.cs", $$$"""
            #pragma warning disable IDE0161,CS8602
            internal partial class Program
            {
                static partial void Enumerate()
                {
                    var classes = new global::CompetitiveVerifier.ProblemSolver[]
                    {
            {{{classesCallToJson}}}
                    };

                    bool isFirst = true;
                    global::System.Console.Write('{');
                    foreach(var c in classes)
                    {
                        if (isFirst)
                            isFirst = false;
                        else
                            global::System.Console.Write(',');
                        global::System.Console.Write('"');
                        global::System.Console.Write(c.GetType().FullName);
                        global::System.Console.Write('"');
                        global::System.Console.Write(':');
                        global::System.Console.Write('[');
                        global::System.Console.Write(c.ToJson());
                        global::System.Console.Write(']');
                    }
                    global::System.Console.WriteLine('}');
                }

                static partial void Run(string className)
                {
                    GetSolver(className).Solve();
                }
            
                static global::CompetitiveVerifier.ProblemSolver GetSolver(string className)
                {
                    switch(className)
                    {
            {{{solverSelector}}}
                        default: throw new global::System.ArgumentException($"{className} is not found.", nameof(className));
                    }
                }
            }
            """);
    }
}