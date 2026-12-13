// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.CSharp7.ReadabilityRules;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using StyleCop.Analyzers.Test.ReadabilityRules;
using Xunit;
using static StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.ReadabilityRules.SA1146DoNotCompareBooleanExpressionsWithTrue,
    StyleCop.Analyzers.ReadabilityRules.SA1146CodeFixProvider>;

public partial class SA1146CSharp7UnitTests : SA1146UnitTests
{
    [Fact]
    public async Task TestDefaultLiteralAsync()
    {
        var testCode = """
            class C
            {
                void M()
                {
                    var a = {|#0:default == true|};
                    var b = {|#1:default != true|};
                    var c = {|#2:true == default|};
                }
            }
            """;
        var fixedCode = """
            class C
            {
                void M()
                {
                    var a = default(bool);
                    var b = !default(bool);
                    var c = default(bool);
                }
            }
            """;
        await VerifyCSharpFixAsync(LanguageVersion.CSharp7_1, testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1), Diagnostic().WithLocation(2) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestIsTrueAsync()
    {
        var testCode = """
            class C
            {
                bool M(bool value, bool? nullable, object other)
                {
                    return {|#0:value is true|} || nullable is true || other is true || value is false;
                }
            }
            """;
        var fixedCode = """
            class C
            {
                bool M(bool value, bool? nullable, object other)
                {
                    return value || nullable is true || other is true || value is false;
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, Diagnostic().WithLocation(0), fixedCode).ConfigureAwait(false);
    }
}
