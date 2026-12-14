// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.CSharp8.ReadabilityRules;

using System.Threading.Tasks;
using StyleCop.Analyzers.Test.CSharp7.ReadabilityRules;
using Xunit;
using static StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.ReadabilityRules.SA1146DoNotCompareBooleanExpressionsWithTrue,
    StyleCop.Analyzers.ReadabilityRules.SA1146CodeFixProvider>;

public partial class SA1146CSharp8UnitTests : SA1146CSharp7UnitTests
{
    [Fact]
    public async Task TestImplicitInArgumentWithNullForgivingOperatorPreservesValueAsync()
    {
        var testCode = """
            class C
            {
                bool M(in bool first, bool second) => first;
                void Test(bool a)
                {
                    M(({|#0:a == true|})!, a = false);
                }
            }
            """;
        var fixedCode = """
            class C
            {
                bool M(in bool first, bool second) => first;
                void Test(bool a)
                {
                    M(((bool)a)!, a = false);
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, Diagnostic().WithLocation(0), fixedCode).ConfigureAwait(false);
    }
}
