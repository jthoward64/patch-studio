// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>Builds a Restored Fields layer: each field a winning override puts back that the layer picks, given again the value its setter gave it.</summary>
internal static class RestoreBuild
{
    public static (GeneratedStep Step, int Records) Run(ProjectSession session, string name, FieldPicks picks)
    {
        ArgumentNullException.ThrowIfNull(session);
        var data = session.Records.Data;
        var regressed = RegressionScan.Of(data);
        List<ProjectAction> actions = [];
        List<IMajorRecordGetter> stored = [];
        var records = 0;
        foreach (var record in regressed)
        {
            List<RegressionSetter> picked = [.. record.Fields.Where(f => picks.Picked(new(record.Record, f.Field.Name), f.Tagged))];
            if (picked.Count == 0)
            {
                continue;
            }
            records++;
            var blank = RecordBlank.Of(data.Source.Release, record.Kind.Class, record.Record);
            foreach (var field in picked)
            {
                field.Field.CopyIn(blank, field.Source);
            }
            actions.Add(new AddRule(new Rule(new FormIs(record.Record), [.. picked.Select(f => f.Field.Restore(f.Source))])));
            stored.Add(blank);
        }
        return (DerivedGenerator.Of(DerivedLayer.RestoredFields).Step(session, name, actions, stored), records);
    }
}
