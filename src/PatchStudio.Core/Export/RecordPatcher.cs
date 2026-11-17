// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using Mutagen.Bethesda.Plugins.Aspects;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.Export;

/// <summary>Applies Edits to a copy of a record, as a plugin overriding it would carry them.</summary>
internal sealed class RecordPatcher(IRecordMutator mutator, KeywordResolver keywords)
{
    /// <summary>Whether a plugin overriding the record can carry the Edit.</summary>
    public static bool CanCarry(IRecordMutator mutator, Edit edit, IRecordContext target) => edit switch
    {
        AddKeyword or RemoveKeyword => target.Record is IKeywordedGetter,
        SetName or AddNameTag => target.Record is INamedGetter,
        SetField set => mutator.CanSet(target.Record, set.Field),
        DistributeItem => mutator.CanDistributeTo(target.Record),
        AddToFormList => mutator.IsFormList(target.Record),
        _ => throw new UnreachableException(),
    };

    /// <param name="target">The record as the load order leaves it.</param>
    /// <param name="edits">Edits targeting the record, in order.</param>
    /// <returns>A changed copy; the record itself is untouched.</returns>
    public IMajorRecord Patch(IRecordContext target, IReadOnlyList<Edit> edits)
    {
        var record = (IMajorRecord)target.Record.DeepCopy();
        var effective = EffectiveRecord.Of(target, edits);
        if (record is IKeywordedGetter)
        {
            var wanted = effective.Keywords.Select(keywords.Resolve).ToHashSet();
            foreach (var removed in target.Keywords.Where(k => !wanted.Contains(k)))
            {
                KeywordLists.Remove(record, removed);
            }
            foreach (var added in wanted.Where(k => !target.Keywords.Contains(k)))
            {
                KeywordLists.Add(record, added);
            }
        }
        if (record is INamed named && effective.Name != target.Name)
        {
            named.Name = effective.Name;
        }
        foreach (var (field, value) in effective.Fields)
        {
            mutator.Set(record, field, value);
        }
        foreach (var edit in edits)
        {
            switch (edit)
            {
                case DistributeItem item:
                    mutator.Distribute(record, item.Item, item.Level, item.Count);
                    break;
                case AddToFormList add:
                    mutator.AddToFormList(record, add.Item);
                    break;
                default:
                    break;
            }
        }
        return record;
    }
}
