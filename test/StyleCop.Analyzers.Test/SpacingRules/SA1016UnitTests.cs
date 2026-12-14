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
        /// <param name="lineEnding">The line ending to use in the test code.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Theory]
        [MemberData(nameof(CommonData.EndOfLineSequences), MemberType = typeof(CommonData))]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestOpeningBracketAtEndOfLineAsync(string lineEnding)
        {
            var testCode = """
                {|#0:[|}
                    System.Obsolete]
                class C { }

                """.ReplaceLineEndings(lineEnding);
            var fixedCode = """
                [System.Obsolete]
                class C { }

                """.ReplaceLineEndings(lineEnding);

            await VerifyCSharpFixAsync(testCode, Diagnostic().WithLocation(0), fixedCode).ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies bracket placement, including brackets followed by comments.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task TestBracketPlacementAsync()
        {
            var testCode = @"
[System.Obsolete]
class ClassName
{
}

{|#0:[|}
System.Obsolete]
class ClassName2
{
}

{|#1:[|} // Comment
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

class ClassName6<{|#2:[|}
    MyAttribute] T>
{
    [return: MyAttribute]
    int [ ] MethodName([MyAttribute] int x) { return new int [ 3 ]; }
}

[System.AttributeUsage(System.AttributeTargets.All)]
sealed class MyAttribute : System.Attribute { }
";

            DiagnosticResult[] expected =
            {
                Diagnostic().WithLocation(0),
                Diagnostic().WithLocation(1),
                Diagnostic().WithLocation(2),
            };

            await VerifyCSharpDiagnosticAsync(testCode, expected).ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies that a comment between an opening bracket and its attribute is preserved.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestOpeningBracketWithCommentAsync()
        {
            var testCode = """
                {|#0:[|} // Keep this comment
                    System.Obsolete]
                class C { }

                """;

            var test = new CSharpTest
            {
                TestCode = testCode,
                FixedCode = testCode,
            };
            test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0));
            test.FixedState.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0));
            await test.RunAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies that directives between an opening bracket and its attribute are preserved.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestOpeningBracketWithDirectivesAsync()
        {
            var testCode = """
                {|#0:[|}
                #if true
                System.Obsolete
                #endif
                ]
                class C { }

                """;
            var test = new CSharpTest
            {
                TestCode = testCode,
                FixedCode = testCode,
            };
            test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0));
            test.FixedState.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0));
            await test.RunAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies fix all leaves comment-separated brackets unchanged.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestFixAllWithCommentAsync()
        {
            var testCode = """
                {|#0:[|}
                    System.Obsolete]
                class C { }

                {|#1:[|} // Keep
                    System.Obsolete]
                class D { }

                """;
            var fixedCode = """
                [System.Obsolete]
                class C { }

                {|#1:[|} // Keep
                    System.Obsolete]
                class D { }

                """;
            var test = new CSharpTest { TestCode = testCode, FixedCode = fixedCode };
            test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0));
            test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(1));
            test.FixedState.ExpectedDiagnostics.Add(Diagnostic().WithLocation(1));
            await test.RunAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies that multiline attribute arguments are permitted.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task TestMultilineAttributeArgumentsAsync()
        {
            var testCode = """
                [System.Obsolete(
                    "message")]
                class C { }

                """;

            await VerifyCSharpDiagnosticAsync(testCode, DiagnosticResult.EmptyDiagnosticResults).ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies that attribute lists with multiple attributes may span multiple lines.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        public async Task TestMultilineAttributeListWithMultipleAttributesAsync()
        {
            var testCode = """
                [First, Second]
                [
                    Third,
                    Fourth
                ]
                class C { }

                class FirstAttribute : System.Attribute { }
                class SecondAttribute : System.Attribute { }
                class ThirdAttribute : System.Attribute { }
                class FourthAttribute : System.Attribute { }

                """;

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
