// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.OrderingRules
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
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using StyleCop.Analyzers.Helpers;
    using StyleCop.Analyzers.Lightup;
    using StyleCop.Analyzers.Settings.ObjectModel;

    /// <summary>
    /// Implements a code fix for all misaligned using statements.
    /// </summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(UsingCodeFixProvider))]
    [Shared]
    internal sealed partial class UsingCodeFixProvider : CodeFixProvider
    {
        private const string SystemUsingDirectiveIdentifier = nameof(System);

        private static readonly List<UsingDirectiveSyntax> EmptyUsingsList = new List<UsingDirectiveSyntax>();
        private static readonly SyntaxAnnotation UsingCodeFixAnnotation = new SyntaxAnnotation(nameof(UsingCodeFixAnnotation));
        private static readonly SymbolDisplayFormat FullNamespaceDisplayFormat = SymbolDisplayFormat.FullyQualifiedFormat
            .WithGlobalNamespaceStyle(SymbolDisplayGlobalNamespaceStyle.Omitted)
            .WithMiscellaneousOptions(SymbolDisplayMiscellaneousOptions.EscapeKeywordIdentifiers);

        /// <inheritdoc/>
        public override ImmutableArray<string> FixableDiagnosticIds { get; } =
            ImmutableArray.Create(
                SA1200UsingDirectivesMustBePlacedCorrectly.DiagnosticId,
                SA1208SystemUsingDirectivesMustBePlacedBeforeOtherUsingDirectives.DiagnosticId,
                SA1209UsingAliasDirectivesMustBePlacedAfterOtherUsingDirectives.DiagnosticId,
                SA1210UsingDirectivesMustBeOrderedAlphabeticallyByNamespace.DiagnosticId,
                SA1211UsingAliasDirectivesMustBeOrderedAlphabeticallyByAliasName.DiagnosticId,
                SA1216UsingStaticDirectivesMustBePlacedAtTheCorrectLocation.DiagnosticId,
                SA1217UsingStaticDirectivesMustBeOrderedAlphabetically.DiagnosticId);

        /// <inheritdoc/>
        public override FixAllProvider GetFixAllProvider()
        {
            return FixAll.Instance;
        }

        /// <inheritdoc/>
        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            var syntaxRoot = await context.Document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            var compilationUnit = (CompilationUnitSyntax)syntaxRoot;

            foreach (Diagnostic diagnostic in context.Diagnostics)
            {
                var isSA1200 = diagnostic.Id == SA1200UsingDirectivesMustBePlacedCorrectly.DiagnosticId;

                // do not offer a code fix for SA1200 when there are multiple namespaces in the source file
                if (isSA1200 && (CountNamespaces(compilationUnit.Members) > 1))
                {
                    continue;
                }

                if (isSA1200)
                {
                    var semanticModel = await context.Document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
                    if (semanticModel == null)
                    {
                        continue;
                    }

                    var settings = SettingsHelper.GetStyleCopSettingsInCodeFix(context.Document.Project.AnalyzerOptions, semanticModel.SyntaxTree, context.CancellationToken);
                    var placement = DeterminePlacement(compilationUnit, settings);
                    if (placement != UsingDirectivesPlacement.Preserve
                        && !CanRelocateExternAliases(compilationUnit, placement))
                    {
                        continue;
                    }
                }

                // Force preserving the placement of using directives when we are fixing a diagnostic not directly
                // related to placement of using directives inside/outside namespaces.
                bool forcePreservePlacement = !isSA1200;

                context.RegisterCodeFix(
                    CodeAction.Create(
                        OrderingResources.UsingCodeFix,
                        cancellationToken => GetTransformedDocumentAsync(context.Document, syntaxRoot, forcePreservePlacement, cancellationToken),
                        nameof(UsingCodeFixProvider)),
                    diagnostic);
            }
        }

        private static async Task<Document> GetTransformedDocumentAsync(Document document, SyntaxNode syntaxRoot, bool forcePreservePlacement, CancellationToken cancellationToken)
        {
            var fileHeader = GetFileHeader(syntaxRoot);
            var compilationUnit = (CompilationUnitSyntax)syntaxRoot;

            var semanticModel = await document.GetSemanticModelAsync(cancellationToken).ConfigureAwait(false);
            var sourceText = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
            var settings = SettingsHelper.GetStyleCopSettingsInCodeFix(document.Project.AnalyzerOptions, semanticModel.SyntaxTree, cancellationToken);
            var usingDirectivesPlacement = forcePreservePlacement ? UsingDirectivesPlacement.Preserve : DeterminePlacement(compilationUnit, settings);

            var usingsHelper = new UsingsSorter(settings, semanticModel, compilationUnit, fileHeader);
            var usingsIndentation = DetermineIndentation(compilationUnit, settings.Indentation, usingDirectivesPlacement);

            var options = document.Project.Solution.Workspace.Options;
            var endOfLine = FormattingHelper.GetEndOfLineForCodeFix(syntaxRoot.GetFirstToken(includeZeroWidth: true), sourceText, options);

            // - The strategy is to strip all using directive that are not inside a conditional directive and replace them later with a sorted list at the correct spot
            // - The using directives that are inside a conditional directive are replaced (in sorted order) on the spot.
            // - Conditional directives are not moved, as correctly parsing them is too tricky
            // - No using directives will be stripped when there are multiple namespaces. In that case everything is replaced on the spot.
            List<UsingDirectiveSyntax> stripList;
            var replaceMap = new Dictionary<UsingDirectiveSyntax, UsingDirectiveSyntax>();

            // When there are multiple namespaces, do not move using statements outside of them, only sort.
            if (usingDirectivesPlacement == UsingDirectivesPlacement.Preserve)
            {
                BuildReplaceMapForNamespaces(usingsHelper, replaceMap, settings.Indentation, endOfLine, false);
                stripList = new List<UsingDirectiveSyntax>();
            }
            else
            {
                stripList = BuildStripList(usingsHelper);
            }

            BuildReplaceMapForConditionalDirectives(usingsHelper, replaceMap, settings.Indentation, endOfLine, usingsHelper.ConditionalRoot);

            var usingSyntaxRewriter = new UsingSyntaxRewriter(stripList, replaceMap, fileHeader);
            var newSyntaxRoot = usingSyntaxRewriter.Visit(syntaxRoot);

            if (usingDirectivesPlacement == UsingDirectivesPlacement.InsideNamespace)
            {
                newSyntaxRoot = AddUsingsToNamespace(newSyntaxRoot, endOfLine, usingsHelper, usingsIndentation, replaceMap.Count != 0);
                newSyntaxRoot = MoveExternAliasesToNamespace(newSyntaxRoot, endOfLine, usingsIndentation, compilationUnit.Usings);
            }

            if (usingDirectivesPlacement != UsingDirectivesPlacement.Preserve)
            {
                bool onlyGlobal = usingDirectivesPlacement == UsingDirectivesPlacement.InsideNamespace;
                newSyntaxRoot = AddUsingsToCompilationRoot(newSyntaxRoot, endOfLine, usingsHelper, replaceMap.Count != 0, onlyGlobal);

                if (usingDirectivesPlacement == UsingDirectivesPlacement.OutsideNamespace)
                {
                    newSyntaxRoot = MoveExternAliasesToCompilationRoot(newSyntaxRoot, endOfLine);
                }
            }

            // Final cleanup
            newSyntaxRoot = StripMultipleBlankLines(newSyntaxRoot);
            newSyntaxRoot = ReAddFileHeader(newSyntaxRoot, fileHeader);

            var newDocument = document.WithSyntaxRoot(newSyntaxRoot.WithoutFormatting());

            return newDocument;
        }

        private static string DetermineIndentation(CompilationUnitSyntax compilationUnit, IndentationSettings indentationSettings, UsingDirectivesPlacement usingDirectivesPlacement)
        {
            string usingsIndentation;

            if (usingDirectivesPlacement == UsingDirectivesPlacement.InsideNamespace)
            {
                var rootNamespace = compilationUnit.Members.First(member => BaseNamespaceDeclarationSyntaxWrapper.IsInstance(member));
                var indentationLevel = IndentationHelper.GetIndentationSteps(indentationSettings, rootNamespace);
                if (!rootNamespace.IsKind(SyntaxKindEx.FileScopedNamespaceDeclaration))
                {
                    indentationLevel++;
                }

                usingsIndentation = IndentationHelper.GenerateIndentationString(indentationSettings, indentationLevel);
            }
            else
            {
                usingsIndentation = string.Empty;
            }

            return usingsIndentation;
        }

        private static UsingDirectivesPlacement DeterminePlacement(CompilationUnitSyntax compilationUnit, StyleCopSettings settings)
        {
            switch (settings.OrderingRules.UsingDirectivesPlacement)
            {
            case UsingDirectivesPlacement.InsideNamespace:
                var namespaceCount = CountNamespaces(compilationUnit.Members);

                // Only move using declarations inside the namespace when
                // - There are no global attributes
                // - There is only a single namespace declared at the top level
                // - OrderingSettings.UsingDirectivesPlacement is set to InsideNamespace
                if (compilationUnit.AttributeLists.Any()
                    || compilationUnit.Members.Count > 1
                    || namespaceCount > 1)
                {
                    // Override the user's setting with a more conservative one
                    return UsingDirectivesPlacement.Preserve;
                }

                if (namespaceCount == 0)
                {
                    return UsingDirectivesPlacement.OutsideNamespace;
                }

                return UsingDirectivesPlacement.InsideNamespace;

            case UsingDirectivesPlacement.OutsideNamespace:
                return UsingDirectivesPlacement.OutsideNamespace;

            case UsingDirectivesPlacement.Preserve:
            default:
                return UsingDirectivesPlacement.Preserve;
            }
        }

        private static int CountNamespaces(SyntaxList<MemberDeclarationSyntax> members)
        {
            var result = 0;

            foreach (var namespaceDeclaration in members.Where(member => BaseNamespaceDeclarationSyntaxWrapper.IsInstance(member)))
            {
                result += 1 + CountNamespaces(((BaseNamespaceDeclarationSyntaxWrapper)namespaceDeclaration).Members);
            }

            return result;
        }

        private static List<UsingDirectiveSyntax> BuildStripList(UsingsSorter usingsHelper)
        {
            return usingsHelper.GetContainedUsings(TreeTextSpan.Empty).ToList();
        }

        private static void BuildReplaceMapForNamespaces(UsingsSorter usingsHelper, Dictionary<UsingDirectiveSyntax, UsingDirectiveSyntax> replaceMap, IndentationSettings indentationSettings, SyntaxTrivia endOfLine, bool qualifyNames)
        {
            var usingsPerNamespace = usingsHelper
                .GetContainedUsings(TreeTextSpan.Empty)
                .GroupBy(ud => ud.Parent)
                .Select(gr => gr.ToList());

            foreach (var usingList in usingsPerNamespace)
            {
                if (usingList.Count > 0)
                {
                    // sort the original using declarations on Span.Start, in order to have the correct replace mapping.
                    usingList.Sort(CompareSpanStart);

                    var indentationSteps = IndentationHelper.GetIndentationSteps(indentationSettings, usingList[0].Parent);
                    if (usingList[0].Parent is NamespaceDeclarationSyntax)
                    {
                        indentationSteps++;
                    }

                    var indentation = IndentationHelper.GenerateIndentationString(indentationSettings, indentationSteps);
                    var withLeadingBlankLine = usingList[0].Parent.IsKind(SyntaxKindEx.FileScopedNamespaceDeclaration);

                    var modifiedUsings = usingsHelper.GenerateGroupedUsings(usingList, indentation, endOfLine, withLeadingBlankLine, withTrailingBlankLine: false, qualifyNames);

                    for (var i = 0; i < usingList.Count; i++)
                    {
                        replaceMap.Add(usingList[i], modifiedUsings[i]);
                    }
                }
            }
        }

        private static void BuildReplaceMapForConditionalDirectives(UsingsSorter usingsHelper, Dictionary<UsingDirectiveSyntax, UsingDirectiveSyntax> replaceMap, IndentationSettings indentationSettings, SyntaxTrivia endOfLine, TreeTextSpan rootSpan)
        {
            foreach (var childSpan in rootSpan.Children)
            {
                var originalUsings = usingsHelper.GetContainedUsings(childSpan);
                if (originalUsings.Count > 0)
                {
                    // sort the original using declarations on Span.Start, in order to have the correct replace mapping.
                    originalUsings.Sort(CompareSpanStart);

                    var indentationSteps = IndentationHelper.GetIndentationSteps(indentationSettings, originalUsings[0].Parent);
                    if (originalUsings[0].Parent is NamespaceDeclarationSyntax)
                    {
                        indentationSteps++;
                    }

                    var indentation = IndentationHelper.GenerateIndentationString(indentationSettings, indentationSteps);

                    var modifiedUsings = usingsHelper.GenerateGroupedUsings(childSpan, indentation, endOfLine, false, false, qualifyNames: false, includeGlobal: true, includeLocal: true);

                    for (var i = 0; i < originalUsings.Count; i++)
                    {
                        replaceMap.Add(originalUsings[i], modifiedUsings[i]);
                    }
                }

                BuildReplaceMapForConditionalDirectives(usingsHelper, replaceMap, indentationSettings, endOfLine, childSpan);
            }
        }

        private static int CompareSpanStart(UsingDirectiveSyntax left, UsingDirectiveSyntax right)
        {
            return left.SpanStart - right.SpanStart;
        }

        private static SyntaxNode AddUsingsToNamespace(SyntaxNode newSyntaxRoot, SyntaxTrivia endOfLine, UsingsSorter usingsHelper, string usingsIndentation, bool hasConditionalDirectives)
        {
            var rootNamespace = (BaseNamespaceDeclarationSyntaxWrapper)((CompilationUnitSyntax)newSyntaxRoot).Members.First(member => BaseNamespaceDeclarationSyntaxWrapper.IsInstance(member));
            var withLeadingBlankLine = rootNamespace.SyntaxNode.IsKind(SyntaxKindEx.FileScopedNamespaceDeclaration);
            var withTrailingBlankLine = hasConditionalDirectives || rootNamespace.Members.Any() || rootNamespace.Externs.Any();

            var groupedUsings = usingsHelper.GenerateGroupedUsings(TreeTextSpan.Empty, usingsIndentation, endOfLine, withLeadingBlankLine, withTrailingBlankLine, qualifyNames: false, includeGlobal: false, includeLocal: true, expandAliases: true);
            groupedUsings = groupedUsings.AddRange(rootNamespace.Usings);

            var newRootNamespace = rootNamespace.WithUsings(groupedUsings);
            newSyntaxRoot = newSyntaxRoot.ReplaceNode(rootNamespace, newRootNamespace);

            return newSyntaxRoot;
        }

        private static SyntaxNode AddUsingsToCompilationRoot(SyntaxNode newSyntaxRoot, SyntaxTrivia endOfLine, UsingsSorter usingsHelper, bool hasConditionalDirectives, bool onlyGlobal)
        {
            var newCompilationUnit = (CompilationUnitSyntax)newSyntaxRoot;
            var withTrailingBlankLine = hasConditionalDirectives || newCompilationUnit.AttributeLists.Any() || newCompilationUnit.Members.Any() || newCompilationUnit.Externs.Any();

            var groupedUsings = usingsHelper.GenerateGroupedUsings(TreeTextSpan.Empty, indentation: string.Empty, endOfLine, withLeadingBlankLine: false, withTrailingBlankLine, qualifyNames: true, includeGlobal: true, includeLocal: !onlyGlobal);
            groupedUsings = groupedUsings.AddRange(newCompilationUnit.Usings);
            newSyntaxRoot = newCompilationUnit.WithUsings(groupedUsings);

            return newSyntaxRoot;
        }

        private static SyntaxNode MoveExternAliasesToNamespace(SyntaxNode syntaxRoot, SyntaxTrivia endOfLine, string indentation, SyntaxList<UsingDirectiveSyntax> originalUsings)
        {
            var compilationUnit = (CompilationUnitSyntax)syntaxRoot;
            if (compilationUnit.Externs.Count == 0)
            {
                return syntaxRoot;
            }

            var rootNamespace = (BaseNamespaceDeclarationSyntaxWrapper)compilationUnit.Members.First(member => BaseNamespaceDeclarationSyntaxWrapper.IsInstance(member));
            var withLeadingBlankLine = rootNamespace.SyntaxNode.IsKind(SyntaxKindEx.FileScopedNamespaceDeclaration);
            var externsToMove = compilationUnit.Externs.Where(externAlias => !externAlias.IsUsedByGlobalUsing(originalUsings)).ToList();
            if (externsToMove.Count == 0)
            {
                return syntaxRoot;
            }

            var retainedExterns = compilationUnit.Externs.Where(externAlias => externAlias.IsUsedByGlobalUsing(originalUsings));
            var externs = NormalizeExternAliases(SyntaxFactory.List(externsToMove), indentation, endOfLine, withLeadingBlankLine, blankLineAfterLast: false);
            var newRootNamespace = rootNamespace.WithExterns(externs.AddRange(rootNamespace.Externs)).SyntaxNode!;
            var firstToken = newRootNamespace.GetFirstToken(includeZeroWidth: true);
            var index = TriviaHelper.IndexOfFirstNonBlankLineTrivia(firstToken.LeadingTrivia);
            if (index != 0)
            {
                var leadingTrivia = index == -1 ? SyntaxFactory.TriviaList() : SyntaxFactory.TriviaList(firstToken.LeadingTrivia.Skip(index));
                newRootNamespace = newRootNamespace.ReplaceToken(firstToken, firstToken.WithLeadingTrivia(leadingTrivia));
            }

            var newCompilationUnit = (CompilationUnitSyntax)compilationUnit.ReplaceNode(rootNamespace.SyntaxNode, newRootNamespace);
            return newCompilationUnit.WithExterns(SyntaxFactory.List(retainedExterns));
        }

        private static SyntaxNode MoveExternAliasesToCompilationRoot(SyntaxNode syntaxRoot, SyntaxTrivia endOfLine)
        {
            var compilationUnit = (CompilationUnitSyntax)syntaxRoot;
            var namespaceDeclaration = compilationUnit.Members.FirstOrDefault(member => BaseNamespaceDeclarationSyntaxWrapper.IsInstance(member));
            if (namespaceDeclaration == null)
            {
                return syntaxRoot;
            }

            var rootNamespace = (BaseNamespaceDeclarationSyntaxWrapper)namespaceDeclaration;
            if (rootNamespace.Externs.Count == 0)
            {
                return syntaxRoot;
            }

            var externs = NormalizeExternAliases(rootNamespace.Externs, string.Empty, endOfLine, withLeadingBlankLine: false, blankLineAfterLast: compilationUnit.Usings.Count == 0);
            var newRootNamespace = rootNamespace.WithExterns(default);

            var newCompilationUnit = (CompilationUnitSyntax)compilationUnit.ReplaceNode(rootNamespace.SyntaxNode, newRootNamespace.SyntaxNode);
            return newCompilationUnit.WithExterns(newCompilationUnit.Externs.AddRange(externs));
        }

        private static SyntaxList<ExternAliasDirectiveSyntax> NormalizeExternAliases(SyntaxList<ExternAliasDirectiveSyntax> externs, string indentation, SyntaxTrivia endOfLine, bool withLeadingBlankLine, bool blankLineAfterLast)
        {
            var result = new List<ExternAliasDirectiveSyntax>();
            for (var index = 0; index < externs.Count; index++)
            {
                var directive = externs[index];
                var normalized = directive.NormalizeWhitespace(indentation, endOfLine.ToString());
                if (!string.IsNullOrEmpty(indentation) || (withLeadingBlankLine && index == 0))
                {
                    var firstToken = normalized.GetFirstToken();
                    var leadingTrivia = firstToken.LeadingTrivia;
                    if (withLeadingBlankLine && index == 0)
                    {
                        leadingTrivia = SyntaxFactory.TriviaList(endOfLine).AddRange(leadingTrivia);
                    }

                    if (!string.IsNullOrEmpty(indentation))
                    {
                        leadingTrivia = SyntaxFactory.TriviaList(SyntaxFactory.Whitespace(indentation)).AddRange(leadingTrivia);
                    }

                    normalized = normalized.ReplaceToken(firstToken, firstToken.WithLeadingTrivia(leadingTrivia));
                }

                var lastToken = normalized.GetLastToken();
                var trailingTrivia = lastToken.TrailingTrivia;
                if (trailingTrivia.Count == 0 || !trailingTrivia.Last().IsKind(SyntaxKind.EndOfLineTrivia))
                {
                    trailingTrivia = trailingTrivia.Add(endOfLine);
                }

                if (blankLineAfterLast && index == externs.Count - 1)
                {
                    trailingTrivia = trailingTrivia.Add(endOfLine);
                }

                normalized = normalized.ReplaceToken(lastToken, lastToken.WithTrailingTrivia(trailingTrivia));
                result.Add(normalized);
            }

            return SyntaxFactory.List(result);
        }

        private static bool CanRelocateExternAliases(CompilationUnitSyntax compilationUnit, UsingDirectivesPlacement placement)
        {
            var rootNamespace = compilationUnit.Members.FirstOrDefault(member => BaseNamespaceDeclarationSyntaxWrapper.IsInstance(member));
            if (rootNamespace == null)
            {
                return true;
            }

            var namespaceSyntax = (BaseNamespaceDeclarationSyntaxWrapper)rootNamespace;
            SyntaxList<ExternAliasDirectiveSyntax> aliasesToMove;
            IEnumerable<ExternAliasDirectiveSyntax> targetAliases;
            if (placement == UsingDirectivesPlacement.InsideNamespace)
            {
                aliasesToMove = SyntaxFactory.List(compilationUnit.Externs.Where(alias => !alias.IsUsedByGlobalUsing(compilationUnit.Usings)));
                targetAliases = namespaceSyntax.Externs;
            }
            else if (placement == UsingDirectivesPlacement.OutsideNamespace)
            {
                aliasesToMove = namespaceSyntax.Externs;
                targetAliases = compilationUnit.Externs;
            }
            else
            {
                return true;
            }

            if (aliasesToMove.Count == 0)
            {
                return true;
            }

            var targetAliasNames = new HashSet<string>(targetAliases.Select(alias => alias.Identifier.ValueText), StringComparer.Ordinal);
            var sourceMap = SourceMap.FromCompilationUnit(compilationUnit);
            foreach (var alias in aliasesToMove)
            {
                if (targetAliasNames.Contains(alias.Identifier.ValueText)
                    || sourceMap.GetContainingSpan(alias) != TreeTextSpan.Empty)
                {
                    return false;
                }
            }

            return true;
        }

        private static SyntaxNode StripMultipleBlankLines(SyntaxNode syntaxRoot)
        {
            var replaceMap = new Dictionary<SyntaxToken, SyntaxToken>();

            var usingDirectives = syntaxRoot.GetAnnotatedNodes(UsingCodeFixAnnotation).Cast<UsingDirectiveSyntax>();

            foreach (var usingDirective in usingDirectives)
            {
                var nextToken = usingDirective.SemicolonToken.GetNextToken(true);

                // start at -1 to compensate for the always present end-of-line.
                var trailingCount = -1;

                // count the blanks lines at the end of the using statement.
                foreach (var trivia in usingDirective.SemicolonToken.TrailingTrivia.Reverse())
                {
                    if (!trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                    {
                        break;
                    }

                    trailingCount++;
                }

                // count the blank lines at the start of the next token
                var leadingCount = 0;

                foreach (var trivia in nextToken.LeadingTrivia)
                {
                    if (!trivia.IsKind(SyntaxKind.EndOfLineTrivia))
                    {
                        break;
                    }

                    leadingCount++;
                }

                if ((trailingCount + leadingCount) > 1)
                {
                    var totalStripCount = trailingCount + leadingCount - 1;

                    if (trailingCount > 0)
                    {
                        var trailingStripCount = Math.Min(totalStripCount, trailingCount);

                        var trailingTrivia = usingDirective.SemicolonToken.TrailingTrivia;
                        replaceMap[usingDirective.SemicolonToken] = usingDirective.SemicolonToken.WithTrailingTrivia(trailingTrivia.Take(trailingTrivia.Count - trailingStripCount));
                        totalStripCount -= trailingStripCount;
                    }

                    if (totalStripCount > 0)
                    {
                        replaceMap[nextToken] = nextToken.WithLeadingTrivia(nextToken.LeadingTrivia.Skip(totalStripCount));
                    }
                }
            }

            var newSyntaxRoot = syntaxRoot.ReplaceTokens(replaceMap.Keys, (original, rewritten) => replaceMap[original]);
            return newSyntaxRoot;
        }

        private static ImmutableArray<SyntaxTrivia> GetFileHeader(SyntaxNode syntaxRoot)
        {
            var onBlankLine = true;
            var hasHeader = false;
            var fileHeaderBuilder = ImmutableArray.CreateBuilder<SyntaxTrivia>();

            var firstToken = syntaxRoot.GetFirstToken(includeZeroWidth: true);
            var firstTokenLeadingTrivia = firstToken.LeadingTrivia;

            int i;
            for (i = 0; i < firstTokenLeadingTrivia.Count; i++)
            {
                bool done = false;
                switch (firstTokenLeadingTrivia[i].Kind())
                {
                case SyntaxKind.SingleLineCommentTrivia:
                case SyntaxKind.MultiLineCommentTrivia:
                    fileHeaderBuilder.Add(firstTokenLeadingTrivia[i]);
                    onBlankLine = false;
                    break;

                case SyntaxKind.WhitespaceTrivia:
                    fileHeaderBuilder.Add(firstTokenLeadingTrivia[i]);
                    break;

                case SyntaxKind.EndOfLineTrivia:
                    hasHeader = true;
                    fileHeaderBuilder.Add(firstTokenLeadingTrivia[i]);

                    if (onBlankLine)
                    {
                        done = true;
                    }
                    else
                    {
                        onBlankLine = true;
                    }

                    break;

                default:
                    done = true;
                    break;
                }

                if (done)
                {
                    break;
                }
            }

            return hasHeader ? fileHeaderBuilder.ToImmutableArray() : ImmutableArray.Create<SyntaxTrivia>();
        }

        private static SyntaxNode ReAddFileHeader(SyntaxNode syntaxRoot, ImmutableArray<SyntaxTrivia> fileHeader)
        {
            if (fileHeader.IsEmpty)
            {
                // Only re-add the file header if it was stripped.
                return syntaxRoot;
            }

            var firstToken = syntaxRoot.GetFirstToken(includeZeroWidth: true);
            var newLeadingTrivia = firstToken.LeadingTrivia.InsertRange(0, fileHeader);
            return syntaxRoot.ReplaceToken(firstToken, firstToken.WithLeadingTrivia(newLeadingTrivia));
        }

        private class UsingSyntaxRewriter : CSharpSyntaxRewriter
        {
            private readonly List<UsingDirectiveSyntax> stripList;
            private readonly Dictionary<UsingDirectiveSyntax, UsingDirectiveSyntax> replaceMap;
            private readonly ImmutableArray<SyntaxTrivia> fileHeader;
            private readonly LinkedList<SyntaxToken> tokensToStrip = new LinkedList<SyntaxToken>();

            public UsingSyntaxRewriter(List<UsingDirectiveSyntax> stripList, Dictionary<UsingDirectiveSyntax, UsingDirectiveSyntax> replaceMap, ImmutableArray<SyntaxTrivia> fileHeader)
            {
                this.stripList = stripList;
                this.replaceMap = replaceMap;
                this.fileHeader = fileHeader;
            }

            public override SyntaxNode? VisitUsingDirective(UsingDirectiveSyntax node)
            {
                // The strip list is used to remove using directives that will be moved.
                if (this.stripList.Contains(node))
                {
                    var nextToken = node.SemicolonToken.GetNextToken();

                    if (!nextToken.IsKind(SyntaxKind.None))
                    {
                        var index = TriviaHelper.IndexOfFirstNonBlankLineTrivia(nextToken.LeadingTrivia);
                        if (index != 0)
                        {
                            this.tokensToStrip.AddLast(nextToken);
                        }
                    }

                    return null;
                }

                // The replacement map is used to replace using declarations in place in sorted order (inside directive trivia)
                UsingDirectiveSyntax replacementNode;
                if (this.replaceMap.TryGetValue(node, out replacementNode))
                {
                    return replacementNode;
                }

                return base.VisitUsingDirective(node);
            }

            public override SyntaxToken VisitToken(SyntaxToken token)
            {
                if (this.tokensToStrip.Contains(token))
                {
                    this.tokensToStrip.Remove(token);

                    var index = TriviaHelper.IndexOfFirstNonBlankLineTrivia(token.LeadingTrivia);
                    var newLeadingTrivia = (index == -1) ? SyntaxFactory.TriviaList() : SyntaxFactory.TriviaList(token.LeadingTrivia.Skip(index));
                    return token.WithLeadingTrivia(newLeadingTrivia);
                }

                return base.VisitToken(token);
            }

            public override SyntaxTrivia VisitTrivia(SyntaxTrivia trivia)
            {
                if (this.fileHeader.Contains(trivia))
                {
                    return default;
                }

                return base.VisitTrivia(trivia);
            }
        }

        private class FixAll : DocumentBasedFixAllProvider
        {
            public static FixAllProvider Instance { get; } = new FixAll();

            /// <inheritdoc/>
            protected override string CodeActionTitle
                => OrderingResources.UsingCodeFix;

            /// <inheritdoc/>
            protected override async Task<SyntaxNode?> FixAllInDocumentAsync(FixAllContext fixAllContext, Document document, ImmutableArray<Diagnostic> diagnostics)
            {
                if (diagnostics.IsEmpty)
                {
                    return null;
                }

                var syntaxRoot = await document.GetSyntaxRootAsync(fixAllContext.CancellationToken).ConfigureAwait(false);

                // Force preserving the placement of using directives when we are fixing any diagnostic not directly
                // related to placement of using directives inside/outside namespaces.
                var forcePreserve = diagnostics.All(d => d.Id != SA1200UsingDirectivesMustBePlacedCorrectly.DiagnosticId);

                Document newDocument = await GetTransformedDocumentAsync(document, syntaxRoot, forcePreserve, fixAllContext.CancellationToken).ConfigureAwait(false);
                return await newDocument.GetSyntaxRootAsync(fixAllContext.CancellationToken).ConfigureAwait(false);
            }
        }
    }
}
