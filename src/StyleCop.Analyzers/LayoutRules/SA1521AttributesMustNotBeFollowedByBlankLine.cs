// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.LayoutRules;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

/// <summary>
/// An attribute list on a type or member declaration is followed by a blank line.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class SA1521AttributesMustNotBeFollowedByBlankLine : DiagnosticAnalyzer
{
    /// <summary>
    /// The ID for diagnostics produced by this analyzer.
    /// </summary>
    public const string DiagnosticId = "SA1521";

    private static readonly LocalizableString Title = new LocalizableResourceString(nameof(LayoutResources.SA1521Title), LayoutResources.ResourceManager, typeof(LayoutResources));
    private static readonly LocalizableString MessageFormat = new LocalizableResourceString(nameof(LayoutResources.SA1521MessageFormat), LayoutResources.ResourceManager, typeof(LayoutResources));
    private static readonly LocalizableString Description = new LocalizableResourceString(nameof(LayoutResources.SA1521Description), LayoutResources.ResourceManager, typeof(LayoutResources));

    private static readonly DiagnosticDescriptor Descriptor =
        new DiagnosticDescriptor(DiagnosticId, Title, MessageFormat, AnalyzerCategory.LayoutRules, DiagnosticSeverity.Warning, AnalyzerConstants.EnabledByDefault, Description, HelpLinkHelper.GetHelpLink(DiagnosticId));

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(Descriptor);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(HandleAttributeList, SyntaxKind.AttributeList);
    }

    private static void HandleAttributeList(SyntaxNodeAnalysisContext context)
    {
        var attributeList = (AttributeListSyntax)context.Node;
        if (attributeList.Parent is not MemberDeclarationSyntax declaration)
        {
            return;
        }

        var bracket = attributeList.CloseBracketToken;
        var trailingTrivia = bracket.TrailingTrivia;
        if (bracket.IsMissing || trailingTrivia.Count == 0 || !trailingTrivia[trailingTrivia.Count - 1].IsKind(SyntaxKind.EndOfLineTrivia))
        {
            return;
        }

        var nextToken = bracket.GetNextToken(includeZeroWidth: true);
        if (nextToken.IsMissing || nextToken.SpanStart >= declaration.Span.End)
        {
            return;
        }

        // The bracket's trailing newline belongs to the attribute line. Only remove whole blank lines after it.
        var start = nextToken.FullSpan.Start;
        var end = start;
        var hasBlockComment = false;
        foreach (var trivia in nextToken.LeadingTrivia)
        {
            switch (trivia.Kind())
            {
            case SyntaxKind.WhitespaceTrivia:
                break;
            case SyntaxKind.EndOfLineTrivia:
                if (hasBlockComment)
                {
                    // The block comment does not share the declaration's line.
                    return;
                }

                end = trivia.Span.End;
                break;
            case SyntaxKind.MultiLineCommentTrivia:
                hasBlockComment = true;
                break;
            default:
                // Leave spacing around standalone comments and directives to the rules that govern them.
                return;
            }
        }

        if (end > start)
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, Location.Create(context.Node.SyntaxTree, TextSpan.FromBounds(start, end))));
        }
    }
}
