using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Collections.Immutable;


namespace CompetitiveVerifierCsResolver.Resolve;

internal class TypeFinder : CSharpSyntaxWalker
{
    private readonly SemanticModel model;
    private readonly CancellationToken cancellationToken;

    private readonly ImmutableHashSet<string>.Builder definedTypesBuilder = ImmutableHashSet.CreateBuilder<string>();
    private readonly ImmutableHashSet<string>.Builder usedFilesBuilder = ImmutableHashSet.CreateBuilder<string>();
    public ImmutableHashSet<string> UsedFiles => usedFilesBuilder.ToImmutable();
    public ImmutableHashSet<string> DefinedTypeNames => definedTypesBuilder.ToImmutable();

    public TypeFinder(SemanticModel model, CancellationToken cancellationToken)
    {
        this.model = model;
        this.cancellationToken = cancellationToken;
    }

    /// <summary>
    /// Find Type or skip
    /// </summary>
    /// <returns>if <see langword="false"/>, ignore <paramref name="node"/></returns>
    private bool FindDeclaredType(MemberDeclarationSyntax node)
    {
        if (model.GetDeclaredSymbol(node, cancellationToken) is not ITypeSymbol symbol)
            return false;

        var typeName = symbol?.ToDisplayString();
        if (typeName is not null)
        {
            definedTypesBuilder.Add(typeName);
            return true;
        }
        return false;
    }

    public override void Visit(SyntaxNode? node)
    {
        if (node is null or UsingDirectiveSyntax)
            return;

        if (node is BaseTypeDeclarationSyntax typeDeclaration)
        {
            FindDeclaredType(typeDeclaration);
        }
        else
        {
            AddUsedFiles(model.GetSymbolInfo(node, cancellationToken).Symbol);
        }

        AddImplicitlyCalled(node);

        base.Visit(node);
    }

    private void AddUsedFiles(ISymbol? symbol)
    {
        if (symbol is null or INamespaceSymbol)
            return;

        usedFilesBuilder.UnionWith(symbol.Locations
                .Where(l => l.Kind == LocationKind.SourceFile)
                .Select(l => l.SourceTree?.FilePath)
                .OfType<string>());
    }

    /// <summary>
    /// Methods that are called without their names, such as extension GetEnumerator.
    /// </summary>
    private void AddImplicitlyCalled(SyntaxNode node)
    {
        switch (node)
        {
            case CommonForEachStatementSyntax forEach:
                AddUsedFiles(model.GetForEachStatementInfo(forEach).GetEnumeratorMethod);
                if (forEach is ForEachVariableStatementSyntax forEachVariable)
                    AddDeconstruction(model.GetDeconstructionInfo(forEachVariable));
                break;
            case AssignmentExpressionSyntax assignment:
                AddDeconstruction(model.GetDeconstructionInfo(assignment));
                break;
            case AwaitExpressionSyntax awaitExpression:
                AddUsedFiles(model.GetAwaitExpressionInfo(awaitExpression).GetAwaiterMethod);
                break;
            case InitializerExpressionSyntax initializer when initializer.IsKind(SyntaxKind.CollectionInitializerExpression):
                foreach (var element in initializer.Expressions)
                    AddUsedFiles(model.GetCollectionInitializerSymbolInfo(element, cancellationToken).Symbol);
                break;
        }
    }

    private void AddDeconstruction(DeconstructionInfo info)
    {
        AddUsedFiles(info.Method);
        foreach (var nested in info.Nested)
            AddDeconstruction(nested);
    }
}

