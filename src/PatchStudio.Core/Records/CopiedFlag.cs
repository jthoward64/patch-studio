// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;

namespace PatchStudio.Core.Records;

/// <summary>One flag of a record, copied without the rest of the field holding it.</summary>
internal sealed class CopiedFlag(string Name, bool On, RecordFlagKind kind, GameRelease release) : CopiedField(Name, On)
{
    public RecordFlagKind Kind => kind;

    public bool Of(IMajorRecordGetter record) => RecordReaders.For(release).Flag(record, kind) ?? false;

    public override bool Differs(IReadOnlySet<string> differing, IMajorRecordGetter first, IMajorRecordGetter second) => Of(first) != Of(second);

    public override object? Value(IMajorRecordGetter record) => Of(record);

    public override void CopyIn(IMajorRecord record, IMajorRecordGetter source) => RecordMutators.For(release).SetFlag(record, kind, Of(source));

    public override Change Restore(IMajorRecordGetter source) => new SetRecordFlag(kind, Of(source));
}
