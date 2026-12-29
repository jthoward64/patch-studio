// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reflection;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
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
            var (places, limits) = CellPlaces.Of(mods, links);
            var wanted = cells switch
            {
                PrevisCells.All => places.Keys,
                PrevisCells.Broken => run.Session.Modlist.PrevisFaults().Where(f => f.Kind.Rebuilds()).Select(f => f.Cell).Distinct().Where(places.ContainsKey),
                _ => mods[^1].EnumerateMajorRecordContexts<ICell, ICellGetter>(links).Select(c => c.Record.FormKey).Where(places.ContainsKey),
            };
            var reader = new PrevisCellReader(mods, links);
            var known = mods.Select((m, i) => (m.ModKey, i)).ToDictionary(p => p.ModKey, p => p.i);
            var named = new Dictionary<FormKey, PrevisNames>();
            PrevisNames Named(FormKey cell) => named.TryGetValue(cell, out var names) ? names : named[cell] = reader.Names(cell);
            var plan = PrevisPlan.Of(wanted, places, limits, c => Named(c).All.Where(m => !known.ContainsKey(m)));
            _skipped = CellsSkipped.Rows(plan.Skipped);
            foreach (var (cell, plugins) in plan.Skipped)
            {
                run.Log?.Add($"Skipped {cell}: {(plugins.Count > 0 ? $"needs {string.Join(", ", plugins)}" : "its cluster has no centre cell")}");
            }
            foreach (var cell in plan.Unusable)
            {
                run.Log?.Add($"Skipped {cell}: the game finds no files for cells that a light plugin adds");
            }
            foreach (var job in plan.Jobs.Where(j => j.Precombine && !j.Previs))
            {
                run.Log?.Add($"No previs for {job.Cell}: it is marked No Previs");
            }
            if (!plan.Jobs.Any(j => j.Built))
            {
                throw new NothingMadeException("no cell to build") { Why = CellsSkipped.Of(name, Settings) };
            }
            run.Cancel.ThrowIfCancellationRequested();
            // the game takes number 0 for its own main file and looks for any other among every plugin
            var written = plan.Jobs.SelectMany(j => j.Precombine ? Named(j.Cell).Written.Concat(Named(j.Cell).Combined) : Named(j.Cell).Written).Append(mods[0].ModKey).ToHashSet();
            if (written.Count > PrevisNumbers.Most)
            {
                throw new ToolFailedException($"The cells hold records of {written.Count} plugins, and one build can take {PrevisNumbers.Most}. Build fewer cells.");
            }
            var numbers = new PrevisNumbers([.. written.OrderBy(m => known[m])]);
            var read = plan.Jobs.Select(j => reader.Read(j.Cell, j.Precombine, j.Previs, numbers)).ToList();
            run.Cancel.ThrowIfCancellationRequested();
            var keep = run.Session.KeptOf(run.Again);
            using var last = keep is null ? null : Last(run)?.Content?.Pin();
            using var output = Output(run, keep, last);
            if (output.Notes.Count > 0)
            {
                run.Log?.Add("Continuing from a build that was stopped");
            }
            var archives = new ConcurrentDictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
            var made = PrevisRun.Run(_plugin, read, path => Open(run.Data!, data, archives, path), output, run.Log, run.Cancel);
            output.Give(made.Kept, run.Output);
            var state = Path.Combine(run.State, StateFile);
            File.Delete(state);
            if (keep is not null)
            {
                File.WriteAllBytes(state, [.. made.State]);
            }
            List<FormKey> built = [.. plan.Jobs.Where(j => j.Built).Select(j => j.Cell)];
            return PrevisEdits.Of(numbers, built, made.Cells, DateOnly.FromDateTime(DateTime.Now), built.Where(reader.ListsPhysics).ToHashSet());
        }
        finally
        {
            foreach (var mod in opened)
            {
                mod.Dispose();
            }
        }
    }

    private const string StateFile = "previsibine.state";
    private const string Unfinished = "previsibine";

    private static LayerFiles? Last(ToolRun run) => run.Session.Project.Layers.FirstOrDefault(l => l.Id == run.Again)?.Files;

    private static PrevisOutput Output(ToolRun run, string? keep, IPinnedContent? last)
    {
        var before = Before(Path.Combine(run.State, StateFile), last is null ? null : Last(run), last);
        var own = Path.Combine(run.Folder, Unfinished);
        try
        {
            return new PrevisOutput(keep is null ? own : Path.Combine(keep, Unfinished), before);
        }
        catch (IOException) when (keep is not null)
        {
            // another PatchStudio builds in it
            return new PrevisOutput(own, before);
        }
    }

    private static PrevisBefore Before(string state, LayerFiles? files, IPinnedContent? last)
    {
        if (files is null || last is null || !File.Exists(state))
        {
            return PrevisBefore.None;
        }
        var made = files.List.Keys.ToDictionary(k => k, last.PathOf, StringComparer.OrdinalIgnoreCase);
        return new(File.ReadAllBytes(state), path => made.GetValueOrDefault(path.Replace('\\', '/')) is { } real && File.Exists(real) ? real : null);
    }

    // the folder ignores case, as the game does, and shows archives as files; one looked for there in vain still counts as read
    private static Stream? Open(string folder, GameData data, ConcurrentDictionary<string, bool> archives, string path)
    {
        var loose = Path.Combine(folder, path.Replace('\\', '/'));
        if (File.Exists(loose))
        {
            return File.OpenRead(loose);
        }
        if (!data.Archives.TryGet(path, out var packed))
        {
            return null;
        }
        // a byte read in the folder notes the archive as an input
        if (archives.TryAdd(packed.Archive.Path, true))
        {
            using var noted = File.OpenRead(Path.Combine(folder, packed.Archive.Path));
            _ = noted.ReadByte();
        }
        return data.OpenRead(new GameFile(packed.Path, packed));
    }
}
