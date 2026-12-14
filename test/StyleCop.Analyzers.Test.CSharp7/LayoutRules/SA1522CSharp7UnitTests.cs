// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.CSharp7.LayoutRules;

using System.Threading.Tasks;
using StyleCop.Analyzers.Test.LayoutRules;
using Xunit;
using Verify = StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.LayoutRules.SA1522ArrowMustNotBeTheLastTokenOnALine,
    StyleCop.Analyzers.LayoutRules.SA1522CodeFixProvider>;

/// <summary>
/// Unit tests for <see cref="StyleCop.Analyzers.LayoutRules.SA1522ArrowMustNotBeTheLastTokenOnALine"/> on C# 7 expression-bodied members.
/// </summary>
public partial class SA1522CSharp7UnitTests : SA1522UnitTests
{
    /// <summary>
    /// Verifies constructors, finalizers, accessors, operators, indexers, and local functions.
    /// </summary>
    /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
    [Fact]
    public async Task TestExpressionBodiedMembersAsync()
    {
        var source = /* lang=c#-test */ """
            public class C
            {
                private int value;

                public C(int value) [|=>|]
                    this.value = value;

                ~C()
                    => this.value = 0;

                public int Value
                {
                    get [|=>|]
                        this.value;
                    set
                        => this.value = value;
                }

                public int this[int index]
                {
                    get [|=>|]
                        this.value;
                    set
                        => this.value = value;
                }

                public static C operator +(C left, C right) [|=>|]
                    left;

                public int M()
                {
                    int Local() [|=>|]
                        1;

                    int Local2()
                        => 2;

                    return Local() + Local2();
                }
            }
            """;

        var fixedSource = /* lang=c#-test */ """
            public class C
            {
                private int value;

                public C(int value) => this.value = value;

                ~C()
                    => this.value = 0;

                public int Value
                {
                    get => this.value;
                    set
                        => this.value = value;
                }

                public int this[int index]
                {
                    get => this.value;
                    set
                        => this.value = value;
                }

                public static C operator +(C left, C right) => left;

                public int M()
                {
                    int Local() => 1;

                    int Local2()
                        => 2;

                    return Local() + Local2();
                }
            }
            """;

        await new Verify.CSharpTest
        {
            TestCode = source,
            FixedCode = fixedSource,
        }.RunAsync().ConfigureAwait(false);
    }
}
