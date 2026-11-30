// Copyright (c) Tunnel Vision Laboratories, LLC. All Rights Reserved.
// Licensed under the MIT License. See LICENSE in the project root for license information.

namespace StyleCop.Analyzers.Settings.ObjectModel;

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using LightJson;
using StyleCop.Analyzers.Lightup;

/// <summary>
/// Reads settings from every supported source in precedence order: <strong>stylecop.json</strong>, then the
/// <strong>.editorconfig</strong>/<strong>.globalconfig</strong> keys, in the order given. All settings must be
/// read through this type so that every setting is available from every source.
/// </summary>
/// <param name="json">The <strong>stylecop.json</strong> object, or <see langword="null"/> if there is none.</param>
/// <param name="options">The analyzer config options.</param>
internal readonly struct SettingsReader(JsonObject? json, AnalyzerConfigOptionsWrapper options)
{
    private readonly JsonObject? json = json;
    private readonly AnalyzerConfigOptionsWrapper options = options;

    public bool? GetBoolean(string jsonKey, string editorConfigKey)
    {
        if (this.TryGetJson(jsonKey, out var kvp))
        {
            return kvp.ToBooleanValue();
        }

        return AnalyzerConfigHelper.TryGetBooleanValue(this.options, editorConfigKey);
    }

    public int? GetInt32(string jsonKey, string editorConfigKey)
    {
        if (this.TryGetJson(jsonKey, out var kvp))
        {
            return kvp.ToInt32Value();
        }

        return AnalyzerConfigHelper.TryGetInt32Value(this.options, editorConfigKey);
    }

    public string? GetString(string jsonKey, string editorConfigKey)
    {
        if (this.TryGetJson(jsonKey, out var kvp))
        {
            return kvp.ToStringValue();
        }

        return AnalyzerConfigHelper.TryGetStringValue(this.options, editorConfigKey);
    }

    public string? GetMultiLineString(string jsonKey, string editorConfigKey, string? fallbackEditorConfigKey = null)
    {
        if (this.TryGetJson(jsonKey, out var kvp))
        {
            return kvp.ToStringValue();
        }

        return AnalyzerConfigHelper.TryGetMultiLineStringValue(this.options, editorConfigKey)
            ?? (fallbackEditorConfigKey is null ? null : AnalyzerConfigHelper.TryGetMultiLineStringValue(this.options, fallbackEditorConfigKey));
    }

    public T? GetEnum<T>(string jsonKey, string editorConfigKey)
        where T : struct, Enum
    {
        if (this.TryGetJson(jsonKey, out var kvp))
        {
            return kvp.ToEnumValue<T>();
        }

        return AnalyzerConfigHelper.TryGetEnumValue<T>(this.options, editorConfigKey);
    }

    public T? GetEnum<T>(string jsonKey, string editorConfigKey, string fallbackEditorConfigKey, Func<string, T?> fromFallback)
        where T : struct, Enum
    {
        var result = this.GetEnum<T>(jsonKey, editorConfigKey);
        if (result is not null)
        {
            return result;
        }

        var fallback = AnalyzerConfigHelper.TryGetStringValueAndNotification(this.options, fallbackEditorConfigKey);
        return fallback is { } pair ? fromFallback(pair.Key) : null;
    }

    public T? GetMapped<T>(string jsonKey, Func<KeyValuePair<string, JsonValue>, T> fromJson, string editorConfigKey, Func<string, T?> fromEditorConfig)
        where T : struct
    {
        if (this.TryGetJson(jsonKey, out var kvp))
        {
            return fromJson(kvp);
        }

        var value = AnalyzerConfigHelper.TryGetStringValue(this.options, editorConfigKey);
        return value is null ? null : fromEditorConfig(value);
    }

    public ImmutableArray<T>? GetEnumList<T>(string jsonKey, string editorConfigKey)
        where T : struct, Enum
    {
        if (this.TryGetJson(jsonKey, out var kvp))
        {
            kvp.AssertIsArray();
            var builder = ImmutableArray.CreateBuilder<T>();
            foreach (var value in kvp.Value.AsJsonArray!)
            {
                builder.Add(value.ToEnumValue<T>(jsonKey));
            }

            return builder.ToImmutable();
        }

        return AnalyzerConfigHelper.TryGetEnumListValue<T>(this.options, editorConfigKey);
    }

    public ImmutableArray<string>? GetStringList(string jsonKey, string editorConfigKey, Func<string, bool>? filter = null, bool emptyValueIsEmptyList = false)
    {
        ImmutableArray<string> result;
        if (this.TryGetJson(jsonKey, out var kvp))
        {
            kvp.AssertIsArray();
            var builder = ImmutableArray.CreateBuilder<string>();
            foreach (var value in kvp.Value.AsJsonArray!)
            {
                builder.Add(value.ToStringValue(jsonKey));
            }

            result = builder.ToImmutable();
        }
        else if (AnalyzerConfigHelper.TryGetStringListValue(this.options, editorConfigKey) is { } list)
        {
            result = emptyValueIsEmptyList && list.Length == 1 && list[0].Length == 0 ? ImmutableArray<string>.Empty : list;
        }
        else
        {
            return null;
        }

        if (filter is null)
        {
            return result;
        }

        var filtered = ImmutableArray.CreateBuilder<string>();
        foreach (var item in result)
        {
            if (filter(item))
            {
                filtered.Add(item);
            }
        }

        return filtered.ToImmutable();
    }

    /// <summary>
    /// Reads a set of named values from a <strong>stylecop.json</strong> object.
    /// </summary>
    /// <param name="jsonKey">The key in the <strong>stylecop.json</strong> section.</param>
    /// <param name="isValidName">Determines whether a name is accepted; other names are skipped.</param>
    /// <returns>The named values, or <see langword="null"/> if <strong>stylecop.json</strong> doesn't provide them.</returns>
    public ImmutableDictionary<string, string>? GetJsonStringMap(string jsonKey, Func<string, bool> isValidName)
    {
        if (!this.TryGetJson(jsonKey, out var kvp))
        {
            return null;
        }

        kvp.AssertIsObject();
        var map = ImmutableDictionary.CreateBuilder<string, string>();
        foreach (var child in kvp.Value.AsJsonObject!)
        {
            if (isValidName(child.Key))
            {
                map.Add(child.Key, child.ToStringValue());
            }
        }

        return map.ToImmutable();
    }

    /// <summary>
    /// Reads a set of named values from <strong>.editorconfig</strong> keys of the form
    /// <c>&lt;prefix&gt;&lt;name&gt;</c>. Enumerating the keys is comparatively expensive, so call this only when
    /// the values are needed. Names are matched case-insensitively because EditorConfig lowercases keys.
    /// </summary>
    /// <param name="editorConfigPrefix">The <strong>.editorconfig</strong> key prefix, including the trailing dot.</param>
    /// <param name="isValidName">Determines whether a name is accepted; other names are skipped.</param>
    /// <returns>The named values, or <see langword="null"/> if there are none.</returns>
    public ImmutableDictionary<string, string>? GetEditorConfigStringMap(string editorConfigPrefix, Func<string, bool> isValidName)
    {
        ImmutableDictionary<string, string>.Builder? map = null;
        foreach (var key in this.options.GetKeys())
        {
            if (!key.StartsWith(editorConfigPrefix, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var name = key.Substring(editorConfigPrefix.Length);
            var value = AnalyzerConfigHelper.TryGetMultiLineStringValue(this.options, key);
            if (value is not null && isValidName(name))
            {
                map ??= ImmutableDictionary.CreateBuilder<string, string>(StringComparer.OrdinalIgnoreCase);
                map[name] = value;
            }
        }

        return map?.ToImmutable();
    }

    private bool TryGetJson(string jsonKey, out KeyValuePair<string, JsonValue> kvp)
    {
        if (this.json is not null && this.json.ContainsKey(jsonKey))
        {
            kvp = new KeyValuePair<string, JsonValue>(jsonKey, this.json[jsonKey]);
            return true;
        }

        kvp = default;
        return false;
    }
}
