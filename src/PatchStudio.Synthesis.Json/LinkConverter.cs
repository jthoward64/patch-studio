// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Json;
using Mutagen.Bethesda.Plugins;
using Newtonsoft.Json;

namespace PatchStudio.Synthesis.Json;

/// <summary>Links through Mutagen's own converter, which cannot read all it writes: the type several record types share, and no link at all for one
/// that names its own type.</summary>
internal sealed class LinkConverter : JsonConverter
{
    private readonly FormKeyJsonConverter _mutagen = new();

    public override bool CanConvert(Type objectType) => objectType != typeof(FormKey) && objectType != typeof(FormKey?) && _mutagen.CanConvert(objectType);

    public override object? ReadJson(JsonReader reader, Type objectType, object? existingValue, JsonSerializer serializer) =>
        reader.Value is null && !objectType.IsGenericType ? null : _mutagen.ReadJson(reader, objectType, existingValue, serializer);

    public override void WriteJson(JsonWriter writer, object? value, JsonSerializer serializer)
    {
        if (value is IFormLinkGetter link && value.GetType().IsGenericType)
        {
            writer.WriteValue(link.FormKey.ToString());
        }
        else
        {
            _mutagen.WriteJson(writer, value, serializer);
        }
    }
}
