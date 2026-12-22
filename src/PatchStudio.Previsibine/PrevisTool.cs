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
using PatchStudio.Tools;

namespace PatchStudio.Previsibine;

/// <summary>previsibine as a tool, run in process: the combined meshes and tomes of cells, with a plugin of their own that ships them as a layer file.</summary>
/// <param name="name">What it is called.</param>
/// <param name="cells">Which cells it builds.</param>
public sealed class PrevisTool(string name, PrevisCells cells) : ITool
{
    /// <summary>What its layers name their generator by.</summary>
    public static string Made { get; } = ToolGenerator.Of(ToolKind.Previsibine);

    /// <summary>The version it runs at: previsibine's commit.</summary>
    public static string Current { get; } =
        typeof(PrevisTool).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>().FirstOrDefault(a => a.Key == "Previsibine")?.Value ?? "";

    /// <summary>The setting holding <see cref="PrevisCells"/>.</summary>
    public const string CellsSetting = "cells";

    /// <summary>The plugin it writes, full and apart from the project's.</summary>
    public static readonly ModKey Plugin = ModKey.FromFileName("Previsibine.esp");

    public string Name => name;

    public string Generator => Made;

    public string Version => Current;

    public IReadOnlyDictionary<string, object> Settings => new Dictionary<string, object>(StringComparer.Ordinal) { [CellsSetting] = cells.ToString() };

    public ModlistShown Shown => ModlistShown.Below;

    public ToolReads Reads => ToolReads.Noted;

    /// <summary>Lines of the log naming cells asked for and left as they are.</summary>
    public const string Dropped = "dropped";

    public ToolRecords Run(ToolRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        var data = run.Session.Records.Data;
        if (data.Source.Release != GameRelease.Fallout4)
        {
            throw new ToolFailedException("previsibine builds Fallout 4 alone");
        }
        var opener = new PluginReader(data);
        var opened = data.LoadOrder.Active.Where(p => p.ModKey != Plugin).Select(p => opener.Open(p.ModKey)).ToList();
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
            var installed = opened.Select((m, i) => (m.ModKey, i)).ToDictionary(p => p.ModKey, p => p.i);
            var named = new Dictionary<FormKey, IReadOnlySet<ModKey>>();
            IReadOnlySet<ModKey> Named(FormKey cell) => named.TryGetValue(cell, out var plugins) ? plugins : named[cell] = reader.Plugins(cell);
            var plan = PrevisPlan.Of(wanted, places, c => !Named(c).All(installed.ContainsKey));
            foreach (var cell in plan.Dropped)
            {
                run.Log?.Add($"{Dropped} {cell}");
            }
            if (plan.Jobs.Count == 0)
            {
                throw new NothingMadeException("no cell to build");
            }
            run.Cancel.ThrowIfCancellationRequested();
            var loadAfter = plan.Jobs.Where(j => j.Built).SelectMany(j => reader.Overriding(j.Cell)).Where(installed.ContainsKey);
            var masters = new PrevisMasters([.. plan.Jobs.SelectMany(j => Named(j.Cell)).Concat(loadAfter).Distinct().OrderBy(m => installed[m]), Plugin]);
            var read = plan.Jobs.Select(j => reader.Read(j.Cell, j.Precombine, j.Previs, masters)).ToList();
            run.Cancel.ThrowIfCancellationRequested();
            var output = PrevisRun.Run(Plugin.FileName, read, path => ReadFile(run.Data!, path));
            foreach (var file in output.Files)
            {
                Write(run.Output, file.Path, file.Bytes);
            }
            Write(run.Output, Plugin.FileName, PrevisPlugin.Write(masters, links, [.. plan.Jobs.Select(j => (j.Cell, j.Built))], output, DateOnly.FromDateTime(DateTime.Now)));
            return ToolRecords.None;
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
    private static byte[]? ReadFile(string data, string path)
    {
        var full = Path.Combine(data, path.Replace('\\', '/'));
        return File.Exists(full) ? File.ReadAllBytes(full) : null;
    }

    private static void Write(string folder, string path, ReadOnlyMemory<byte> bytes)
    {
        var target = Path.Combine(folder, path.Replace('\\', '/'));
        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
        File.WriteAllBytes(target, bytes.Span);
    }
}
