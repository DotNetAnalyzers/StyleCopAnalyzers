// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.LayoutRules;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.Testing;
using Xunit;
using Verify = StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.LayoutRules.SA1521AttributesMustNotBeFollowedByBlankLine,
    StyleCop.Analyzers.LayoutRules.SA1521CodeFixProvider>;

/// <summary>
/// Unit tests for the SA1521 analyzer and code fix.
/// </summary>
public class SA1521UnitTests
{
    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public async Task TestBlankLinesAfterAttributeListsAsync(string newline)
    {
        var source = /* lang=c#-test */ """
            [System.Obsolete]
            [|
            |]class C
            {
                [System.Obsolete] // Keep this comment.
            [|
            <spaces>
            |]    [System.CLSCompliant(false)]
            [|
            |]    public void M()
                {
                }
            }
            """;
        var fixedSource = /* lang=c#-test */ """
            [System.Obsolete]
            class C
            {
                [System.Obsolete] // Keep this comment.
                [System.CLSCompliant(false)]
                public void M()
                {
                }
            }
            """;

        var test = new Verify.CSharpTest
        {
            TestCode = source.Replace("<spaces>", " \t").Replace("\r\n", "\n").Replace("\n", newline),
            FixedCode = fixedSource.Replace("\r\n", "\n").Replace("\n", newline),
        };

        await test.RunAsync().ConfigureAwait(false);
    }

    [Fact]
    public async Task TestBlankLineBeforeInlineBlockCommentAsync()
    {
        const string source = /* lang=c#-test */ """
            [System.Obsolete]
            [|
            |]/* explanation */ class C { }
            """;
        const string fixedSource = /* lang=c#-test */ """
            [System.Obsolete]
            /* explanation */ class C { }
            """;

        var test = new Verify.CSharpTest
        {
            TestCode = source,
            FixedCode = fixedSource,
        };

        await test.RunAsync().ConfigureAwait(false);
    }

    [Fact]
    public async Task TestNoDiagnosticForAdjacentListsOrOtherDeclarationsAsync()
    {
        const string source = /* lang=c#-test */ """
            [assembly: System.CLSCompliant(true)]

            [System.Obsolete]
            [System.Serializable]
            public class C
            {
                [System.Obsolete] public int Field;

                public void M([System.Runtime.InteropServices.In]

                    int x)
                {
                }
            }
            """;

        await Verify.VerifyCSharpDiagnosticAsync(source, DiagnosticResult.EmptyDiagnosticResults).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestNoDiagnosticAcrossCommentsOrDirectivesAsync()
    {
        const string source = /* lang=c#-test */ """
            #if true
            [System.Obsolete]

            #endif
            class C
            {
                [System.Obsolete]

                // This comment is separated from the attribute.
                private int field;

                [System.Obsolete]

                /* This comment is also on its own line. */
                private int otherField;
            }
            """;

        await Verify.VerifyCSharpDiagnosticAsync(source, DiagnosticResult.EmptyDiagnosticResults).ConfigureAwait(false);
    }
}
