// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.Synthesis;

/// <summary>Plugins Synthesis wrote that a patcher's layer stands in for.</summary>
public static class SynthesisOutputs
{
    /// <summary>Each active plugin of a group that runs the layer's patcher, naming the group's other patchers no layer of the project runs.</summary>
    /// <param name="run">The layer's run.</param>
    /// <param name="data">The modlist's data, the project's own export left out.</param>
    /// <param name="runs">The runs of every layer the project has switched on.</param>
    /// <param name="groups">Synthesis's groups.</param>
    public static IReadOnlyList<Superseded> Earlier(LayerRun run, GameData data, IReadOnlyList<LayerRun> runs, IReadOnlyList<PipelineGroup> groups)
    {
        ArgumentNullException.ThrowIfNull(data);
        if (SynthesisPatcherKey.Of(run) is not { } mine)
        {
            return [];
        }
        var active = data.LoadOrder.Active.Select(p => p.ModKey).ToHashSet();
        var have = runs.Select(SynthesisPatcherKey.Of).OfType<SynthesisPatcherKey>().ToHashSet();
        return
        [
            .. groups.Where(g => active.Contains(g.Plugin) && g.Patchers.Any(p => p.On && p.Key == mine))
                .Select(g => new Superseded(SupersededKind.Plugin, g.Plugin.FileName, SupersededReason.EarlierOutput)
                {
                    Lacking = [.. g.Patchers.Where(p => p.On && !have.Contains(p.Key)).Select(p => p.Name)],
                }),
        ];
    }
}
