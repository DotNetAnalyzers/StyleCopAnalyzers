// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.CSharp9.ReadabilityRules;

using System.Threading.Tasks;
using StyleCop.Analyzers.Test.CSharp8.ReadabilityRules;
using Xunit;
using static StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.ReadabilityRules.SA1146DoNotCompareBooleanExpressionsWithTrue,
    StyleCop.Analyzers.ReadabilityRules.SA1146CodeFixProvider>;

public partial class SA1146CSharp9UnitTests : SA1146CSharp8UnitTests
{
    [Fact]
    public async Task TestParenthesizedDefaultLiteralAsync()
    {
        var testCode = """
            class C
            {
                void M()
                {
                    var a = {|#0:((/* keep */ default)) == true|};
                    var b = {|#1:default(bool) == true|};
                }
            }
            """;
        var fixedCode = """
            class C
            {
                void M()
                {
                    var a = ((/* keep */ default(bool)));
                    var b = default(bool);
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestParenthesizedPatternsAsync()
    {
        var testCode = """
            class C
            {
                bool M(bool value)
                {
                    return {|#0:value is ((true))|} || {|#1:value is (not (true))|}
                        || value is (false) || value is (not (false))
                        || value is (true or false) || value is (not (true and false));
                }
            }
            """;
        var fixedCode = """
            class C
            {
                bool M(bool value)
                {
                    return value || !value
                        || value is (false) || value is (not (false))
                        || value is (true or false) || value is (not (true and false));
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestIsNotTrueAsync()
    {
        var testCode = """
            class C
            {
                bool M(bool a, bool b, bool? nullable, object other)
                {
                    return {|#0:(a || b) is not true|} || nullable is not true || other is not true || a is not false;
                }
            }
            """;
        var fixedCode = """
            class C
            {
                bool M(bool a, bool b, bool? nullable, object other)
                {
                    return !(a || b) || nullable is not true || other is not true || a is not false;
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, Diagnostic().WithLocation(0), fixedCode).ConfigureAwait(false);
    }
}
