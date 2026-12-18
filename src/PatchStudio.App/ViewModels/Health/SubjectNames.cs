// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;
using PatchStudio.Core.Patching;

namespace PatchStudio.ViewModels.Health;

/// <summary>What a finding is about, as the user knows it.</summary>
internal static class SubjectNames
{
    /// <summary>Each subject's name: a record's own name or editor ID, a layer's name; reads records, so not for the UI thread.</summary>
    public static IReadOnlyDictionary<Subject, string> Of(ProjectSession session, IEnumerable<Subject> subjects)
    {
        List<Subject> all = [.. subjects.Distinct()];
        var records = session.Resolved(all.OfType<RecordSubject>().Select(r => r.Record).Distinct()).ToDictionary(r => r.FormKey, r => r.Name ?? r.EditorId);
        var layers = session.Project.Layers.ToDictionary(l => l.Id, l => l.Name, StringComparer.Ordinal);
        return all.ToDictionary(s => s, s => s switch
        {
            PluginSubject plugin => plugin.Plugin.FileName.String,
            RecordSubject record => records.GetValueOrDefault(record.Record) ?? record.Record.ToString(),
            FileSubject file => file.Path,
            ModSubject mod => mod.Name,
            LayerSubject layer => layers.GetValueOrDefault(layer.Layer) ?? layer.Layer,
        });
    }
}
