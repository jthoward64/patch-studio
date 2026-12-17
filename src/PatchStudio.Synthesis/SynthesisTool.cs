// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Synthesis.Settings;
using PatchStudio.Tools;

namespace PatchStudio.Synthesis;

/// <summary>A Synthesis patcher as a tool, run in process.</summary>
/// <param name="patcher">The patcher, which goes with it.</param>
/// <param name="settings">Its settings as JSON; its defaults when empty.</param>
public sealed class SynthesisTool(PreparedPatcher patcher, string settings) : ITool, IDisposable
{
    public string Name => patcher.Source.Name;

    public string Generator => patcher.Source.Generator;

    public string Version => patcher.Version;

    public ModlistShown Shown => ModlistShown.Below;

    public ToolReads Reads => ToolReads.RecordsAlone;

    public IReadOnlyDictionary<string, object> Settings
    {
        get
        {
            var source = patcher.Source;
            Dictionary<string, object> remembered = new(StringComparer.Ordinal)
            {
                [source.Repository is null ? "folder" : "repository"] = source.Repository ?? source.Folder ?? "",
                ["project"] = source.Project,
                ["settings"] = settings,
            };
            if (patcher.WritesToDisk)
            {
                remembered[SynthesisLayers.WritesToDisk] = "true";
            }
            return remembered;
        }
    }

    /// <exception cref="SettingsFormatException">The settings do not read as the patcher's settings.</exception>
    public ToolRecords Run(ToolRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        patcher.Assembly.Settle(type => patcher.Assembly.Settings.Read(type, settings));
        var (project, data) = (run.Session.Project, run.Session.Records.Data);
        var below = run.Session.PluginBelow(run.Again);
        var allocator = StableAllocator.For(
            project, run.Session.Modlist.Release, run.Again, below.Plugin.EnumerateMajorRecords().Select(r => r.FormKey).Where(k => k.ModKey == ProjectRecords.Plugin).Select(k => k.ID));
        using var output = SynthesisRun.Run(patcher.Assembly, data, run.Data!, run.Folder, allocator, below, run.Cancel);
        var (actions, stored) = SynthesisContent.Of(output, data.Source.Release);
        return new ToolRecords(actions, stored);
    }

    public void Dispose() => patcher.Dispose();
}
