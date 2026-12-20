// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Records.Merges;

/// <summary>Builds a Merged Lists layer: each record two or more plugins override, merged, its entries and list fields carried whole.</summary>
public static class ListMergeBuild
{
    /// <param name="session">The open project, whose modlist is merged without the project's own export.</param>
    /// <param name="name">The layer's name.</param>
    /// <returns>What the layer is to take, and how many records it merges.</returns>
    public static (GeneratedStep Step, int Records) Run(ProjectSession session, string name)
    {
        ArgumentNullException.ThrowIfNull(session);
        var data = session.Records.Data;
        var release = data.Source.Release;
        var merged = MergeScan.Of(data);
        List<ProjectAction> actions = [];
        List<Mutagen.Bethesda.Plugins.Records.IMajorRecordGetter> stored = [];
        foreach (var record in merged)
        {
            var blank = RecordBlank.Of(release, Loqui.LoquiRegistration.GetRegister(record.Kind.Getter).ClassType, record.Record);
            record.Kind.Write(blank, record.Entries, record.Fields);
            actions.Add(new AddRule(new Rule(new FormIs(record.Record), [.. record.Kind.Carried.Select(f => new CarryField(f))])));
            stored.Add(blank);
        }
        var run = new LayerRun(MergedListsGenerator.Id, MergedListsGenerator.Version, new Dictionary<string, object>(StringComparer.Ordinal), DateTimeOffset.Now)
        {
            Inputs = session.FileInputs(data.LoadOrder.Active.Select(p => p.ModKey.FileName.String)),
        };
        return (new GeneratedStep(name, EspWriter.Id, run, actions) { Carried = stored }, merged.Count);
    }
}
