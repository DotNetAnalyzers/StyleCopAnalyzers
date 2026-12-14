// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.LayoutRules;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;
using Verify = StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.LayoutRules.SA1522ArrowMustNotBeTheLastTokenOnALine,
    StyleCop.Analyzers.LayoutRules.SA1522CodeFixProvider>;

/// <summary>
/// Unit tests for <see cref="StyleCop.Analyzers.LayoutRules.SA1522ArrowMustNotBeTheLastTokenOnALine"/>.
/// </summary>
[WorkItem(3390, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3390")]
public class SA1522UnitTests
{
    /// <summary>
    /// Verifies that both expression-body layouts from the issue are accepted, including lambdas whose brace starts the next line.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    public async Task TestAllowedLayoutsAsync()
    {
        var source = /* lang=c#-test */ """
            using System;

            public class C
            {
                public int SameLineProperty => 1;

                public int NextLineProperty
                    => 2;

                public void MyMethod() => DoX();

                public void OtherMethod()
                    => DoX();

                public Func<int, int> Nested()
                    => x => x + 1;

                public void Lambdas()
                {
                    Func<int> sameLine = () => 1;
                    Func<int> nextLine = ()
                        => 1;
                    Func<int, int> wrapped = x => x +
                        1;
                    Action block = () =>
                    {
                    };
                }

                private void DoX()
                {
                }
            }
            """;

        await Verify.VerifyCSharpDiagnosticAsync(source, DiagnosticResult.EmptyDiagnosticResults).ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that an arrow which ends a line is joined with the following expression.
    /// </summary>
    /// <param name="newline">The newline sequence to test.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task TestArrowEndingTheLineIsJoinedAsync(string newline)
    {
        var source = """
            using System;

            public class C
            {
                public int P [|=>|]
                    1;

                public int Q
                    [|=>|]
                    2;

                public void MyMethod() [|=>|]
                    DoX();

                public void OtherMethod()
                    [|=>|]

                    DoX();

                public void Call(int value)
                {
                }

                public void MultiLine() [|=>|]
                    Call(
                        1);

                public void Lambdas()
                {
                    Func<int, int> simple = x [|=>|]
                        x + 1;
                    Func<int, int> parenthesized = (int x) [|=>|]
                        x + 1;
                    Func<int, Func<int, int>> nested = x [|=>|]
                        y [|=>|]
                            y + x;
                }

                private void DoX()
                {
                }
            }
            """.Replace("\r\n", "\n").Replace("\n", newline);

        var fixedSource = """
            using System;

            public class C
            {
                public int P => 1;

                public int Q
                    => 2;

                public void MyMethod() => DoX();

                public void OtherMethod()
                    => DoX();

                public void Call(int value)
                {
                }

                public void MultiLine() => Call(
                        1);

                public void Lambdas()
                {
                    Func<int, int> simple = x => x + 1;
                    Func<int, int> parenthesized = (int x) => x + 1;
                    Func<int, Func<int, int>> nested = x => y => y + x;
                }

                private void DoX()
                {
                }
            }
            """.Replace("\r\n", "\n").Replace("\n", newline);

        await new Verify.CSharpTest
        {
            TestCode = source,
            FixedCode = fixedSource,
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that a single-line block comment is preserved when the expression is moved up.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    public async Task TestSingleLineBlockCommentIsPreservedAsync()
    {
        var source = /* lang=c#-test */ """
            public class C
            {
                public void AfterArrow() [|=>|] /* keep */
                    DoX();

                public void BeforeExpression() [|=>|]
                    /* keep */ DoX();

                private void DoX()
                {
                }
            }
            """;

        var fixedSource = /* lang=c#-test */ """
            public class C
            {
                public void AfterArrow() => /* keep */ DoX();

                public void BeforeExpression() => /* keep */ DoX();

                private void DoX()
                {
                }
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = source,
            FixedCode = fixedSource,
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that an end-of-line comment is reported but not rewritten.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    public async Task TestEndOfLineCommentIsNotFixedAsync()
    {
        var source = /* lang=c#-test */ """
            public class C
            {
                public void MyMethod() [|=>|] // keep
                    DoX();

                private void DoX()
                {
                }
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = source,
            FixedCode = source,
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that a block comment containing a newline is reported but not rewritten.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    public async Task TestMultiLineBlockCommentIsNotFixedAsync()
    {
        var source = /* lang=c#-test */ """
            public class C
            {
                public void MyMethod() [|=>|] /* keep
                    */ DoX();

                private void DoX()
                {
                }
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = source,
            FixedCode = source,
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that a preprocessor directive between the arrow and the expression is reported but not rewritten.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    public async Task TestDirectiveIsNotFixedAsync()
    {
        var source = /* lang=c#-test */ """
            public class C
            {
                public void MyMethod() [|=>|]
            #if true
                    DoX();
            #else
                    DoY();
            #endif

                private void DoX()
                {
                }

                private void DoY()
                {
                }
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = source,
            FixedCode = source,
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that Fix All joins a fixable arrow and leaves an arrow that cannot be fixed safely.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    public async Task TestFixAllLeavesUnfixableArrowAsync()
    {
        var source = /* lang=c#-test */ """
            public class C
            {
                public void Fixable() [|=>|]
                    DoX();

                public void Commented() [|=>|] // keep
                    DoX();

                private void DoX()
                {
                }
            }
            """;

        var fixedSource = /* lang=c#-test */ """
            public class C
            {
                public void Fixable() => DoX();

                public void Commented() => // keep
                    DoX();

                private void DoX()
                {
                }
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = source,
            FixedCode = fixedSource,
            RemainingDiagnostics =
            {
                Verify.Diagnostic().WithSpan(5, 29, 5, 31),
            },
        }.RunAsync().ConfigureAwait(false);
    }

    /// <summary>
    /// Verifies that an incomplete arrow is not reported while the expression is still missing.
    /// Compiler diagnostics are ignored because the snippet is intentionally invalid.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    public async Task TestMissingExpressionIsNotReportedAsync()
    {
        var source = /* lang=c#-test */ """
            public class C
            {
                public void MyMethod() =>
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = source,
            CompilerDiagnostics = CompilerDiagnostics.None,
        }.RunAsync().ConfigureAwait(false);
    }
}
