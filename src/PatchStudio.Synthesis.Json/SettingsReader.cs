// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Json;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using PatchStudio.Synthesis.Settings;

namespace PatchStudio.Synthesis.Json;

/// <summary>A patcher's settings through Newtonsoft.Json, set up as Synthesis sets it up.</summary>
public sealed class SettingsReader : ISettingsReader
{
    private readonly JsonSerializerSettings _settings = Settings();

    public object Read(Type type, string? json)
    {
        try
        {
            return (string.IsNullOrWhiteSpace(json) ? null : JsonConvert.DeserializeObject(json, type, _settings)) ?? Activator.CreateInstance(type)!;
        }
        // Mutagen's converters throw the last three for text that is no FormKey or plugin
        catch (Exception bad) when (bad is JsonException or ArgumentException or FormatException or OverflowException)
        {
            throw new SettingsFormatException(bad.Message, bad);
        }
    }

    public string Write(object settings) => JsonConvert.SerializeObject(settings, Formatting.Indented, _settings);

    public SettingType Describe(Type type) => new SettingTypes(JsonSerializer.Create(_settings), Write).Of(type);

    private static JsonSerializerSettings Settings()
    {
        // without Replace, a list's defaults are read again after every save
        var settings = new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace };
        settings.Converters.Add(new LinkConverter());
        settings.AddMutagenConverters();
        settings.Converters.Add(new StringEnumConverter());
        return settings;
    }
}
