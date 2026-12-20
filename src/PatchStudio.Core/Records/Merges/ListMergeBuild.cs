// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records.Merges;

/// <summary>Builds a Merged Lists layer: each record two or more plugins override, merged, its entries and list fields carried whole.</summary>
internal static class ListMergeBuild
{
    public static (GeneratedStep Step, int Records) Run(ProjectSession session, string name)
    {
        ArgumentNullException.ThrowIfNull(session);
        var data = session.Records.Data;
        var merged = MergeScan.Of(data);
        List<ProjectAction> actions = [];
        List<IMajorRecordGetter> stored = [];
        foreach (var record in merged)
        {
            var blank = RecordBlank.Of(data.Source.Release, Loqui.LoquiRegistration.GetRegister(record.Kind.Getter).ClassType, record.Record);
            record.Kind.Write(blank, record.Entries, record.Fields);
            actions.Add(new AddRule(new Rule(new FormIs(record.Record), [.. record.Kind.Carried.Select(f => new CarryField(f))])));
            stored.Add(blank);
        }
        return (DerivedGenerator.Of(DerivedLayer.MergedLists).Step(session, name, actions, stored), merged.Count);
    }
}
