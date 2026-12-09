// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Helpers
{
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.CSharp.Syntax;
    using StyleCop.Analyzers.Lightup;

    internal static class TypeSyntaxHelper
    {
        public static TypeSyntax GetContainingNotEnclosingType(this TypeSyntax syntax)
        {
            while (true)
            {
                switch (syntax.Parent.Kind())
                {
                case SyntaxKind.ArrayType:
                case SyntaxKind.NullableType:
                case SyntaxKind.PointerType:
                    syntax = (TypeSyntax)syntax.Parent;
                    break;

                default:
                    return syntax;
                }
            }
        }

        public static bool IsReturnType(this TypeSyntax syntax)
        {
            return syntax.Parent.Kind() switch
            {
                SyntaxKind.MethodDeclaration => ((MethodDeclarationSyntax)syntax.Parent).ReturnType == syntax,
                SyntaxKind.OperatorDeclaration => ((OperatorDeclarationSyntax)syntax.Parent).ReturnType == syntax,
                SyntaxKind.ConversionOperatorDeclaration => ((ConversionOperatorDeclarationSyntax)syntax.Parent).Type == syntax,
                SyntaxKind.PropertyDeclaration or SyntaxKind.IndexerDeclaration or SyntaxKind.EventDeclaration => ((BasePropertyDeclarationSyntax)syntax.Parent).Type == syntax,
                SyntaxKind.VariableDeclaration => ((VariableDeclarationSyntax)syntax.Parent).Type == syntax,
                SyntaxKindEx.LocalFunctionStatement => ((LocalFunctionStatementSyntaxWrapper)syntax.Parent).ReturnType == syntax,
                _ => false,
            };
        }

        public static TypeSyntax StripRefFromType(this TypeSyntax syntax)
        {
            if (syntax.IsKind(SyntaxKindEx.RefType))
            {
                syntax = ((RefTypeSyntaxWrapper)syntax).Type;
            }

            return syntax;
        }
    }
}
