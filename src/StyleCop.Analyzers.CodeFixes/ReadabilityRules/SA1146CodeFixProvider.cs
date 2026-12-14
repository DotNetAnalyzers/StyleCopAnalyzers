// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.ReadabilityRules;

using System.Collections.Generic;
using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Simplification;
using StyleCop.Analyzers.Helpers;
using StyleCop.Analyzers.Lightup;

/// <summary>
/// Implements the code fix for <see cref="SA1146DoNotCompareBooleanExpressionsWithTrue"/>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SA1146CodeFixProvider))]
[Shared]
internal class SA1146CodeFixProvider : CodeFixProvider
{
    public override ImmutableArray<string> FixableDiagnosticIds { get; } = ImmutableArray.Create(SA1146DoNotCompareBooleanExpressionsWithTrue.DiagnosticId);

    public override FixAllProvider GetFixAllProvider() => new FixAll();

    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        foreach (var diagnostic in context.Diagnostics)
        {
            var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
            if (!SA1146DoNotCompareBooleanExpressionsWithTrue.TryGetOperand(node, out var operand, out var negate)
                || HasUnsafeTrivia(node, operand!))
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    ReadabilityResources.SA1146CodeFix,
                    cancellationToken => FixAsync(context.Document, node, operand!, negate, cancellationToken),
                    nameof(SA1146CodeFixProvider)),
                diagnostic);
        }
    }

    private static bool HasUnsafeTrivia(SyntaxNode node, ExpressionSyntax operand)
    {
        foreach (var trivia in node.DescendantTrivia())
        {
            if (node.Span.Contains(trivia.Span)
                && !operand.Span.Contains(trivia.Span)
                && !trivia.IsKind(SyntaxKind.WhitespaceTrivia)
                && !trivia.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return true;
            }
        }

        return false;
    }

    private static async Task<Document> FixAsync(Document document, SyntaxNode node, ExpressionSyntax operand, bool negate, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
        return document.WithSyntaxRoot(root.ReplaceNode(node, CreateReplacement(node, operand, negate, semanticModel!, cancellationToken)));
    }

    private static ExpressionSyntax CreateReplacement(SyntaxNode node, ExpressionSyntax operand, bool negate, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        var unwrapped = operand;
        while (unwrapped is ParenthesizedExpressionSyntax parenthesizedOperand)
        {
            unwrapped = parenthesizedOperand.Expression;
        }

        if (unwrapped.IsKind(SyntaxKindEx.DefaultLiteralExpression))
        {
            var typedDefault = SyntaxFactory.DefaultExpression(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.BoolKeyword)))
                .WithTriviaFrom(unwrapped);
            operand = operand == unwrapped ? typedDefault : operand.ReplaceNode(unwrapped, typedDefault);
        }

        var parenthesized = SyntaxFactory.ParenthesizedExpression(operand.WithoutLeadingTrivia().WithoutTrailingTrivia())
            .WithAdditionalAnnotations(Simplifier.Annotation);
        ExpressionSyntax replacement = negate
            ? SyntaxFactory.PrefixUnaryExpression(SyntaxKind.LogicalNotExpression, parenthesized)
            : parenthesized;
        if (!negate && NeedsValueCopy(node, semanticModel, cancellationToken))
        {
            replacement = SyntaxFactory.CastExpression(SyntaxFactory.PredefinedType(SyntaxFactory.Token(SyntaxKind.BoolKeyword)), parenthesized);
        }

        return replacement.WithTriviaFrom(node);
    }

    private static bool NeedsValueCopy(SyntaxNode node, SemanticModel semanticModel, CancellationToken cancellationToken)
    {
        while (node.Parent is ParenthesizedExpressionSyntax
            || node.Parent?.IsKind(SyntaxKindEx.SuppressNullableWarningExpression) == true)
        {
            node = node.Parent;
        }

        if (node.Parent is MemberAccessExpressionSyntax memberAccess && memberAccess.Expression == node)
        {
            return true;
        }

        ISymbol? symbol;
        if (node.Parent is ArgumentSyntax argument && argument.Parent?.Parent is SyntaxNode invocation)
        {
            symbol = semanticModel.GetSymbolInfo(invocation, cancellationToken).Symbol;
        }
        else if (node.Parent is InitializerExpressionSyntax initializer
            && (initializer.IsKind(SyntaxKind.CollectionInitializerExpression) || initializer.IsKind(SyntaxKind.ComplexElementInitializerExpression)))
        {
            var element = initializer.IsKind(SyntaxKind.ComplexElementInitializerExpression) ? initializer : (ExpressionSyntax)node;
            symbol = semanticModel.GetCollectionInitializerSymbolInfo(element, cancellationToken).Symbol;
        }
        else
        {
            return false;
        }

        var parameters = symbol is IMethodSymbol method ? method.Parameters : (symbol as IPropertySymbol)?.Parameters;
        if (!parameters.HasValue)
        {
            return true;
        }

        foreach (var parameter in parameters.Value)
        {
            if (parameter.RefKind != RefKind.None)
            {
                return true;
            }
        }

        return false;
    }

    private class FixAll : DocumentBasedFixAllProvider
    {
        protected override string CodeActionTitle => ReadabilityResources.SA1146CodeFix;

        protected override async Task<SyntaxNode?> FixAllInDocumentAsync(FixAllContext fixAllContext, Document document, ImmutableArray<Diagnostic> diagnostics)
        {
            var root = await document.GetSyntaxRootAsync(fixAllContext.CancellationToken).ConfigureAwait(false);
            var semanticModel = await document.GetSemanticModelAsync(fixAllContext.CancellationToken).ConfigureAwait(false);
            var nodes = new List<SyntaxNode>();
            foreach (var diagnostic in diagnostics)
            {
                var node = root.FindNode(diagnostic.Location.SourceSpan, getInnermostNodeForTie: true);
                if (SA1146DoNotCompareBooleanExpressionsWithTrue.TryGetOperand(node, out var operand, out _)
                    && !HasUnsafeTrivia(node, operand!))
                {
                    nodes.Add(node);
                }
            }

            return root.ReplaceNodes(nodes, (original, rewritten) =>
            {
                if (SA1146DoNotCompareBooleanExpressionsWithTrue.TryGetOperand(rewritten, out var operand, out var negate))
                {
                    return CreateReplacement(original, operand!, negate, semanticModel!, fixAllContext.CancellationToken);
                }

                return rewritten;
            });
        }
    }
}
