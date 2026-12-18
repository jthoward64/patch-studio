// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Core.Games;

/// <summary>One flag of an NPC, copied without the rest of the field holding it.</summary>
internal sealed class NpcFlagField(string Name, bool On, Func<IMajorRecordGetter, bool> get, Action<IMajorRecord, bool> set) : NpcField(Name, On)
{
    public override bool Differs(IReadOnlySet<string> differing, IMajorRecordGetter first, IMajorRecordGetter second) => get(first) != get(second);

    public override void CopyIn(IMajorRecord npc, IMajorRecordGetter source) => set(npc, get(source));
}
