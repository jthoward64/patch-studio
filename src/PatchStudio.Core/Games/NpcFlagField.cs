// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Games;

/// <summary>One flag of an NPC, copied without the rest of the field holding it.</summary>
internal sealed class NpcFlagField(string Name, bool On, RecordFlagKind kind, GameRelease release) : NpcField(Name, On)
{
    public RecordFlagKind Kind => kind;

    public bool Of(IMajorRecordGetter npc) => RecordReaders.For(release).Flag(npc, kind) ?? false;

    public override bool Differs(IReadOnlySet<string> differing, IMajorRecordGetter first, IMajorRecordGetter second) => Of(first) != Of(second);

    public override void CopyIn(IMajorRecord npc, IMajorRecordGetter source) => RecordMutators.For(release).SetFlag(npc, kind, Of(source));
}
