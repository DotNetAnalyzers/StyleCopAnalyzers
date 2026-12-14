// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.LayoutRules;

using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using StyleCop.Analyzers.Lightup;

/// <summary>
/// An expression-bodied member, lambda, or switch expression arm places its arrow token at the end of a line.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal sealed class SA1522ArrowMustNotBeTheLastTokenOnALine : DiagnosticAnalyzer
{
    /// <summary>
    /// The ID for diagnostics produced by this analyzer.
    /// </summary>
    public const string DiagnosticId = "SA1522";

    private static readonly LocalizableString Title = new LocalizableResourceString(nameof(LayoutResources.SA1522Title), LayoutResources.ResourceManager, typeof(LayoutResources));
    private static readonly LocalizableString MessageFormat = new LocalizableResourceString(nameof(LayoutResources.SA1522MessageFormat), LayoutResources.ResourceManager, typeof(LayoutResources));
    private static readonly LocalizableString Description = new LocalizableResourceString(nameof(LayoutResources.SA1522Description), LayoutResources.ResourceManager, typeof(LayoutResources));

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

        context.RegisterSyntaxNodeAction(HandleArrowExpressionClause, SyntaxKind.ArrowExpressionClause);
        context.RegisterSyntaxNodeAction(
            HandleLambdaExpression,
            SyntaxKind.SimpleLambdaExpression,
            SyntaxKind.ParenthesizedLambdaExpression);
        context.RegisterSyntaxNodeAction(HandleSwitchExpressionArm, SyntaxKindEx.SwitchExpressionArm);
    }

    private static void HandleArrowExpressionClause(SyntaxNodeAnalysisContext context)
    {
        var clause = (ArrowExpressionClauseSyntax)context.Node;
        if (clause.ArrowToken.IsMissing || clause.Expression.IsMissing)
        {
            return;
        }

        ReportIfArrowEndsLine(context, clause.ArrowToken);
    }

    private static void HandleLambdaExpression(SyntaxNodeAnalysisContext context)
    {
        var lambda = (LambdaExpressionSyntax)context.Node;

        // A block-bodied lambda conventionally places its opening brace on the following line.
        if (lambda.ArrowToken.IsMissing || lambda.Body.IsMissing || lambda.Body is BlockSyntax)
        {
            return;
        }

        ReportIfArrowEndsLine(context, lambda.ArrowToken);
    }

    private static void HandleSwitchExpressionArm(SyntaxNodeAnalysisContext context)
    {
        var arm = (SwitchExpressionArmSyntaxWrapper)context.Node;
        if (arm.EqualsGreaterThanToken.IsMissing || arm.Expression.IsMissing)
        {
            return;
        }

        ReportIfArrowEndsLine(context, arm.EqualsGreaterThanToken);
    }

    private static void ReportIfArrowEndsLine(SyntaxNodeAnalysisContext context, SyntaxToken arrowToken)
    {
        var nextToken = arrowToken.GetNextToken();
        if (nextToken.IsKind(SyntaxKind.None))
        {
            return;
        }

        var arrowLine = arrowToken.GetLocation().GetLineSpan().EndLinePosition.Line;
        var nextLine = nextToken.GetLocation().GetLineSpan().StartLinePosition.Line;
        if (nextLine > arrowLine)
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, arrowToken.GetLocation()));
        }
    }
}
