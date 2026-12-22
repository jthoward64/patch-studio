// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using PatchStudio.BodySlide;
using PatchStudio.Core;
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
    // by outfit, as BodySlide's code is started for some
    private readonly ConcurrentDictionary<Core.Projects.OutfitId, Lazy<Task<OutfitSliders>>> _sliders = new();

    /// <summary>What the user can set of an outfit, read once.</summary>
    /// <exception cref="ProblemException">Those of the projects it is linked to could not be read.</exception>
    public async Task<OutfitSliders> SlidersOfAsync(Outfit outfit)
    {
        var read = _sliders.GetOrAdd(outfit.Id, _ => new(() => Task.Run(() => OutfitSliders.Read(Data, outfit))));
        try
        {
            return await read.Value.ConfigureAwait(false);
        }
        catch (ProblemException)
        {
            // tried again the next time
            _sliders.TryRemove(new(outfit.Id, read));
            throw;
        }
    }

    /// <summary>The names of an outfit's zaps; those of its own project alone when the others cannot be read.</summary>
    public async Task<IEnumerable<string>> ZapsOfAsync(Outfit outfit)
    {
        var zaps = outfit.Zaps;
        if (outfit.LinkedProjects.Count > 0)
        {
            try
            {
                zaps = (await SlidersOfAsync(outfit).ConfigureAwait(false)).Zaps;
            }
            catch (ProblemException)
            {
                // the outfit's settings tell
            }
        }
        return zaps.Select(z => z.Name);
    }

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
