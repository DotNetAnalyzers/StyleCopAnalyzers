// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test.CSharp7.ReadabilityRules;

using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using StyleCop.Analyzers.Test.ReadabilityRules;
using Xunit;
using static StyleCop.Analyzers.Test.Verifiers.StyleCopCodeFixVerifier<
    StyleCop.Analyzers.ReadabilityRules.SA1146DoNotCompareBooleanExpressionsWithTrue,
    StyleCop.Analyzers.ReadabilityRules.SA1146CodeFixProvider>;

public partial class SA1146CSharp7UnitTests : SA1146UnitTests
{
    [Fact]
    public async Task TestImplicitInArgumentPreservesValueAsync()
    {
        var testCode = """
            class C
            {
                bool M(in bool first, bool second) => first;
                bool ByValue(bool first, bool second) => first;
                void Test(bool a)
                {
                    M({|#0:a == true|}, a = false);
                    M(({|#1:true == a|}), a = false);
                    M(second: a = false, first: {|#2:a is true|});
                    ByValue({|#3:a == true|}, a = false);
                    M({|#4:a != true|}, a = false);
                }
            }
            """;
        var fixedCode = """
            class C
            {
                bool M(in bool first, bool second) => first;
                bool ByValue(bool first, bool second) => first;
                void Test(bool a)
                {
                    M((bool)a, a = false);
                    M(((bool)a), a = false);
                    M(second: a = false, first: (bool)a);
                    ByValue(a, a = false);
                    M(!a, a = false);
                }
            }
            """;
        await VerifyCSharpFixAsync(LanguageVersion.CSharp7_2, testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1), Diagnostic().WithLocation(2), Diagnostic().WithLocation(3), Diagnostic().WithLocation(4) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestImplicitInConstructorAndIndexerArgumentsAsync()
    {
        var testCode = """
            class C
            {
                public C(in bool first, bool second) { }
                bool this[in bool first, bool second] => first;
                void Test(bool a)
                {
                    var c = new C({|#0:a == true|}, a = false);
                    var b = this[{|#1:a == true|}, a = false];
                }
            }
            """;
        var fixedCode = """
            class C
            {
                public C(in bool first, bool second) { }
                bool this[in bool first, bool second] => first;
                void Test(bool a)
                {
                    var c = new C((bool)a, a = false);
                    var b = this[(bool)a, a = false];
                }
            }
            """;
        await VerifyCSharpFixAsync(LanguageVersion.CSharp7_2, testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestMemberAccessReceiversPreserveValueAsync()
    {
        var testCode = """
            static class Extensions
            {
                public static bool Extension(this in bool first, bool second) => first;
            }
            class C
            {
                void Test(bool a)
                {
                    var instance = ({|#0:a == true|}).Equals(a = false);
                    var extension = ({|#1:a == true|}).Extension(a = false);
                }
            }
            """;
        var fixedCode = """
            static class Extensions
            {
                public static bool Extension(this in bool first, bool second) => first;
            }
            class C
            {
                void Test(bool a)
                {
                    var instance = ((bool)a).Equals(a = false);
                    var extension = ((bool)a).Extension(a = false);
                }
            }
            """;
        await VerifyCSharpFixAsync(LanguageVersion.CSharp7_2, testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestCollectionInitializerInArgumentPreservesValueAsync()
    {
        var testCode = """
            using System.Collections;
            class C : IEnumerable
            {
                public void Add(in bool first, bool second) { }
                public void Add(in bool first) { }
                public void Add(bool first, int second) { }
                public IEnumerator GetEnumerator() => null;
                void Test(bool a)
                {
                    var c = new C { { {|#0:a == true|}, a = false } };
                    var d = new C { {|#1:a == true|} };
                    var e = new C { { {|#2:a == true|}, 1 } };
                }
            }
            """;
        var fixedCode = """
            using System.Collections;
            class C : IEnumerable
            {
                public void Add(in bool first, bool second) { }
                public void Add(in bool first) { }
                public void Add(bool first, int second) { }
                public IEnumerator GetEnumerator() => null;
                void Test(bool a)
                {
                    var c = new C { { (bool)a, a = false } };
                    var d = new C { (bool)a };
                    var e = new C { { a, 1 } };
                }
            }
            """;
        await VerifyCSharpFixAsync(LanguageVersion.CSharp7_2, testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1), Diagnostic().WithLocation(2) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestDefaultLiteralAsync()
    {
        var testCode = """
            class C
            {
                void M()
                {
                    var a = {|#0:default == true|};
                    var b = {|#1:default != true|};
                    var c = {|#2:true == default|};
                }
            }
            """;
        var fixedCode = """
            class C
            {
                void M()
                {
                    var a = default(bool);
                    var b = !default(bool);
                    var c = default(bool);
                }
            }
            """;
        await VerifyCSharpFixAsync(LanguageVersion.CSharp7_1, testCode, new[] { Diagnostic().WithLocation(0), Diagnostic().WithLocation(1), Diagnostic().WithLocation(2) }, fixedCode).ConfigureAwait(false);
    }

    [Fact]
    public async Task TestIsTrueAsync()
    {
        var testCode = """
            class C
            {
                bool M(bool value, bool? nullable, object other)
                {
                    return {|#0:value is true|} || nullable is true || other is true || value is false;
                }
            }
            """;
        var fixedCode = """
            class C
            {
                bool M(bool value, bool? nullable, object other)
                {
                    return value || nullable is true || other is true || value is false;
                }
            }
            """;
        await VerifyCSharpFixAsync(testCode, Diagnostic().WithLocation(0), fixedCode).ConfigureAwait(false);
    }
}
