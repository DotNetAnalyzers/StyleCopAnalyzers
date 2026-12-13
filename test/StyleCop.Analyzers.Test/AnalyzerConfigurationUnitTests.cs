// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Test
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.CodeFixes;
    using Microsoft.CodeAnalysis.CSharp;
    using Microsoft.CodeAnalysis.Diagnostics;
    using Microsoft.CodeAnalysis.Testing;
    using StyleCop.Analyzers.Test.Helpers;
    using Xunit;

    public class AnalyzerConfigurationUnitTests
    {
        public static IEnumerable<object[]> AllAnalyzers
        {
            get
            {
                foreach (var type in typeof(AnalyzerCategory).Assembly.DefinedTypes)
                {
                    if (type.GetCustomAttributes(typeof(DiagnosticAnalyzerAttribute), true).Any())
                    {
                        yield return new object[] { type };
                    }
                }
            }
        }

        [Theory]
        [MemberData(nameof(AllAnalyzers))]
        public async Task TestEmptySourceAsync(Type analyzerType)
        {
            await new CSharpTest(analyzerType)
            {
                TestCode = string.Empty,
            }.RunAsync(TestContext.Current.CancellationToken).ConfigureAwait(false);
        }

        [Theory]
        [MemberData(nameof(AllAnalyzers))]
        public void TestHelpLink(Type analyzerType)
        {
            var analyzer = Assert.IsAssignableFrom<DiagnosticAnalyzer>(Activator.CreateInstance(analyzerType));
            foreach (var diagnostic in analyzer.SupportedDiagnostics)
            {
                if (diagnostic.DefaultSeverity == DiagnosticSeverity.Hidden && diagnostic.CustomTags.Contains(WellKnownDiagnosticTags.NotConfigurable))
                {
                    // This diagnostic will never appear in the UI
                    continue;
                }

                string expected = diagnostic.Id == "SA1146"
                    ? "https://dotnetanalyzers.github.io/StyleCopAnalyzers/ReadabilityRules.html#sa1146-do-not-compare-boolean-expressions-with-true"
                    : HelpLinkHelper.GetHelpLink(diagnostic.Id);
                Assert.Equal(expected, diagnostic.HelpLinkUri);
            }
        }

        private class CSharpTest : CodeFixTest<DefaultVerifier>
        {
            private readonly Type analyzerType;

            public CSharpTest(Type analyzerType)
            {
                this.analyzerType = analyzerType;
            }

            public override string Language => LanguageNames.CSharp;

            public override Type SyntaxKindType => typeof(SyntaxKind);

            protected override string DefaultFileExt => "cs";

            protected override CompilationOptions CreateCompilationOptions()
                => new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true);

            protected override ParseOptions CreateParseOptions()
                => new CSharpParseOptions(LanguageVersion.CSharp6);

            protected override IEnumerable<CodeFixProvider> GetCodeFixProviders()
                => new CodeFixProvider[0];

            protected override IEnumerable<DiagnosticAnalyzer> GetDiagnosticAnalyzers()
                => new[] { Assert.IsAssignableFrom<DiagnosticAnalyzer>(Activator.CreateInstance(this.analyzerType)) };
        }
    }
}
