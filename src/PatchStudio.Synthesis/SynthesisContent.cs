// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Import;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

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
        return ([.. content.Actions.Select(a => DefinedKeywords.Named(a, output.Defined))], content.Stored);
    }
}
