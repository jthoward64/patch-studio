// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.BodySlide;

/// <summary>The groups an outfit is in, shared by all outfits in the same ones.</summary>
/// <param name="data">What the modlist has.</param>
/// <param name="groups">Their names, in order.</param>
internal sealed class OutfitMembership(BodySlideData data, IReadOnlyList<string> groups)
{
    public IReadOnlyList<string> Groups => groups;

    /// <summary>The presets meant for one of them.</summary>
    public IReadOnlySet<PresetId> Presets { get; } = data.Presets.Where(p => p.Groups.Any(groups.Contains)).Select(p => p.Id).ToHashSet();

    public string Text { get; } = Punctuation.List(groups);

    /// <returns>Each outfit's, by outfit.</returns>
    public static IReadOnlyDictionary<OutfitId, OutfitMembership> Of(BodySlideData data)
    {
        var groups = data.Outfits.ToDictionary(o => o.Id, _ => new List<string>());
        foreach (var group in data.Groups)
        {
            foreach (var outfit in data.In(group))
            {
                groups[outfit.Id].Add(group);
            }
        }
        var shared = new Dictionary<string, OutfitMembership>(StringComparer.Ordinal);
        return groups.ToDictionary(g => g.Key, g =>
        {
            var key = string.Join('\n', g.Value);
            return shared.TryGetValue(key, out var known) ? known : shared[key] = new(data, g.Value);
        });
    }
}
