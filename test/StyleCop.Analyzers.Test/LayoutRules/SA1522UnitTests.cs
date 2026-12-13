// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.LayoutRules;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;
using Verify = StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.LayoutRules.SA1522ArrowTokenMustNotBeTheLastTokenOnTheLine,
    StyleCop.Analyzers.LayoutRules.SA1522CodeFixProvider>;

/// <summary>
/// Unit tests for <see cref="StyleCop.Analyzers.LayoutRules.SA1522ArrowTokenMustNotBeTheLastTokenOnTheLine"/>.
/// </summary>
public class SA1522UnitTests
{
    /// <summary>
    /// Verifies the two expression-bodied layouts accepted for #3390, and fixes the layouts that leave <c>=&gt;</c> at the end of a line.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    [WorkItem(3390, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3390")]
    public async Task TestExpressionBodiedMethodLayoutsFromIssue3390Async()
    {
        var testCode = /* lang=c#-test */ """
            internal class C
            {
                internal void AllowedSingleLine() => DoX();

                internal void AllowedBreakBeforeArrow()
                    => DoX();

                internal void BrokenAfterArrow() [|=>|]
                    DoX();

                internal void BrokenOnItsOwnLine()
                    [|=>|]
                    DoX();

                private static void DoX()
                {
                }
            }
            """;
        var fixedCode = /* lang=c#-test */ """
            internal class C
            {
                internal void AllowedSingleLine() => DoX();

                internal void AllowedBreakBeforeArrow()
                    => DoX();

                internal void BrokenAfterArrow() => DoX();

                internal void BrokenOnItsOwnLine()
                    => DoX();

                private static void DoX()
                {
                }
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that an arrow followed by a token on the same line is not reported, including statement lambdas whose brace starts the next line.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    [WorkItem(3390, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3390")]
    public async Task TestAllowedArrowLayoutsAreNotReportedAsync()
    {
        var testCode = /* lang=c#-test */ """
            internal class C
            {
                internal int Property => 1;

                internal int WrappedProperty
                    => 1;

                internal int this[int index] => index;

                public static C operator +(C left, C right) => left;

                internal int Generic<T>() => 1;

                internal void M()
                {
                    System.Func<int, int> simple = x => x;
                    System.Func<int, int> parenthesized = (int x) => x + 1;
                    System.Func<int, int> wrapped = x
                        => x + 1;
                    System.Func<int, int> noted = x => /* keep */ x;
                    System.Action statement = () =>
                    {
                    };
                    System.Action<int> simpleStatement = x =>
                    {
                    };
                    System.Func<System.Threading.Tasks.Task> asyncStatement = async () =>
                    {
                        await System.Threading.Tasks.Task.Yield();
                    };
                }
            }
            """;

        await Verify.VerifyCSharpDiagnosticAsync(testCode, DiagnosticResult.EmptyDiagnosticResults).ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that an arrow at the end of a line is reported and the following token is joined onto that line.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    [WorkItem(3390, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3390")]
    public async Task TestArrowAtEndOfLineIsJoinedAsync()
    {
        var testCode = /* lang=c#-test */ """
            internal class C
            {
                internal int Value { get; set; }

                internal int Property [|=>|]
                    1;

                internal int this[int index] [|=>|]
                    index;

                public static C operator +(C left, C right)
                    [|=>|]
                    left;

                internal int Generic<T>() [|=>|]
                    1;

                internal C Created() [|=>|]
                    new C
                    {
                        Value = 1,
                    };

                internal int Nested(int value) [|=>|]
                    Transform(value, x [|=>|]
                        x + 1);

                internal int Blank() [|=>|]

                    1;

                private static int Transform(int value, System.Func<int, int> selector) => selector(value);
            }
            """;
        var fixedCode = /* lang=c#-test */ """
            internal class C
            {
                internal int Value { get; set; }

                internal int Property => 1;

                internal int this[int index] => index;

                public static C operator +(C left, C right)
                    => left;

                internal int Generic<T>() => 1;

                internal C Created() => new C
                    {
                        Value = 1,
                    };

                internal int Nested(int value) => Transform(value, x => x + 1);

                internal int Blank() => 1;

                private static int Transform(int value, System.Func<int, int> selector) => selector(value);
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that spaces or a tab between <c>=&gt;</c> and the next token are treated as whitespace and the token is joined.
    /// </summary>
    /// <param name="testCode">The code that leaves <c>=&gt;</c> at the end of a line.</param>
    /// <param name="fixedCode">The code after the next token is joined onto the arrow's line.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Theory]
    [WorkItem(3390, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3390")]
    [InlineData(
        "internal class C\r\n{\r\n    internal int Spaced() [|=>|]   \r\n    1;\r\n}\r\n",
        "internal class C\r\n{\r\n    internal int Spaced() => 1;\r\n}\r\n")]
    [InlineData(
        "internal class C\r\n{\r\n    internal int Tabbed() [|=>|]\r\n\t1;\r\n}\r\n",
        "internal class C\r\n{\r\n    internal int Tabbed() => 1;\r\n}\r\n")]
    public async Task TestWhitespaceBeforeNextTokenIsJoinedAsync(string testCode, string fixedCode)
    {
        // These snippets are ordinary strings so the tab and trailing spaces are not tokens in this file.
        await new Verify.CSharpTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that a comment between <c>=&gt;</c> and the next token is preserved and no code fix is offered.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    [WorkItem(3390, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3390")]
    public async Task TestCommentPreventsCodeFixAsync()
    {
        var testCode = /* lang=c#-test */ """
            internal class C
            {
                internal int EndOfLine() {|#0:=>|} // keep
                    1;

                internal int NextLine() {|#1:=>|}
                    // keep
                    2;

                internal int Block() {|#2:=>|} /* keep
                    */ 3;
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = testCode,
            ExpectedDiagnostics =
            {
                Verify.Diagnostic().WithLocation(0),
                Verify.Diagnostic().WithLocation(1),
                Verify.Diagnostic().WithLocation(2),
            },
            FixedCode = testCode,
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that a preprocessor directive between <c>=&gt;</c> and the next token is preserved and no code fix is offered.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    [WorkItem(3390, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3390")]
    public async Task TestDirectivePreventsCodeFixAsync()
    {
        var testCode = /* lang=c#-test */ """
            internal class C
            {
                internal int M() {|#0:=>|}
            #if true
                    1
            #else
                    2
            #endif
                    ;
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = testCode,
            ExpectedDiagnostics = { Verify.Diagnostic().WithLocation(0) },
            FixedCode = testCode,
        }.RunAsync().ConfigureAwait(false);
    }
}
