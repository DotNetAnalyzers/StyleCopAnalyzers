// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.LayoutRules;

using System.Collections.Immutable;
using System.Composition;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using StyleCop.Analyzers.Helpers;

/// <summary>
/// Implements a code fix for <see cref="SA1522ArrowMustNotBeTheLastTokenOnALine"/>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SA1522CodeFixProvider))]
[Shared]
internal sealed class SA1522CodeFixProvider : CodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(SA1522ArrowMustNotBeTheLastTokenOnALine.DiagnosticId);

    /// <inheritdoc/>
    public override FixAllProvider GetFixAllProvider()
    {
        return WellKnownFixAllProviders.BatchFixer;
    }

    /// <inheritdoc/>
    public override async Task RegisterCodeFixesAsync(CodeFixContext context)
    {
        var root = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
        if (root is null)
        {
            return;
        }

        foreach (var diagnostic in context.Diagnostics)
        {
            if (!TryGetReplacement(root, diagnostic.Location.SourceSpan, out _))
            {
                continue;
            }

            context.RegisterCodeFix(
                CodeAction.Create(
                    LayoutResources.SA1522CodeFix,
                    cancellationToken => JoinExpressionAsync(context.Document, diagnostic.Location.SourceSpan, cancellationToken),
                    nameof(SA1522CodeFixProvider)),
                diagnostic);
        }
    }

    private static async Task<Document> JoinExpressionAsync(Document document, TextSpan diagnosticSpan, CancellationToken cancellationToken)
    {
        var root = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
        if (root is null || !TryGetReplacement(root, diagnosticSpan, out var replacement))
        {
            return document;
        }

        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        var arrowToken = root.FindToken(diagnosticSpan.Start);
        var nextToken = arrowToken.GetNextToken();
        var span = TextSpan.FromBounds(arrowToken.Span.End, nextToken.Span.Start);
        return document.WithText(text.WithChanges(new TextChange(span, replacement)));
    }

    /// <summary>
    /// Builds a replacement that puts the next token on the arrow's line.
    /// End-of-line comments, multi-line comments, and preprocessor directives are left alone: moving them would
    /// change what they comment or which branch is compiled.
    /// </summary>
    private static bool TryGetReplacement(SyntaxNode root, TextSpan diagnosticSpan, out string replacement)
    {
        replacement = string.Empty;
        var arrowToken = root.FindToken(diagnosticSpan.Start);
        if (!arrowToken.IsKind(SyntaxKind.EqualsGreaterThanToken) || arrowToken.SpanStart != diagnosticSpan.Start)
        {
            return false;
        }

        var nextToken = arrowToken.GetNextToken();
        if (nextToken.IsKind(SyntaxKind.None) || nextToken.SpanStart <= arrowToken.Span.End)
        {
            return false;
        }

        var builder = new StringBuilder(" ");
        var trivia = TriviaHelper.MergeTriviaLists(arrowToken.TrailingTrivia, nextToken.LeadingTrivia);
        for (var i = 0; i < trivia.Count; i++)
        {
            var item = trivia[i];
            switch (item.Kind())
            {
                case SyntaxKind.WhitespaceTrivia:
                case SyntaxKind.EndOfLineTrivia:
                    break;

                case SyntaxKind.MultiLineCommentTrivia:
                    var lineSpan = item.GetLocation().GetLineSpan();
                    if (lineSpan.StartLinePosition.Line != lineSpan.EndLinePosition.Line)
                    {
                        return false;
                    }

                    builder.Append(item.ToString());
                    builder.Append(' ');
                    break;

                default:
                    return false;
            }
        }

        replacement = builder.ToString();
        return true;
    }
}
