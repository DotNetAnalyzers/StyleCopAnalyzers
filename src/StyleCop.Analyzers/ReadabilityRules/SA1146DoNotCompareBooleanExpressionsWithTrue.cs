// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.ReadabilityRules;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using StyleCop.Analyzers.Lightup;

/// <summary>
/// A Boolean expression is compared with the literal <see langword="true"/>.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal class SA1146DoNotCompareBooleanExpressionsWithTrue : DiagnosticAnalyzer
{
    public const string DiagnosticId = "SA1146";

    private static readonly LocalizableString Title = new LocalizableResourceString(nameof(ReadabilityResources.SA1146Title), ReadabilityResources.ResourceManager, typeof(ReadabilityResources));
    private static readonly LocalizableString MessageFormat = new LocalizableResourceString(nameof(ReadabilityResources.SA1146MessageFormat), ReadabilityResources.ResourceManager, typeof(ReadabilityResources));
    private static readonly LocalizableString Description = new LocalizableResourceString(nameof(ReadabilityResources.SA1146Description), ReadabilityResources.ResourceManager, typeof(ReadabilityResources));
    private static readonly DiagnosticDescriptor Descriptor = new(
        DiagnosticId,
        Title,
        MessageFormat,
        AnalyzerCategory.ReadabilityRules,
        DiagnosticSeverity.Warning,
        AnalyzerConstants.EnabledByDefault,
        Description,
        "https://dotnetanalyzers.github.io/StyleCopAnalyzers/ReadabilityRules.html#sa1146-do-not-compare-boolean-expressions-with-true");

    private static readonly Action<SyntaxNodeAnalysisContext> AnalyzeAction = Analyze;

    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(Descriptor);

    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();
        context.RegisterSyntaxNodeAction(AnalyzeAction, SyntaxKind.EqualsExpression, SyntaxKind.NotEqualsExpression, SyntaxKindEx.IsPatternExpression);
    }

    internal static bool TryGetOperand(SyntaxNode node, out ExpressionSyntax? operand, out bool negate)
    {
        operand = null;
        negate = false;
        if (node is BinaryExpressionSyntax binary)
        {
            negate = binary.IsKind(SyntaxKind.NotEqualsExpression);
            if (IsTrue(binary.Right))
            {
                operand = binary.Left;
            }
            else if (!negate && IsTrue(binary.Left))
            {
                operand = binary.Right;
            }
        }
        else if (node.IsKind(SyntaxKindEx.IsPatternExpression))
        {
            var expression = (IsPatternExpressionSyntaxWrapper)node;
            var pattern = expression.Pattern.SyntaxNode;
            while (pattern.IsKind(SyntaxKindEx.ParenthesizedPattern))
            {
                pattern = ((ParenthesizedPatternSyntaxWrapper)pattern).Pattern.SyntaxNode;
            }

            if (pattern.IsKind(SyntaxKindEx.NotPattern))
            {
                negate = true;
                pattern = ((UnaryPatternSyntaxWrapper)pattern).Pattern.SyntaxNode;
                while (pattern.IsKind(SyntaxKindEx.ParenthesizedPattern))
                {
                    pattern = ((ParenthesizedPatternSyntaxWrapper)pattern).Pattern.SyntaxNode;
                }
            }

            if (pattern.IsKind(SyntaxKindEx.ConstantPattern)
                && IsTrue(((ConstantPatternSyntaxWrapper)pattern).Expression))
            {
                operand = expression.Expression;
            }
        }

        return operand != null;
    }

    private static bool IsTrue(ExpressionSyntax expression)
    {
        while (expression is ParenthesizedExpressionSyntax parenthesized)
        {
            expression = parenthesized.Expression;
        }

        return expression.IsKind(SyntaxKind.TrueLiteralExpression);
    }

    private static void Analyze(SyntaxNodeAnalysisContext context)
    {
        if (TryGetOperand(context.Node, out var operand, out _)
            && context.SemanticModel.GetTypeInfo(operand!, context.CancellationToken).Type?.SpecialType == SpecialType.System_Boolean)
        {
            context.ReportDiagnostic(Diagnostic.Create(Descriptor, context.Node.GetLocation()));
        }
    }
}
