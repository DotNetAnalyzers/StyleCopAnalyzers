// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.CSharp7.LayoutRules;

using System.Threading.Tasks;
using Xunit;
using Verify = StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.LayoutRules.SA1522ArrowTokenMustNotBeTheLastTokenOnTheLine,
    StyleCop.Analyzers.LayoutRules.SA1522CodeFixProvider>;

/// <summary>
/// Unit tests for <see cref="StyleCop.Analyzers.LayoutRules.SA1522ArrowTokenMustNotBeTheLastTokenOnTheLine"/> that require C# 7.
/// </summary>
public partial class SA1522CSharp7UnitTests
{
    /// <summary>
    /// Verifies expression-bodied constructors, finalizers, accessors, and local functions.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    [WorkItem(3390, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3390")]
    public async Task TestExpressionBodiedMembersAddedInCSharp7Async()
    {
        var testCode = /* lang=c#-test */ """
            internal class C
            {
                private int value;

                internal C(int value) [|=>|]
                    this.value = value;

                ~C() [|=>|]
                    System.GC.KeepAlive(this);

                internal int Property
                {
                    get [|=>|]
                        this.value;

                    set [|=>|]
                        this.value = value;
                }

                internal int M()
                {
                    int Local() [|=>|]
                        1;

                    int Allowed()
                        => 2;

                    return Local() + Allowed();
                }
            }
            """;
        var fixedCode = /* lang=c#-test */ """
            internal class C
            {
                private int value;

                internal C(int value) => this.value = value;

                ~C() => System.GC.KeepAlive(this);

                internal int Property
                {
                    get => this.value;

                    set => this.value = value;
                }

                internal int M()
                {
                    int Local() => 1;

                    int Allowed()
                        => 2;

                    return Local() + Allowed();
                }
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = testCode,
            FixedCode = fixedCode,
        }.RunAsync().ConfigureAwait(false);
    }
}
