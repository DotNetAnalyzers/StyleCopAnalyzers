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
        return document.WithSyntaxRoot(root.ReplaceNode(node, CreateReplacement(node, operand, negate)));
    }

    private static ExpressionSyntax CreateReplacement(SyntaxNode node, ExpressionSyntax operand, bool negate)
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
        return replacement.WithTriviaFrom(node);
    }

    private class FixAll : DocumentBasedFixAllProvider
    {
        protected override string CodeActionTitle => ReadabilityResources.SA1146CodeFix;

        protected override async Task<SyntaxNode?> FixAllInDocumentAsync(FixAllContext fixAllContext, Document document, ImmutableArray<Diagnostic> diagnostics)
        {
            var root = await document.GetSyntaxRootAsync(fixAllContext.CancellationToken).ConfigureAwait(false);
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
                    return CreateReplacement(rewritten, operand!, negate);
                }

                return rewritten;
            });
        }
    }
}
