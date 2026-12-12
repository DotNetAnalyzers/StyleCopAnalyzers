// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

#pragma warning disable IDE0130 // Namespace does not match folder structure
namespace StyleCop.Analyzers
#pragma warning restore IDE0130 // Namespace does not match folder structure
{
    using LightJson.Serialization;
    using StyleCop.Analyzers.Settings.ObjectModel;

    /// <summary>
    /// Defines the behavior of various <see cref="SettingsHelper"/> methods in the event of a deserialization error.
    /// </summary>
    internal enum DeserializationFailureBehavior
    {
        /// <summary>
        /// When deserialization fails, return a default <see cref="StyleCopSettings"/> instance.
        /// </summary>
        ReturnDefaultSettings,

        /// <summary>
        /// When deserialization fails, throw a <see cref="JsonParseException"/> or
        /// <see cref="InvalidSettingsException"/> containing details about the error.
        /// </summary>
        ThrowException,
    }
}
