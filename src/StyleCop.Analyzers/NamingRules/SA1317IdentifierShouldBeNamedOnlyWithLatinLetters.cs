// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.NamingRules;

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using StyleCop.Analyzers.Helpers;
using StyleCop.Analyzers.Lightup;

/// <summary>
/// An identifier name contains letters other than the basic Latin letters A-Z and a-z.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
internal class SA1317IdentifierShouldBeNamedOnlyWithLatinLetters : DiagnosticAnalyzer
{
    /// <summary>
    /// The ID for diagnostics produced by the <see cref="SA1317IdentifierShouldBeNamedOnlyWithLatinLetters"/> analyzer.
    /// </summary>
    public const string DiagnosticId = "SA1317";
    private static readonly string HelpLink = HelpLinkHelper.GetHelpLink(DiagnosticId);
    private static readonly LocalizableString Title = new LocalizableResourceString(nameof(NamingResources.SA1317Title), NamingResources.ResourceManager, typeof(NamingResources));
    private static readonly LocalizableString MessageFormat = new LocalizableResourceString(nameof(NamingResources.SA1317MessageFormat), NamingResources.ResourceManager, typeof(NamingResources));
    private static readonly LocalizableString Description = new LocalizableResourceString(nameof(NamingResources.SA1317Description), NamingResources.ResourceManager, typeof(NamingResources));

    private static readonly DiagnosticDescriptor Descriptor =
        new DiagnosticDescriptor(DiagnosticId, Title, MessageFormat, AnalyzerCategory.NamingRules, DiagnosticSeverity.Warning, AnalyzerConstants.EnabledByDefault, Description, HelpLink);

    private static readonly Action<SyntaxNodeAnalysisContext> DeclarationAction = HandleDeclaration;
    private static readonly Action<SyntaxNodeAnalysisContext> NamespaceDeclarationAction = HandleNamespaceDeclaration;

    /// <inheritdoc/>
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } =
        ImmutableArray.Create(Descriptor);

    /// <inheritdoc/>
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterSyntaxNodeAction(NamespaceDeclarationAction, SyntaxKinds.BaseNamespaceDeclaration);
        context.RegisterSyntaxNodeAction(DeclarationAction, SyntaxKinds.BaseTypeDeclaration);
        context.RegisterSyntaxNodeAction(
            DeclarationAction,
            SyntaxKind.ConstructorDeclaration,
            SyntaxKind.DestructorDeclaration,
            SyntaxKind.MethodDeclaration,
            SyntaxKind.PropertyDeclaration,
            SyntaxKind.EventDeclaration,
            SyntaxKind.EnumMemberDeclaration,
            SyntaxKind.DelegateDeclaration,
            SyntaxKind.VariableDeclarator,
            SyntaxKind.Parameter,
            SyntaxKind.TypeParameter,
            SyntaxKind.ForEachStatement,
            SyntaxKind.CatchDeclaration,
            SyntaxKind.FromClause,
            SyntaxKind.LetClause,
            SyntaxKind.JoinClause,
            SyntaxKind.JoinIntoClause,
            SyntaxKind.QueryContinuation,
            SyntaxKind.LabeledStatement,
            SyntaxKindEx.LocalFunctionStatement,
            SyntaxKindEx.SingleVariableDesignation,
            SyntaxKindEx.TupleElement);
    }

    private static void HandleNamespaceDeclaration(SyntaxNodeAnalysisContext context)
    {
        CheckNamespaceName(context, ((BaseNamespaceDeclarationSyntaxWrapper)context.Node).Name);
    }

    private static void CheckNamespaceName(SyntaxNodeAnalysisContext context, NameSyntax name)
    {
        if (name is QualifiedNameSyntax qualifiedName)
        {
            CheckNamespaceName(context, qualifiedName.Left);
            CheckIdentifierName(context, qualifiedName.Right.Identifier);
        }
        else if (name is SimpleNameSyntax simpleName)
        {
            CheckIdentifierName(context, simpleName.Identifier);
        }
    }

    private static void HandleDeclaration(SyntaxNodeAnalysisContext context)
    {
        var identifier = context.Node switch
        {
            BaseTypeDeclarationSyntax declaration => declaration.Identifier,
            MethodDeclarationSyntax declaration => declaration.Identifier,
            ConstructorDeclarationSyntax declaration => declaration.Identifier,
            DestructorDeclarationSyntax declaration => declaration.Identifier,
            PropertyDeclarationSyntax declaration => declaration.Identifier,
            EventDeclarationSyntax declaration => declaration.Identifier,
            EnumMemberDeclarationSyntax declaration => declaration.Identifier,
            DelegateDeclarationSyntax declaration => declaration.Identifier,
            VariableDeclaratorSyntax declaration => declaration.Identifier,
            ParameterSyntax declaration => declaration.Identifier,
            TypeParameterSyntax declaration => declaration.Identifier,
            ForEachStatementSyntax declaration => declaration.Identifier,
            CatchDeclarationSyntax declaration => declaration.Identifier,
            FromClauseSyntax declaration => declaration.Identifier,
            LetClauseSyntax declaration => declaration.Identifier,
            JoinClauseSyntax declaration => declaration.Identifier,
            JoinIntoClauseSyntax declaration => declaration.Identifier,
            QueryContinuationSyntax declaration => declaration.Identifier,
            LabeledStatementSyntax declaration => declaration.Identifier,
            _ => context.Node.Kind() switch
            {
                SyntaxKindEx.LocalFunctionStatement => ((LocalFunctionStatementSyntaxWrapper)context.Node).Identifier,
                SyntaxKindEx.SingleVariableDesignation => ((SingleVariableDesignationSyntaxWrapper)context.Node).Identifier,
                SyntaxKindEx.TupleElement => ((TupleElementSyntaxWrapper)context.Node).Identifier,
                _ => throw new InvalidOperationException("Unexpected declaration kind."),
            },
        };
        CheckIdentifierName(context, identifier);
    }

    private static void CheckIdentifierName(SyntaxNodeAnalysisContext context, SyntaxToken identifier)
    {
        string name = identifier.ValueText;
        if (string.IsNullOrEmpty(name))
        {
            return;
        }

        for (int i = 0; i < name.Length; i++)
        {
            if (name[i] > 127 && char.IsLetter(name[i]))
            {
                context.ReportDiagnostic(Diagnostic.Create(Descriptor, identifier.GetLocation(), name, i));
            }
        }
    }
}
