// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.LayoutRules;

using System.Collections.Immutable;
using System.Composition;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using StyleCop.Analyzers.Helpers;

/// <summary>
/// Implements a code fix for <see cref="SA1522ArrowTokenMustNotBeTheLastTokenOnTheLine"/>.
/// </summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SA1522CodeFixProvider))]
[Shared]
internal sealed class SA1522CodeFixProvider : CodeFixProvider
{
    /// <inheritdoc/>
    public override ImmutableArray<string> FixableDiagnosticIds { get; } =
        ImmutableArray.Create(SA1522ArrowTokenMustNotBeTheLastTokenOnTheLine.DiagnosticId);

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
            var arrowToken = root.FindToken(diagnostic.Location.SourceSpan.Start);
            if (arrowToken.Span != diagnostic.Location.SourceSpan || !CanJoin(arrowToken, out var nextToken))
            {
                continue;
            }

            var span = TextSpan.FromBounds(arrowToken.Span.End, nextToken.Span.Start);
            context.RegisterCodeFix(
                CodeAction.Create(
                    LayoutResources.SA1522CodeFix,
                    cancellationToken => JoinNextTokenAsync(context.Document, span, cancellationToken),
                    nameof(SA1522CodeFixProvider)),
                diagnostic);
        }
    }

    private static bool CanJoin(SyntaxToken arrowToken, out SyntaxToken nextToken)
    {
        nextToken = default;
        if (!arrowToken.IsKind(SyntaxKind.EqualsGreaterThanToken) || arrowToken.IsMissing)
        {
            return false;
        }

        nextToken = arrowToken.GetNextToken();
        if (nextToken.RawKind == 0 || nextToken.IsMissing || arrowToken.Span.End > nextToken.Span.Start)
        {
            return false;
        }

        return ContainsOnlyBlankTrivia(arrowToken.TrailingTrivia) && ContainsOnlyBlankTrivia(nextToken.LeadingTrivia);
    }

    private static bool ContainsOnlyBlankTrivia(SyntaxTriviaList trivia)
    {
        foreach (var item in trivia)
        {
            if (!item.IsKind(SyntaxKind.WhitespaceTrivia) && !item.IsKind(SyntaxKind.EndOfLineTrivia))
            {
                return false;
            }
        }

        return true;
    }

    private static async Task<Document> JoinNextTokenAsync(Document document, TextSpan span, CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        return document.WithText(text.WithChanges(new TextChange(span, " ")));
    }
}
