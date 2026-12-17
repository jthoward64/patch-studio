// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Binary.Parameters;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Strings;
using PatchStudio.Core.Export;

namespace PatchStudio.PgPatcher;

/// <summary>The records of the layers below as plugins a program can read.</summary>
internal static class BelowPlugins
{
    // a plugin has room for 254 masters, itself not counted
    private const int MostMasters = 253;

    /// <summary>Writes them, leaving a file that would come out the same as it is, as PGPatcher goes by its time.</summary>
    /// <param name="below">The records.</param>
    /// <param name="order">The plugins of the load order.</param>
    /// <param name="language">The language names are written in.</param>
    /// <param name="folder">The folder they go into, which holds nothing else.</param>
    /// <returns>Their file names in load order; none when there are no records.</returns>
    public static IReadOnlyList<string> Write(PluginBelow below, IReadOnlyList<ModKey> order, Language language, string folder)
    {
        Directory.CreateDirectory(folder);
        IReadOnlyList<IMod> parts = below.Plugin.EnumerateMajorRecords().Any() ? Split(below.Plugin, [.. order, below.Plugin.ModKey]) : [];
        var masters = new MastersListOrderingByLoadOrder(order.Concat(parts.Select(p => p.ModKey)));
        foreach (var part in parts)
        {
            using var written = new MemoryStream();
            part.WriteToBinary(written, new BinaryWriteParameters
            {
                MastersListOrdering = masters,
                TargetLanguageOverride = language,
                MinimumFormID = new AutomaticLowerFormIdRangeOption(),
                LowerRangeDisallowedHandler = new AddPlaceholderMasterIfLowerRangeDisallowed { ModKey = order.Cast<ModKey?>().FirstOrDefault() },
            });
            var target = Path.Combine(folder, part.ModKey.FileName);
            var bytes = written.ToArray();
            if (!File.Exists(target) || !File.ReadAllBytes(target).AsSpan().SequenceEqual(bytes))
            {
                File.WriteAllBytes(target, bytes);
            }
        }
        List<string> names = [.. parts.Select(p => p.ModKey.FileName.String)];
        foreach (var old in Directory.GetFiles(folder).Where(f => !names.Contains(Path.GetFileName(f))))
        {
            File.Delete(old);
        }
        return names;
    }

    // what it creates stays in the first, at its own FormKeys; records inside others, which have no models of their own, stay out of the others
    private static List<IMod> Split(IMod plugin, HashSet<ModKey> there)
    {
        List<(IMajorRecord Record, HashSet<ModKey> Masters)> all =
            [.. plugin.EnumerateMajorRecords().Select(r => (r, r.EnumerateFormLinks().Select(l => l.FormKey).Append(r.FormKey).Where(k => !k.IsNull).Select(k => k.ModKey).ToHashSet()))];
        // one that needs a plugin the program is not shown would keep it from reading any
        var records = all.Where(r => r.Masters.IsSubsetOf(there)).ToList();
        if (records.Count == all.Count && records.SelectMany(r => r.Masters).Distinct().Count() <= MostMasters)
        {
            return [plugin];
        }
        var parts = new List<(IMod Mod, HashSet<ModKey> Masters)>();
        foreach (var (record, masters) in records.OrderByDescending(r => r.Record.FormKey.ModKey == plugin.ModKey))
        {
            var part = parts.FindIndex(p => p.Masters.Union(masters).Count() <= MostMasters);
            if (part < 0)
            {
                var name = parts.Count == 0 ? plugin.ModKey : ModKey.FromFileName($"{plugin.ModKey.Name} {parts.Count + 1}.esp");
                parts.Add((ModFactory.Activator(name, plugin.GameRelease), []));
                part = parts.Count - 1;
            }
            if (parts[part].Mod.TryGetTopLevelGroup(record.GetType()) is { } group)
            {
                group.AddUntyped(record);
                parts[part].Masters.UnionWith(masters);
            }
        }
        return [.. parts.Select(p => p.Mod)];
    }
}
