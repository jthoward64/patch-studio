// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Import;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Synthesis;

/// <summary>What a patcher made, as a generated layer holds it.</summary>
public static class SynthesisContent
{
    /// <param name="output">What the patcher made, and the records as it found them.</param>
    /// <param name="release">The game.</param>
    /// <returns>The actions, and the records the layer stores for its carried fields.</returns>
    public static (IReadOnlyList<ProjectAction> Actions, IReadOnlyList<IMajorRecordGetter> Stored) Of(SynthesisOutput output, GameRelease release)
    {
        var content = new PluginContent(release);
        foreach (var record in output.Patch.EnumerateMajorRecords())
        {
            content.Add(record, record.FormKey.ModKey == ProjectRecords.Plugin ? null : output.Before(record.FormKey, record.Registration.GetterType));
        }
        return (content.Actions, content.Stored);
    }
}
