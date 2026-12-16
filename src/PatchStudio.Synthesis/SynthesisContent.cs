// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Import;
using PatchStudio.Core.Projects;

namespace PatchStudio.Synthesis;

/// <summary>What a patcher made, as a generated layer holds it.</summary>
public static class SynthesisContent
{
    /// <param name="output">What the patcher made, and the records as it found them.</param>
    /// <param name="release">The game.</param>
    /// <returns>The actions, each diffed against the record as the patcher found it so what it started from is not taken in again, and the records the
    /// layer stores for its carried fields; a keyword the plugin it started from defines is named by its editor ID.</returns>
    public static (IReadOnlyList<ProjectAction> Actions, IReadOnlyList<IMajorRecordGetter> Stored) Of(SynthesisOutput output, GameRelease release)
    {
        ArgumentNullException.ThrowIfNull(output);
        var content = new PluginContent(release);
        foreach (var record in output.Patch.EnumerateMajorRecords().Where(r => !output.Defined.ContainsKey(r.FormKey)))
        {
            content.Add(record, output.Before(record.FormKey, record.Registration.GetterType));
        }
        return ([.. content.Actions.Select(a => Named(a, output.Defined))], content.Stored);
    }

    private static ProjectAction Named(ProjectAction action, IReadOnlyDictionary<FormKey, string> defined) => action is AddRule add && defined.Count > 0
        ? new AddRule(add.Rule with { Changes = [.. add.Rule.Changes.Select(c => Named(c, defined))] })
        : action;

    private static Change Named(Change change, IReadOnlyDictionary<FormKey, string> defined) => change switch
    {
        AddKeyword { Keyword: KeywordForm form } when defined.TryGetValue(form.FormKey, out var editorId) => new AddKeyword(new RuntimeKeyword(editorId)),
        RemoveKeyword { Keyword: KeywordForm form } when defined.TryGetValue(form.FormKey, out var editorId) => new RemoveKeyword(new RuntimeKeyword(editorId)),
        _ => change,
    };
}
