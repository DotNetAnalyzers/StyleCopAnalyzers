// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.ReadabilityRules;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;
using static StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.ReadabilityRules.SA1146DoNotCompareBooleanExpressionsWithTrue,
    StyleCop.Analyzers.ReadabilityRules.SA1146CodeFixProvider>;

public class SA1146UnitTests
{
    [Fact]
    public async Task TestEqualityAndInequalityAsync()
    {
        var testCode = """
            class C
            {
                bool M(bool a, bool b)
                {
                    return {|#0:a == true|} && {|#1:true == b|} && {|#2:a != true|};
                }
            }
            """;
        var fixedCode = """
            class C
            {
                bool M(bool a, bool b)
                {
                    return a && b && !a;
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1), Diagnostic().WithLocation(2) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestPrecedenceAsync()
    {
        var testCode = """
            class C
            {
                bool M(bool a, bool b, bool c)
                {
                    return {|#0:(a || b) != true|} && {|#1:(a || b) == true|} && c;
                }
            }
            """;
        var fixedCode = """
            class C
            {
                bool M(bool a, bool b, bool c)
                {
                    return !(a || b) && (a || b) && c;
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestArgumentsAndParenthesizedTrueAsync()
    {
        var testCode = """
            class C
            {
                void Consume(bool value) { }
                void M(bool value)
                {
                    Consume({|#0:value == (true)|});
                    Consume({|#1:value != true|});
                }
            }
            """;
        var fixedCode = """
            class C
            {
                void Consume(bool value) { }
                void M(bool value)
                {
                    Consume(value);
                    Consume(!value);
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestExclusionsAsync()
    {
        var testCode = """
            class Convertible
            {
                public static implicit operator bool(Convertible value) => true;
            }
            class C
            {
                bool M(bool a, bool? nullable, Convertible value)
                {
                    return true != a || a == false || false == a || a != false
                        || nullable == true || nullable != true || value == true;
                }
            }
            """;
        await VerifyCSharpDiagnosticAsync(testCode, DiagnosticResult.EmptyDiagnosticResults).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestCommentsAreNotDiscardedAsync()
    {
        var testCode = """
            class C
            {
                bool M(bool a) => {|#0:a /* keep */ == true|};
            }
            """;
        await VerifyCSharpFixAsync(testCode, Diagnostic().WithLocation(0), testCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestNestedFixAllAndOperandCommentsAsync()
    {
        var testCode = """
            class C
            {
                bool M(bool a, bool b)
                {
                    return {|#0:({|#1:(a /* keep */ || b) == true|}) != true|};
                }
            }
            """;
        var fixedCode = """
            class C
            {
                bool M(bool a, bool b)
                {
                    return !((a /* keep */ || b));
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1) }, fixedCode).ConfigureAwait(false);
    }
}
