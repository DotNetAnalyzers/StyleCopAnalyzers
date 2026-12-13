// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.SpacingRules
{
    using System.Threading.Tasks;
    using Microsoft.CodeAnalysis.Testing;
    using StyleCop.Analyzers.SpacingRules;
    using StyleCop.Analyzers.Test.Helpers;
    using Xunit;
    using static StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
        StyleCop.Analyzers.SpacingRules.SA1016OpeningAttributeBracketsMustBeSpacedCorrectly,
        StyleCop.Analyzers.SpacingRules.TokenSpacingCodeFixProvider>;

    /// <summary>
    /// Unit tests for <see cref="SA1016OpeningAttributeBracketsMustBeSpacedCorrectly"/>.
    /// </summary>
    public class SA1016UnitTests
    {
        /// <summary>
        /// Verifies that an attribute opening bracket is not the last token on a line.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestOpeningBracketAtEndOfLineAsync()
        {
            var testCode = """
                {|#0:[|}
                    System.Obsolete]
                class C { }

                """;
            var fixedCode = """
                [System.Obsolete]
                class C { }

                """;

            await VerifyCSharpFixAsync(testCode, Diagnostic().WithLocation(0), fixedCode).ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies that the analyzer will properly valid bracket placement.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task TestValidBracketsAsync()
        {
            var testCode = @"
[System.Obsolete]
class ClassName
{
}

[
System.Obsolete]
class ClassName2
{
}

[ // Comment
System.Obsolete]
class ClassName3
{
}

class ClassName4<[MyAttribute] T>
{
}

[/*comment*/System.Obsolete]
class ClassName5
{
}

class ClassName6<[
    MyAttribute] T>
{
    [return: MyAttribute]
    int [ ] MethodName([MyAttribute] int x) { return new int [ 3 ]; }
}

[System.AttributeUsage(System.AttributeTargets.All)]
sealed class MyAttribute : System.Attribute { }
";

            await VerifyCSharpDiagnosticAsync(testCode, DiagnosticResult.EmptyDiagnosticResults).ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies that the analyzer will properly report invalid bracket placements.
        /// </summary>
        /// <param name="lineEnding">The line ending to use in the test code.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Theory]
        [MemberData(nameof(CommonData.EndOfLineSequences), MemberType = typeof(CommonData))]
        public async Task TestInvalidBracketsAsync(string lineEnding)
        {
            var testCode = @"
{|#0:[|} System.Obsolete]
class ClassName
{
}

{|#1:[|}  System.Obsolete]
class ClassName2
{
}

{|#2:[|} /*comment*/ System.Obsolete]
class ClassName3
{
}
".ReplaceLineEndings(lineEnding);
            var fixedCode = @"
[System.Obsolete]
class ClassName
{
}

[System.Obsolete]
class ClassName2
{
}

[/*comment*/ System.Obsolete]
class ClassName3
{
}
".ReplaceLineEndings(lineEnding);

            DiagnosticResult[] expected =
            {
                Diagnostic().WithLocation(0),
                Diagnostic().WithLocation(1),
                Diagnostic().WithLocation(2),
            };

            await VerifyCSharpFixAsync(testCode, expected, fixedCode).ConfigureAwait(false);
        }
    }
}
