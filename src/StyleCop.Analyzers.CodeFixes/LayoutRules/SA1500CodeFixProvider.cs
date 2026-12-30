// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.LayoutRules
{
    using System;
    using System.Collections.Generic;
    using System.Collections.Immutable;
    using System.Composition;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CodeActions;
    using Microsoft.CodeAnalysis.CodeFixes;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.Options;
    using Microsoft.CodeAnalysis.Text;
    using StyleCop.Analyzers.Helpers;
    using StyleCop.Analyzers.Lightup;
    using StyleCop.Analyzers.ReadabilityRules;
    using StyleCop.Analyzers.Settings.ObjectModel;

    /// <summary>
    /// Implements a code fix for <see cref="SA1500BracesForMultiLineStatementsMustNotShareLine"/>.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(SA1500CodeFixProvider))]
    [Shared]
    internal class SA1500CodeFixProvider : CodeFixProvider
    {
        /// <inheritdoc/>
        public override ImmutableArray<string> FixableDiagnosticIds { get; } =
            ImmutableArray.Create(SA1500BracesForMultiLineStatementsMustNotShareLine.DiagnosticId);

        /// <inheritdoc/>
        public override FixAllProvider GetFixAllProvider()
        {
            return FixAll.Instance;
        }

        /// <inheritdoc/>
        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var syntaxRoot = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            foreach (Diagnostic diagnostic in context.Diagnostics)
            {
                context.RegisterCodeFix(
                    CodeAction.Create(
                        LayoutResources.SA1500CodeFix,
                        cancellationToken => GetTransformedDocumentAsync(context.Document, diagnostic, false, cancellationToken),
                        nameof(SA1500CodeFixProvider)),
                    diagnostic);

                var token = syntaxRoot.FindToken(diagnostic.Location.SourceSpan.Start);
                if (token.IsKind(SyntaxKind.CloseBracketToken)
                    && token.Parent.IsKind(SyntaxKindEx.CollectionExpression)
                    && !((CollectionExpressionSyntaxWrapper)token.Parent).OpenBracketToken.IsFirstInLine())
                {
                    context.RegisterCodeFix(
                        CodeAction.Create(
                            ReadabilityResources.AlignClosingBracketWithOpeningBracketCodeFix,
                            cancellationToken => GetTransformedDocumentAsync(context.Document, diagnostic, true, cancellationToken),
                            "AlignClosingBracketWithOpeningBracket"),
                        diagnostic);
                }
            }
        }

        private static async Task<Document> GetTransformedDocumentAsync(Document document, Diagnostic diagnostic, bool alignWithOpeningBracket, CancellationToken cancellationToken)
        {
            var syntaxRoot = await document.GetSyntaxRootAsync(cancellationToken).ConfigureAwait(false);
            var sourceText = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
            var options = document.Project.Solution.Workspace.Options;

            var settings = SettingsHelper.GetStyleCopSettingsInCodeFix(document.Project.AnalyzerOptions, syntaxRoot.SyntaxTree, cancellationToken);
            var braceToken = syntaxRoot.FindToken(diagnostic.Location.SourceSpan.Start);
            var tokenReplacements = GenerateBraceFixes(settings, ImmutableArray.Create(braceToken), sourceText, options, alignWithOpeningBracket);

            var newSyntaxRoot = syntaxRoot.ReplaceTokens(tokenReplacements.Keys, (originalToken, rewrittenToken) => tokenReplacements[originalToken]);
            return document.WithSyntaxRoot(newSyntaxRoot);
        }

        private static Dictionary<SyntaxToken, SyntaxToken> GenerateBraceFixes(StyleCopSettings settings, ImmutableArray<SyntaxToken> braceTokens, SourceText sourceText, OptionSet options, bool alignWithOpeningBracket = false)
        {
            var tokenReplacements = new Dictionary<SyntaxToken, SyntaxToken>();

            foreach (var braceToken in braceTokens)
            {
                var endOfLineTrivia = FormattingHelper.GetEndOfLineForCodeFix(braceToken, sourceText, options);
                var braceLine = LocationHelpers.GetLineSpan(braceToken).StartLinePosition.Line;
                var braceReplacementToken = braceToken;
                if (alignWithOpeningBracket
                    && braceToken.IsKind(SyntaxKind.CloseBracketToken)
                    && tokenReplacements.TryGetValue(braceToken, out var previousBraceReplacement))
                {
                    braceReplacementToken = previousBraceReplacement;
                }

                var indentationSteps = DetermineIndentationSteps(settings.Indentation, braceToken);

                var previousToken = braceToken.GetPreviousToken();

                if (IsAccessorWithSingleLineBlock(previousToken, braceToken))
                {
                    var newTrailingTrivia = previousToken.TrailingTrivia
                        .WithoutTrailingWhitespace()
                        .Add(SyntaxFactory.Space);

                    AddReplacement(tokenReplacements, previousToken, previousToken.WithTrailingTrivia(newTrailingTrivia));

                    braceReplacementToken = braceReplacementToken.WithLeadingTrivia(braceToken.LeadingTrivia.WithoutLeadingWhitespace());
                }
                else
                {
                    // Opening collection brackets may follow code, unless the preceding token is itself being moved.
                    if ((!braceToken.IsKind(SyntaxKind.OpenBracketToken) || braceTokens.Contains(previousToken))
                        && !previousToken.IsKind(SyntaxKind.None) && LocationHelpers.GetLineSpan(previousToken).EndLinePosition.Line == braceLine)
                    {
                        if (!braceTokens.Contains(previousToken))
                        {
                            var sharedTrivia = braceReplacementToken.LeadingTrivia.WithoutTrailingWhitespace();
                            var previousTokenNewTrailingTrivia = previousToken.TrailingTrivia
                            .WithoutTrailingWhitespace()
                            .AddRange(sharedTrivia)
                            .Add(endOfLineTrivia);

                            AddReplacement(tokenReplacements, previousToken, previousToken.WithTrailingTrivia(previousTokenNewTrailingTrivia));
                        }

                        SyntaxTrivia indentation;
                        if (alignWithOpeningBracket
                            && braceToken.IsKind(SyntaxKind.CloseBracketToken)
                            && braceToken.Parent.IsKind(SyntaxKindEx.CollectionExpression))
                        {
                            var openBracket = ((CollectionExpressionSyntaxWrapper)braceToken.Parent).OpenBracketToken;
                            int openBracketColumn;
                            if (tokenReplacements.TryGetValue(openBracket, out var replacementOpenBracket)
                                && !string.Equals(replacementOpenBracket.LeadingTrivia.ToFullString(), openBracket.LeadingTrivia.ToFullString(), StringComparison.Ordinal))
                            {
                                openBracketColumn = IndentationHelper.GetColumn(replacementOpenBracket.LeadingTrivia.LastOrDefault().ToString(), settings.Indentation.TabSize);
                            }
                            else
                            {
                                openBracketColumn = SA1143ConditionalExpressionsMustBeFormattedConsistently.GetColumn(sourceText, openBracket.SpanStart, settings.Indentation.TabSize);
                            }

                            indentation = SyntaxFactory.Whitespace(IndentationHelper.GenerateIndentationStringForColumn(openBracketColumn, settings.Indentation));
                        }
                        else
                        {
                            indentation = IndentationHelper.GenerateWhitespaceTrivia(settings.Indentation, indentationSteps);
                        }

                        braceReplacementToken = braceReplacementToken.WithLeadingTrivia(indentation);
                    }

                    // Check if we need to apply a fix after the brace. No fix is needed when:
                    // - The closing brace belongs to a switch expression or property pattern and the next token is not
                    //   another brace being fixed
                    // - The closing bracket belongs to a collection expression and the next token is not being fixed
                    // - The closing brace is followed by a semi-colon or closing paren
                    // - The closing brace is the last token in the file
                    // - The closing brace is followed by the while expression of a do/while loop and the
                    //   allowDoWhileOnClosingBrace setting is enabled.
                    var nextToken = braceToken.GetNextToken();
                    var nextTokenLine = nextToken.IsKind(SyntaxKind.None) ? -1 : LocationHelpers.GetLineSpan(nextToken).StartLinePosition.Line;
                    var isMultiDimensionArrayInitializer = braceToken.IsKind(SyntaxKind.OpenBraceToken) && braceToken.Parent.IsKind(SyntaxKind.ArrayInitializerExpression) && braceToken.Parent!.Parent.IsKind(SyntaxKind.ArrayInitializerExpression);
                    var canContinueAfterClosingBrace = braceToken.Parent.IsKind(SyntaxKindEx.SwitchExpression) || braceToken.Parent.IsKind(SyntaxKindEx.PropertyPatternClause);
                    var allowDoWhileOnClosingBrace = settings.LayoutRules.AllowDoWhileOnClosingBrace && nextToken.IsKind(SyntaxKind.WhileKeyword) && (braceToken.Parent?.IsKind(SyntaxKind.Block) ?? false) && (braceToken.Parent!.Parent?.IsKind(SyntaxKind.DoStatement) ?? false);

                    if ((nextTokenLine == braceLine) &&
                        (!braceToken.IsKind(SyntaxKind.CloseBracketToken) || braceTokens.Contains(nextToken)) &&
                        (!braceToken.IsKind(SyntaxKind.CloseBraceToken)
                            || ((!canContinueAfterClosingBrace || braceTokens.Contains(nextToken))
                                && !IsValidFollowingToken(nextToken))) &&
                        !isMultiDimensionArrayInitializer &&
                        !allowDoWhileOnClosingBrace)
                    {
                        var sharedTrivia = nextToken.LeadingTrivia.WithoutTrailingWhitespace();
                        var newTrailingTrivia = braceReplacementToken.TrailingTrivia
                            .WithoutTrailingWhitespace()
                            .AddRange(sharedTrivia)
                            .Add(endOfLineTrivia);

                        if (!braceTokens.Contains(nextToken))
                        {
                            int newIndentationSteps = indentationSteps;
                            if (braceToken.IsKind(SyntaxKind.OpenBraceToken) || braceToken.IsKind(SyntaxKind.OpenBracketToken))
                            {
                                newIndentationSteps++;
                            }

                            if (nextToken.IsKind(SyntaxKind.CloseBraceToken))
                            {
                                newIndentationSteps = Math.Max(0, newIndentationSteps - 1);
                            }

                            AddReplacement(tokenReplacements, nextToken, nextToken.WithLeadingTrivia(IndentationHelper.GenerateWhitespaceTrivia(settings.Indentation, newIndentationSteps)));

                            if (nextToken.IsKind(SyntaxKind.OpenBracketToken)
                                && nextToken.Parent.IsKind(SyntaxKindEx.CollectionExpression))
                            {
                                var closeBracket = ((CollectionExpressionSyntaxWrapper)nextToken.Parent).CloseBracketToken;
                                if (!closeBracket.IsMissing
                                    && closeBracket.GetLine() != nextTokenLine
                                    && closeBracket.IsFirstInLine(allowNonWhitespaceTrivia: false)
                                    && !braceTokens.Contains(closeBracket))
                                {
                                    // Moving a nested opening bracket must not leave its matching bracket behind.
                                    var leadingTrivia = closeBracket.LeadingTrivia;
                                    var indentation = IndentationHelper.GenerateWhitespaceTrivia(settings.Indentation, newIndentationSteps);
                                    if (leadingTrivia.LastOrDefault().IsKind(SyntaxKind.WhitespaceTrivia))
                                    {
                                        leadingTrivia = leadingTrivia.Replace(leadingTrivia.Last(), indentation);
                                    }
                                    else
                                    {
                                        leadingTrivia = leadingTrivia.Add(indentation);
                                    }

                                    AddReplacement(tokenReplacements, closeBracket, closeBracket.WithLeadingTrivia(leadingTrivia));
                                }
                            }
                        }

                        braceReplacementToken = braceReplacementToken.WithTrailingTrivia(newTrailingTrivia);
                    }
                }

                AddReplacement(tokenReplacements, braceToken, braceReplacementToken);
            }

            return tokenReplacements;
        }

        private static bool IsAccessorWithSingleLineBlock(SyntaxToken previousToken, SyntaxToken braceToken)
        {
            if (!braceToken.IsKind(SyntaxKind.OpenBraceToken))
            {
                return false;
            }

            switch (previousToken.Kind())
            {
            case SyntaxKind.GetKeyword:
            case SyntaxKind.SetKeyword:
            case SyntaxKindEx.InitKeyword:
            case SyntaxKind.AddKeyword:
            case SyntaxKind.RemoveKeyword:
                break;

            default:
                return false;
            }

            var token = braceToken;
            var depth = 1;

            while (depth > 0)
            {
                token = token.GetNextToken();
                switch (token.Kind())
                {
                case SyntaxKind.None:
                    // The open brace has no matching close brace.
                    return false;

                case SyntaxKind.CloseBraceToken:
                    depth--;
                    break;

                case SyntaxKind.OpenBraceToken:
                    depth++;
                    break;
                }
            }

            return LocationHelpers.GetLineSpan(braceToken).StartLinePosition.Line == LocationHelpers.GetLineSpan(token).StartLinePosition.Line;
        }

        private static bool IsValidFollowingToken(SyntaxToken nextToken)
        {
            return nextToken.Kind() switch
            {
                SyntaxKind.SemicolonToken or SyntaxKind.CloseParenToken or SyntaxKind.CommaToken => true,
                _ => false,
            };
        }

        private static int DetermineIndentationSteps(IndentationSettings indentationSettings, SyntaxToken token)
        {
            if (token.IsKind(SyntaxKind.CloseBracketToken) && token.Parent.IsKind(SyntaxKindEx.CollectionExpression))
            {
                token = ((CollectionExpressionSyntaxWrapper)token.Parent).OpenBracketToken;
            }

            if (token.IsKind(SyntaxKind.OpenBracketToken) && token.Parent.IsKind(SyntaxKindEx.CollectionExpression))
            {
                var previousToken = token.GetPreviousToken();
                if (previousToken.IsKind(SyntaxKind.OpenBracketToken)
                    && previousToken.Parent.IsKind(SyntaxKindEx.CollectionExpression)
                    && previousToken.GetLine() == token.GetLine())
                {
                    return DetermineIndentationSteps(indentationSettings, previousToken) + 1;
                }
            }

            // For a closing brace use the indentation of the corresponding opening brace
            if (token.IsKind(SyntaxKind.CloseBraceToken))
            {
                var closeBraceToken = token;
                var depth = 1;

                while (depth > 0)
                {
                    token = token.GetPreviousToken();
                    switch (token.Kind())
                    {
                    case SyntaxKind.None:
                        // The close brace has no matching open brace, so use its own indentation.
                        token = closeBraceToken;
                        depth = 0;
                        break;

                    case SyntaxKind.CloseBraceToken:
                        depth++;
                        break;

                    case SyntaxKind.OpenBraceToken:
                        depth--;
                        break;
                    }
                }
            }

            var startLine = GetTokenStartLinePosition(token).Line;

            while (!ContainsStartOfLine(token, startLine))
            {
                token = token.GetPreviousToken();
            }

            return IndentationHelper.GetIndentationSteps(indentationSettings, token);
        }

        private static bool ContainsStartOfLine(SyntaxToken token, int startLine)
        {
            var startLinePosition = GetTokenStartLinePosition(token);

            return (startLinePosition.Line < startLine) || (startLinePosition.Character == 0);
        }

        private static LinePosition GetTokenStartLinePosition(SyntaxToken token)
        {
            return token.SyntaxTree.GetLineSpan(token.FullSpan).StartLinePosition;
        }

        private static void AddReplacement(Dictionary<SyntaxToken, SyntaxToken> tokenReplacements, SyntaxToken originalToken, SyntaxToken replacementToken)
        {
            if (tokenReplacements.TryGetValue(originalToken, out SyntaxToken value1))
            {
                // This will only happen when a single keyword (like else) has invalid brace tokens before and after it.
                tokenReplacements[originalToken] = value1.WithTrailingTrivia(replacementToken.TrailingTrivia);
            }
            else
            {
                tokenReplacements[originalToken] = replacementToken;
            }
        }

        private class FixAll : DocumentBasedFixAllProvider
        {
            public static FixAllProvider Instance { get; } =
                new FixAll();

            protected override string CodeActionTitle =>
                LayoutResources.SA1500CodeFix;

            protected override async Task<SyntaxNode?> FixAllInDocumentAsync(FixAllContext fixAllContext, Document document, ImmutableArray<Diagnostic> diagnostics)
            {
                if (diagnostics.IsEmpty)
                {
                    return null;
                }

                SyntaxNode syntaxRoot = await document.GetSyntaxRootAsync(fixAllContext.CancellationToken).ConfigureAwait(false);
                var sourceText = await document.GetTextAsync(fixAllContext.CancellationToken).ConfigureAwait(false);

                var tokens = diagnostics
                    .Select(diagnostic => syntaxRoot.FindToken(diagnostic.Location.SourceSpan.Start))
                    .OrderBy(token => token.SpanStart)
                    .ToImmutableArray();

                var settings = SettingsHelper.GetStyleCopSettingsInCodeFix(document.Project.AnalyzerOptions, syntaxRoot.SyntaxTree, fixAllContext.CancellationToken);

                bool alignWithOpeningBracket = fixAllContext.CodeActionEquivalenceKey == "AlignClosingBracketWithOpeningBracket";
                var tokenReplacements = GenerateBraceFixes(settings, tokens, sourceText, document.Project.Solution.Workspace.Options, alignWithOpeningBracket);

                return syntaxRoot.ReplaceTokens(tokenReplacements.Keys, (originalToken, rewrittenToken) => tokenReplacements[originalToken]);
            }
        }
    }
}
