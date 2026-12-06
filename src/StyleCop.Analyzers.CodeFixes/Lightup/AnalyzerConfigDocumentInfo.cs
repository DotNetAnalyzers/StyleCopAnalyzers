// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Lightup
{
    using Microsoft.CodeAnalysis;
    using Microsoft.CodeAnalysis.Text;

    /// <summary>
    /// Describes an analyzer config document (<strong>.editorconfig</strong> or <strong>.globalconfig</strong>) of a
    /// project.
    /// </summary>
    /// <param name="id">The <see cref="DocumentId"/> of the analyzer config document.</param>
    /// <param name="name">The name of the analyzer config document.</param>
    /// <param name="filePath">The file path of the analyzer config document, or null if it does not have a file path.</param>
    /// <param name="text">The <see cref="SourceText"/> of the analyzer config document.</param>
    internal readonly struct AnalyzerConfigDocumentInfo(DocumentId id, string name, string? filePath, SourceText text)
    {
        public DocumentId Id { get; } = id;

        public string Name { get; } = name;

        public string? FilePath { get; } = filePath;

        public SourceText Text { get; } = text;
    }
}
