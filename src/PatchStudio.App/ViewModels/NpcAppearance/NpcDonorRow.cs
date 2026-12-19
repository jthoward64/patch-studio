// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.NpcAppearance;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.NpcAppearance;

/// <summary>An NPC's face as a plugin gives it, which another NPC can take.</summary>
/// <param name="Face">The face.</param>
/// <param name="Race">Its race's name.</param>
internal sealed record NpcDonorRow(NpcDonor Face, string Race)
{
    public string Name => Face.Name ?? Face.EditorId ?? Face.Npc.ToString();

    public string EditorId => Face.EditorId ?? "";

    public string Plugin => Face.Plugin.FileName.String;

    public string Mod => Face.Mod;

    public string Notes => Face.Disabled ? Strings.NpcFlagDisabled : "";

    /// <returns>Whether every word of the search is in its name, Editor ID, plugin or mod.</returns>
    public bool Matches(IReadOnlyList<string> words) =>
        words.All(w => Name.Contains(w, StringComparison.CurrentCultureIgnoreCase) || EditorId.Contains(w, StringComparison.OrdinalIgnoreCase)
            || Plugin.Contains(w, StringComparison.OrdinalIgnoreCase) || Mod.Contains(w, StringComparison.CurrentCultureIgnoreCase));
}
