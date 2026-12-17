// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>What the project's modlist has for BodySlide, as the BodySlide view lists it.</summary>
/// <param name="Data">The modlist's data.</param>
/// <param name="Outfits">What it has.</param>
/// <param name="Memberships">The groups each outfit is in.</param>
/// <param name="Presets">Its presets.</param>
internal sealed record ModlistOutfits(
    GameData Data, BodySlideData Outfits, IReadOnlyDictionary<Core.Projects.OutfitId, OutfitMembership> Memberships, IReadOnlyList<PresetRow> Presets)
{
    /// <remarks>Reads files; not for the UI thread.</remarks>
    public static ModlistOutfits Read(ProjectSession session)
    {
        var data = session.Records.Data;
        var outfits = BodySlideData.Of(data);
        var twice = outfits.Presets.GroupBy(p => p.Id.Name, StringComparer.Ordinal).Where(g => g.Count() > 1).Select(g => g.Key).ToHashSet(StringComparer.Ordinal);
        return new(data, outfits, OutfitMembership.Of(outfits),
            [.. outfits.Presets.Select(p => new PresetRow(p.Id, twice.Contains(p.Id.Name) ? Punctuation.Qualified(p.Id.Name, p.Id.File) : p.Id.Name))]);
    }
}
