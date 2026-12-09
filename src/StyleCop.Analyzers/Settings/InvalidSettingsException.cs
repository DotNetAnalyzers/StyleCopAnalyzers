// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace StyleCop.Analyzers
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    using System;

    /// <summary>
    /// Exception thrown when an invalid settings have been encountered.
    /// </summary>
    internal class InvalidSettingsException : Exception
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="InvalidSettingsException"/> class.
        /// </summary>
        /// <param name="message">The exception message.</param>
        internal InvalidSettingsException(string message)
            : base(message)
        {
        }
    }
}
