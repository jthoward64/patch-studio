// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using System.Text.Json.Serialization;

namespace PatchStudio.Core.Presets;

/// <summary>A part of an outfit a preset can set, such as its top, in whichever vocabularies are installed.</summary>
/// <param name="Id">Names it in presets and in the app's text.</param>
/// <param name="States">What it can be set to, each the Traits that say so.</param>
public sealed record PresetGroup(string Id, IReadOnlyList<PresetState> States)
{
    /// <summary>The state that takes off every Trait of the group the project applied.</summary>
    public const string None = "none";

    /// <summary>Every Trait any of its states names.</summary>
    public IEnumerable<string> Traits => States.SelectMany(s => s.Traits).Distinct(StringComparer.Ordinal);
}

/// <param name="Id">Names it in presets and in the app's text.</param>
/// <param name="Traits">Qualified Trait names saying so, across vocabularies; those not installed are passed over.</param>
public sealed record PresetState(string Id, IReadOnlyList<string> Traits);

/// <summary>A preset that ships, named by its ID in the app's text.</summary>
/// <param name="Id">Names it in the app's text.</param>
/// <param name="Settings">The state each group it sets is set to, by group ID; groups it leaves out are left alone.</param>
public sealed record Preset(string Id, IReadOnlyDictionary<string, string> Settings);

/// <summary>The groups presets set and the presets that ship.</summary>
public sealed record PresetCatalog(IReadOnlyList<PresetGroup> Groups, IReadOnlyList<Preset> Presets)
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    private static readonly Lazy<PresetCatalog> LoadedShipped = new(() =>
    {
        using var stream = typeof(PresetCatalog).Assembly.GetManifestResourceStream("PatchStudio.Core.Presets.presets.json")!;
        return JsonSerializer.Deserialize<PresetCatalog>(stream, Options)!;
    });

    /// <summary>The catalogue that ships with the app.</summary>
    public static PresetCatalog Shipped => LoadedShipped.Value;

    /// <returns>The group with that ID; null for none.</returns>
    public PresetGroup? Group(string id) => Groups.FirstOrDefault(g => g.Id == id);
}
