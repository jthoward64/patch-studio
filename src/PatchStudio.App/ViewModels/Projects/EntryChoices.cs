// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What an NPC can be given of each kind of entry.</summary>
internal static class EntryChoices
{
    private static readonly Dictionary<NpcEntryKind, string[]> Types = new()
    {
        [NpcEntryKind.Faction] = ["Faction"],
        [NpcEntryKind.Perk] = ["Perk"],
        [NpcEntryKind.Spell] = ["Spell", "LeveledSpell", "Shout"],
    };

    /// <returns>The records of the types the game has for the kind, ordered by label; the same list while the types' records are.</returns>
    public static IReadOnlyList<LinkChoice> Of(ProjectSession session, NpcEntryKind kind)
    {
        var kinds = kind == NpcEntryKind.Item
            ? Distributables.HeldBy(session.Modlist.Release, "Npc", session.Records.Kinds)
            : [.. Types[kind].Select(session.Records.FindKind).OfType<RecordKind>()];
        return LinkChoices.Among(session, kinds);
    }
}
