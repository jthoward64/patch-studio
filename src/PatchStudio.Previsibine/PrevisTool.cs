// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reflection;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.Previsibine;

/// <summary>previsibine as a tool, run in process: the combined meshes and tomes of cells as files, and what their records say of them as Edits.</summary>
/// <param name="name">What it is called.</param>
/// <param name="cells">Which cells it builds.</param>
public sealed class PrevisTool(string name, PrevisCells cells) : ITool
{
    private string _plugin = "";
    private IReadOnlyList<TableRow> _skipped = [];

    /// <summary>What its layers name their generator by.</summary>
    public static string Made { get; } = ToolGenerator.Of(ToolKind.Previsibine);

    /// <summary>The version it runs at: previsibine's commit.</summary>
    public static string Current { get; } =
        typeof(PrevisTool).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "Previsibine")?.Value ?? "";

    /// <summary>The setting holding <see cref="PrevisCells"/>.</summary>
    public const string CellsSetting = "cells";

    public string Name => name;

    public string Generator => Made;

    public string Version => Current;

    public IReadOnlyDictionary<string, object> Settings
    {
        get
        {
            var settings = new Dictionary<string, object>(StringComparer.Ordinal) { [CellsSetting] = cells.ToString(), [LayerRun.PluginSetting] = _plugin };
            if (_skipped.Count > 0)
            {
                settings[CellsSkipped.Setting] = _skipped;
            }
            return settings;
        }
    }

    public ModlistShown Shown => ModlistShown.Below;

    public ToolReads Reads => ToolReads.NotedAndRecords;

    public ToolRecords Run(ToolRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        var data = run.Session.Records.Data;
        if (data.Source.Release != GameRelease.Fallout4)
        {
            throw new ToolFailedException("previsibine builds Fallout 4 alone");
        }
        _plugin = run.Session.Project.PluginName;
        var opener = new PluginReader(data);
        var opened = data.LoadOrder.Active.Select(p => opener.Open(p.ModKey)).ToList();
        try
        {
            List<IFallout4ModGetter> mods = [.. opened.Cast<IFallout4ModGetter>(), (IFallout4ModGetter)run.Session.PluginBelow(run.Again).Plugin];
            var links = mods.ToImmutableLinkCache();
            var places = CellPlaces.Of(mods, links);
            var wanted = cells switch
            {
                PrevisCells.All => places.Keys,
                PrevisCells.Broken => run.Session.Modlist.PrevisFaults().Where(f => f.Kind.Rebuilds()).Select(f => f.Cell).Distinct().Where(places.ContainsKey),
                _ => mods[^1].EnumerateMajorRecordContexts<ICell, ICellGetter>(links).Select(c => c.Record.FormKey).Where(places.ContainsKey),
            };
            var reader = new PrevisCellReader(mods, links);
            var known = mods.Select((m, i) => (m.ModKey, i)).ToDictionary(p => p.ModKey, p => p.i);
            var named = new Dictionary<FormKey, IReadOnlySet<ModKey>>();
            IReadOnlySet<ModKey> Named(FormKey cell) => named.TryGetValue(cell, out var plugins) ? plugins : named[cell] = reader.Plugins(cell);
            var plan = PrevisPlan.Of(wanted, places, c => Named(c).Where(m => !known.ContainsKey(m)));
            _skipped = CellsSkipped.Rows(plan.Skipped);
            foreach (var (cell, plugins) in plan.Skipped)
            {
                run.Log?.Add($"Skipped {cell}: {(plugins.Count > 0 ? $"needs {string.Join(", ", plugins)}" : "its cluster has no centre cell")}");
            }
            if (plan.Jobs.Count == 0)
            {
                throw new NothingMadeException("no cell to build") { Why = CellsSkipped.Of(name, Settings) };
            }
            run.Cancel.ThrowIfCancellationRequested();
            // the game takes number 0 for its own main file and looks for any other among every plugin
            var numbers = new PrevisNumbers([.. plan.Jobs.SelectMany(j => Named(j.Cell)).Append(mods[0].ModKey).Distinct().OrderBy(m => known[m])]);
            var read = plan.Jobs.Select(j => reader.Read(j.Cell, j.Precombine, j.Previs, numbers)).ToList();
            run.Cancel.ThrowIfCancellationRequested();
            var output = PrevisRun.Run(_plugin, read, path => Find(run.Data!, path), run.Output, run.Log, run.Cancel);
            List<FormKey> built = [.. plan.Jobs.Where(j => j.Built).Select(j => j.Cell)];
            return PrevisEdits.Of(numbers, built, output, DateOnly.FromDateTime(DateTime.Now), built.Where(reader.ListsPhysics).ToHashSet());
        }
        finally
        {
            foreach (var mod in opened)
            {
                mod.Dispose();
            }
        }
    }

    // the data folder ignores case, as the game does
    private static string? Find(string data, string path)
    {
        var full = Path.Combine(data, path.Replace('\\', '/'));
        return File.Exists(full) ? full : null;
    }
}
