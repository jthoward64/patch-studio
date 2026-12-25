// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Projects;

namespace PatchStudio.Core.Projects;

/// <summary>What an NPC Appearance layer gives: the face chosen per NPC and how each face mod is taken; what it comes to is worked out with the
/// modlist.</summary>
public sealed record NpcFaceChoices : ILayerSettings
{
    /// <summary>Nothing chosen.</summary>
    public static NpcFaceChoices None { get; } = new();

    /// <summary>The face chosen per NPC; an NPC without one is left as the load order leaves it.</summary>
    public IReadOnlyDictionary<FormKey, NpcFaceChoice> Chosen { get; init; } = new Dictionary<FormKey, NpcFaceChoice>();

    /// <summary>How each face mod is taken, by the mod's name; a mod without settings is taken as <see cref="FaceModSettings.Default"/>.</summary>
    public IReadOnlyDictionary<string, FaceModSettings> Mods { get; init; } = new Dictionary<string, FaceModSettings>(StringComparer.OrdinalIgnoreCase);

    /// <summary>How the mod's faces are taken.</summary>
    public FaceModSettings SettingsOf(string mod) => Mods.GetValueOrDefault(mod) ?? FaceModSettings.Default;

    ToolKind? ILayerSettings.Tool => null;

    FileBuild ILayerSettings.Built => FileBuild.Together;

    /// <inheritdoc/>
    public bool Equals(NpcFaceChoices? other) =>
        other is not null
        && Chosen.Count == other.Chosen.Count && Chosen.All(c => other.Chosen.TryGetValue(c.Key, out var choice) && choice == c.Value)
        && Mods.Keys.Concat(other.Mods.Keys).All(m => SettingsOf(m) == other.SettingsOf(m));

    /// <inheritdoc/>
    public override int GetHashCode() => Chosen.Count;
}
