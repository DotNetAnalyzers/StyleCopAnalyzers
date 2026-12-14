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
        StyleCop.Analyzers.SpacingRules.SA1017ClosingAttributeBracketsMustBeSpacedCorrectly,
        StyleCop.Analyzers.SpacingRules.TokenSpacingCodeFixProvider>;

    /// <summary>
    /// Unit tests for <see cref="SA1017ClosingAttributeBracketsMustBeSpacedCorrectly"/>.
    /// </summary>
    public class SA1017UnitTests
    {
        /// <summary>
        /// Verifies that an attribute closing bracket is not the first token on a line.
        /// </summary>
        /// <param name="lineEnding">The line ending to use in the test code.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Theory]
        [MemberData(nameof(CommonData.EndOfLineSequences), MemberType = typeof(CommonData))]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestClosingBracketAtStartOfLineAsync(string lineEnding)
        {
            var testCode = """
                [System.Obsolete
                    {|#0:]|}
                class C { }

                """.ReplaceLineEndings(lineEnding);
            var fixedCode = """
                [System.Obsolete]
                class C { }

                """.ReplaceLineEndings(lineEnding);

            await VerifyCSharpFixAsync(testCode, Diagnostic().WithLocation(0), fixedCode).ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies bracket placement, including brackets on a separate line.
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

[System.Obsolete
{|#0:]|}
class ClassName2
{
}

[System.Obsolete
 {|#1:]|}
class ClassName3
{
}

[System.Obsolete /*comment*/]
class ClassNam4
{
}

class ClassName5<[MyAttribute] T>
{
}

class ClassName6<[MyAttribute
{|#2:]|} T>
{
    [return: MyAttribute]
    int MethodName([MyAttribute] int x) { return 0; }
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
        /// Verifies that a comment between an attribute and its closing bracket is preserved.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestClosingBracketWithCommentAsync()
        {
            var testCode = """
                [System.Obsolete // Keep this comment
                    {|#0:]|}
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
        /// Verifies that a multiline comment before a closing bracket is preserved.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestClosingBracketWithMultilineCommentAsync()
        {
            var testCode = """
                [System.Obsolete /* comment
                */{|#0:]|}
                class C { }

                [System.Obsolete /* comment */]
                class D { }

                [System.Obsolete, System.Serializable /* comment
                */]
                class E { }

                """;
            var test = new CSharpTest { TestCode = testCode, FixedCode = testCode };
            test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithMessage("Closing attribute brackets should not be preceded by a space"));
            test.FixedState.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0).WithMessage("Closing attribute brackets should not be preceded by a space"));
            await test.RunAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies fix all leaves a bracket after a multiline comment unchanged.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestFixAllWithMultilineCommentAsync()
        {
            var testCode = """
                [System.Obsolete
                    {|#0:]|}
                class C { }

                [System.Obsolete /* comment
                */{|#1:]|}
                class D { }

                """;
            var fixedCode = """
                [System.Obsolete]
                class C { }

                [System.Obsolete /* comment
                */{|#1:]|}
                class D { }

                """;
            var test = new CSharpTest { TestCode = testCode, FixedCode = fixedCode };
            test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(0));
            test.ExpectedDiagnostics.Add(Diagnostic().WithLocation(1));
            test.FixedState.ExpectedDiagnostics.Add(Diagnostic().WithLocation(1));
            await test.RunAsync().ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies that directives between an attribute and its closing bracket are preserved.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(810, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/810")]
        public async Task TestClosingBracketWithDirectivesAsync()
        {
            var testCode = """
                [System.Obsolete
                #if true
                #endif
                {|#0:]|}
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
                [System.Obsolete
                    {|#0:]|}
                class C { }

                [System.Obsolete // Keep
                    {|#1:]|}
                class D { }

                """;
            var fixedCode = """
                [System.Obsolete]
                class C { }

                [System.Obsolete // Keep
                    {|#1:]|}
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
[System.Obsolete {|#0:]|}
class ClassName
{
}

[System.Obsolete  {|#1:]|}
class ClassName2
{
}

[System.Obsolete /*comment*/ {|#2:]|}
class ClassNam3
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

[System.Obsolete /*comment*/]
class ClassNam3
{
}
".ReplaceLineEndings(lineEnding);

            DiagnosticResult[] expected =
            {
                Diagnostic().WithLocation(0).WithMessage("Closing attribute brackets should not be preceded by a space"),
                Diagnostic().WithLocation(1).WithMessage("Closing attribute brackets should not be preceded by a space"),
                Diagnostic().WithLocation(2).WithMessage("Closing attribute brackets should not be preceded by a space"),
            };

            await VerifyCSharpFixAsync(testCode, expected, fixedCode).ConfigureAwait(false);
        }

        [Fact]
        public async Task TestMissingBracketTokenAsync()
        {
            var testCode = @"
class ClassName
{
    void MethodName()
    {
        int[] x = new int[3;
    }
}
";

            DiagnosticResult[] expected =
            {
                DiagnosticResult.CompilerError("CS0443").WithLocation(6, 28).WithMessage("Syntax error; value expected"),
                DiagnosticResult.CompilerError("CS1003").WithLocation(6, 28).WithMessage("Syntax error, ',' expected"),
                DiagnosticResult.CompilerError("CS1003").WithLocation(6, 28).WithMessage("Syntax error, ']' expected"),
            };

            await VerifyCSharpDiagnosticAsync(testCode, expected).ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies spacing between parameter attributes and parameter types or modifiers.
        /// </summary>
        /// <param name="parameter">The parameter declaration following the attribute.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Theory]
        [InlineData("int value")]
        [InlineData("ref int value")]
        [InlineData("out int value")]
        [InlineData("params int[] values")]
        [InlineData("this string value")]
        [WorkItem(3118, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3118")]
        public async Task TestMissingSpaceAfterParameterAttributeAsync(string parameter)
        {
            var testCode = $$"""
                static class TestClass
                {
                    static void Method([My{|#0:]|}{{parameter}})
                    {
                        throw new System.NotImplementedException();
                    }
                }

                class MyAttribute : System.Attribute { }

                """;
            var fixedCode = $$"""
                static class TestClass
                {
                    static void Method([My] {{parameter}})
                    {
                        throw new System.NotImplementedException();
                    }
                }

                class MyAttribute : System.Attribute { }

                """;

            await VerifyCSharpFixAsync(testCode, Diagnostic().WithLocation(0).WithMessage("Closing attribute brackets should be followed by a space"), fixedCode).ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies spacing after attributes in different parameter declarations.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(3118, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3118")]
        public async Task TestMissingSpaceAfterAttributesInParameterDeclarationsAsync()
        {
            var testCode = """
                delegate void Callback([My{|#0:]|}int value);

                class TestClass<[My{|#1:]|}T>
                {
                    TestClass([My{|#2:]|}int value) { }

                    int this[[My{|#3:]|}int index] => 0;

                    void Method<[My{|#4:]|}U>([My][My{|#5:]|}int value) { }

                    void MultilineAttribute([My
                    {|#6:]|}int value) { }

                    void Comment([My{|#7:]|}/* keep */int value) { }

                    void BothSides([My {|#8:]|}int value) { }
                }

                [System.AttributeUsage(System.AttributeTargets.All, AllowMultiple = true)]
                class MyAttribute : System.Attribute { }

                """;
            var fixedCode = """
                delegate void Callback([My] int value);

                class TestClass<[My] T>
                {
                    TestClass([My] int value) { }

                    int this[[My] int index] => 0;

                    void Method<[My] U>([My][My] int value) { }

                    void MultilineAttribute([My] int value) { }

                    void Comment([My] /* keep */int value) { }

                    void BothSides([My] int value) { }
                }

                [System.AttributeUsage(System.AttributeTargets.All, AllowMultiple = true)]
                class MyAttribute : System.Attribute { }

                """;

            DiagnosticResult[] expected =
            {
                Diagnostic().WithLocation(0).WithMessage("Closing attribute brackets should be followed by a space"),
                Diagnostic().WithLocation(1).WithMessage("Closing attribute brackets should be followed by a space"),
                Diagnostic().WithLocation(2).WithMessage("Closing attribute brackets should be followed by a space"),
                Diagnostic().WithLocation(3).WithMessage("Closing attribute brackets should be followed by a space"),
                Diagnostic().WithLocation(4).WithMessage("Closing attribute brackets should be followed by a space"),
                Diagnostic().WithLocation(5).WithMessage("Closing attribute brackets should be followed by a space"),
                Diagnostic().WithLocation(6).WithMessage("Closing attribute brackets should be followed by a space"),
                Diagnostic().WithLocation(6).WithMessage("Closing attribute brackets should not be preceded by a space"),
                Diagnostic().WithLocation(7).WithMessage("Closing attribute brackets should be followed by a space"),
                Diagnostic().WithLocation(8).WithMessage("Closing attribute brackets should be followed by a space"),
                Diagnostic().WithLocation(8).WithMessage("Closing attribute brackets should not be preceded by a space"),
            };

            await VerifyCSharpFixAsync(testCode, expected, fixedCode).ConfigureAwait(false);
        }

        /// <summary>
        /// Verifies that attribute spacing preserves line breaks and adjacent attribute lists.
        /// </summary>
        /// <returns>A <see cref="Task"/> representing the asynchronous unit test.</returns>
        [Fact]
        [WorkItem(3118, "https://github.com/DotNetAnalyzers/StyleCopAnalyzers/issues/3118")]
        public async Task TestValidSpacingAfterParameterAttributesAsync()
        {
            var testCode = """
                [My]class TestClass<[My] T>
                {
                    void Method([My] int value) { }

                    void Multiple([My][My] int value) { }

                    void Multiline(
                        [My]
                        int value) { }

                    void Comment([My] /* keep */int value) { }

                    void MultilineComment([My]/* keep
                        */int value) { }
                }

                [System.AttributeUsage(System.AttributeTargets.All, AllowMultiple = true)]
                class MyAttribute : System.Attribute { }

                """;

            await VerifyCSharpDiagnosticAsync(testCode, DiagnosticResult.EmptyDiagnosticResults).ConfigureAwait(false);
        }
    }
}
