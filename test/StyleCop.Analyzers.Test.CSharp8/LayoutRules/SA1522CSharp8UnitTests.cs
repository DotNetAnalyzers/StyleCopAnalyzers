// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.CSharp8.LayoutRules;

using System.Threading.Tasks;
using Xunit;
using Verify = StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.LayoutRules.SA1522ArrowTokenMustNotBeTheLastTokenOnTheLine,
    StyleCop.Analyzers.LayoutRules.SA1522CodeFixProvider>;

/// <summary>
/// Unit tests for <see cref="StyleCop.Analyzers.LayoutRules.SA1522ArrowTokenMustNotBeTheLastTokenOnTheLine"/> that require C# 8.
/// </summary>
public partial class SA1522CSharp8UnitTests
{
    /// <summary>
    /// Verifies switch expression arms: an arrow that shares its line with the expression is allowed, and an arrow at the end of a line is joined.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    [WorkItem(3390, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3390")]
    public async Task TestSwitchExpressionArmsAsync()
    {
        var testCode = /* lang=c#-test */ """
            internal class C
            {
                internal string M(int value) => value switch
                {
                    1 => "one",
                    2
                        => "two",
                    3 [|=>|]
                        "three",
                    4 [|=>|]
                        "four"
                            + "!",
                    _ => "other",
                };
            }
            """;
        var fixedCode = /* lang=c#-test */ """
            internal class C
            {
                internal string M(int value) => value switch
                {
                    1 => "one",
                    2
                        => "two",
                    3 => "three",
                    4 => "four"
                            + "!",
                    _ => "other",
                };
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
        }.RunAsync().ConfigureAwait(false);
    }
}
