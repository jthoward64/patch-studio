// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Presets;

/// <summary>A preset's settings read off the selected records.</summary>
public static class PresetCapture
{
    /// <returns>
    /// For each group, the state every record has all the installed Traits of, the one naming most of them where several do; a group no state fits is left
    /// out, so a preset saved from it leaves that group alone.
    /// </returns>
    /// <param name="catalog">The groups and their states.</param>
    /// <param name="states">The records' Trait states, by qualified name.</param>
    public static IReadOnlyDictionary<string, string> Of(PresetCatalog catalog, IReadOnlyDictionary<string, TraitState> states)
    {
        Dictionary<string, string> settings = [with(StringComparer.Ordinal)];
        foreach (var group in catalog.Groups)
        {
            var (state, _) = group.States
                .Select(s => (State: s, Installed: s.Traits.Select(states.GetValueOrDefault).OfType<TraitState>().ToList()))
                .Where(s => s.Installed.Count > 0 && s.Installed.All(t => t.PresentOnAll))
                .OrderByDescending(s => s.Installed.Count)
                .FirstOrDefault();
            if (state is not null)
            {
                settings[group.Id] = state.Id;
            }
        }
        return settings;
    }
}
