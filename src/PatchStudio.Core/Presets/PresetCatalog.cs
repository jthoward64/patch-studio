// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using System.Text.Json.Serialization;

namespace PatchStudio.Core.Presets;

/// <summary>Answers to facts about outfits kept under a name, written to every vocabulary installed through its patcher's facts.</summary>
/// <param name="Id">Names it in the app's text for one that ships; its name for one the user made.</param>
/// <param name="Settings">The state each fact it says is, by fact ID; facts it leaves out are left alone.</param>
public sealed record Preset(string Id, IReadOnlyDictionary<string, string> Settings);

/// <summary>The presets that ship.</summary>
public sealed record PresetCatalog(IReadOnlyList<Preset> Presets)
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    private static readonly Lazy<PresetCatalog> LoadedShipped = new(() =>
    {
        using var stream = typeof(PresetCatalog).Assembly.GetManifestResourceStream("PatchStudio.Core.Presets.presets.json")!;
        return JsonSerializer.Deserialize<PresetCatalog>(stream, Options)!;
    });

    /// <summary>The presets that ship with the app.</summary>
    public static PresetCatalog Shipped => LoadedShipped.Value;
}
