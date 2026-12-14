// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.CSharp8.LayoutRules;

using System.Threading.Tasks;
using StyleCop.Analyzers.Test.CSharp7.LayoutRules;
using Xunit;
using Verify = StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.LayoutRules.SA1522ArrowMustNotBeTheLastTokenOnALine,
    StyleCop.Analyzers.LayoutRules.SA1522CodeFixProvider>;

/// <summary>
/// Unit tests for <see cref="StyleCop.Analyzers.LayoutRules.SA1522ArrowMustNotBeTheLastTokenOnALine"/> on switch expression arms.
/// </summary>
public partial class SA1522CSharp8UnitTests : SA1522CSharp7UnitTests
{
    /// <summary>
    /// Verifies that a switch arm arrow is reported only when it is the last token on its line.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    public async Task TestSwitchExpressionArmsAsync()
    {
        var source = /* lang=c#-test */ """
            public class C
            {
                public int M(int value) => value switch
                {
                    1 => 2,
                    3 [|=>|]
                        4,
                    5
                        => 6,
                    7
                        [|=>|]
                        8,
                    _ => 0,
                };
            }
            """;

        var fixedSource = /* lang=c#-test */ """
            public class C
            {
                public int M(int value) => value switch
                {
                    1 => 2,
                    3 => 4,
                    5
                        => 6,
                    7
                        => 8,
                    _ => 0,
                };
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = source,
            FixedCode = fixedSource,
        }.RunAsync().ConfigureAwait(false);
    }
}
