// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.LayoutRules;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using StyleCop.Analyzers.Lightup;

/// <summary>
/// The <c>=&gt;</c> token of an expression-bodied member, lambda, or switch arm is the last token on its line.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class SA1522ArrowTokenMustNotBeTheLastTokenOnTheLine : DiagnosticAnalyzer
{
    /// <summary>
    /// The ID for diagnostics produced by this analyzer.
    /// </summary>
    public const string DiagnosticId = "SA1522";

    private static readonly LocalizableString Title = new LocalizableResourceString(nameof(LayoutResources.SA1522Title), LayoutResources.ResourceManager, typeof(LayoutResources));
    private static readonly LocalizableString MessageFormat = new LocalizableResourceString(nameof(LayoutResources.SA1522MessageFormat), LayoutResources.ResourceManager, typeof(LayoutResources));
    private static readonly LocalizableString Description = new LocalizableResourceString(nameof(LayoutResources.SA1522Description), LayoutResources.ResourceManager, typeof(LayoutResources));
    private static readonly string HelpLink = HelpLinkHelper.GetHelpLink(DiagnosticId);

    private static readonly DiagnosticDescriptor Descriptor =
        new DiagnosticDescriptor(DiagnosticId, Title, MessageFormat, AnalyzerCategory.LayoutRules, DiagnosticSeverity.Warning, AnalyzerConstants.EnabledByDefault, Description, HelpLink);

    private static readonly Action<SyntaxNodeAnalysisContext> ArrowExpressionClauseAction = HandleArrowExpressionClause;
    private static readonly Action<SyntaxNodeAnalysisContext> LambdaExpressionAction = HandleLambdaExpression;
    private static readonly Action<SyntaxNodeAnalysisContext> SwitchExpressionArmAction = HandleSwitchExpressionArm;

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(Descriptor);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(ArrowExpressionClauseAction, SyntaxKind.ArrowExpressionClause);
        context.RegisterSyntaxNodeAction(LambdaExpressionAction, SyntaxKind.SimpleLambdaExpression, SyntaxKind.ParenthesizedLambdaExpression);
        context.RegisterSyntaxNodeAction(SwitchExpressionArmAction, SyntaxKindEx.SwitchExpressionArm);
    }

    private static void HandleArrowExpressionClause(SyntaxNodeAnalysisContext context)
    {
        var clause = (ArrowExpressionClauseSyntax)context.Node;
        HandleArrowToken(context, clause.ArrowToken);
    }

    private static void HandleLambdaExpression(SyntaxNodeAnalysisContext context)
    {
        var lambda = (LambdaExpressionSyntax)context.Node;
        HandleArrowToken(context, lambda.ArrowToken);
    }

    private static void HandleSwitchExpressionArm(SyntaxNodeAnalysisContext context)
    {
        var arm = (SwitchExpressionArmSyntaxWrapper)context.Node;
        HandleArrowToken(context, arm.EqualsGreaterThanToken);
    }

    private static void HandleArrowToken(SyntaxNodeAnalysisContext context, SyntaxToken arrowToken)
    {
        if (arrowToken.IsMissing || arrowToken.SyntaxTree is null)
        {
            return;
        }

        var nextToken = arrowToken.GetNextToken();

        // A statement lambda's opening brace must be on its own line (SA1500), so '=>' is necessarily last on the line.
        if (nextToken.Parent is BlockSyntax block && block.Parent == arrowToken.Parent)
        {
            return;
        }

        if (nextToken.SyntaxTree is null)
        {
            return;
        }

        var arrowLine = arrowToken.SyntaxTree.GetLineSpan(arrowToken.Span).EndLinePosition.Line;
        var nextLine = nextToken.SyntaxTree.GetLineSpan(nextToken.Span).StartLinePosition.Line;
        if (arrowLine == nextLine)
        {
            return;
        }

        context.ReportDiagnostic(Diagnostic.Create(Descriptor, arrowToken.GetLocation()));
    }
}
