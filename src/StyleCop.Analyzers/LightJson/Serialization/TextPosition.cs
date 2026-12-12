// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace LightJson.Serialization
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    /// <summary>
    /// Represents a position within a plain text resource.
    /// </summary>
    internal struct TextPosition
    {
        /// <summary>
        /// The column position, 0-based.
        /// </summary>
        public long Column;

        /// <summary>
        /// The line position, 0-based.
        /// </summary>
        public long Line;
    }
}
