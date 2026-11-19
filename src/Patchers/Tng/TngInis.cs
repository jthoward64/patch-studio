// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Tng;

/// <summary>An armor status a line gives: to one armor, or to every armor a plugin defines.</summary>
/// <param name="Status">The status.</param>
/// <param name="Source">The line.</param>
/// <param name="Armor">The armor; null for a plugin's.</param>
/// <param name="Plugin">The plugin, for a plugin's.</param>
/// <param name="Chosen">Whether the player chose it in game, which TNG keeps in its settings and gives whatever slots the armor takes.</param>
internal sealed record TngEntry(TngStatus Status, RuleSource Source, TngLoc? Armor, string? Plugin, bool Chosen = false)
{
    public bool NeedsBody => Status.NeedsBody && !Chosen;
}

/// <summary>What TNG reads about armors from its ini files and settings (Inis.cpp:426-453, 477-489).</summary>
internal sealed class TngInis
{
    private const string ArmorSection = "Armor";
    private const string SkinSection = "Skin";
    private const string ArmorStatusSection = "ArmorStatus";

    // looked up in this order, the first holding the armor deciding its status
    private readonly List<Dictionary<TngLoc, TngEntry>> _records = [];
    private readonly List<Dictionary<string, TngEntry>> _plugins = [];
    private readonly HashSet<TngLoc> _skinRecords = [];
    private readonly HashSet<string> _skinPlugins = [with(StringComparer.Ordinal)];

    /// <summary>Every status line, in the order looked up.</summary>
    public IReadOnlyList<TngEntry> Entries => [.. _records.SelectMany(r => r.Values), .. _plugins.SelectMany(p => p.Values)];

    public static TngInis Read(IModlistContext modlist)
    {
        var inis = new TngInis();
        var settings = inis.Records();
        if (modlist.FileExists(TngFramework.Settings) && modlist.IsLoose(TngFramework.Settings))
        {
            foreach (var entry in Section(IniFile.Read(modlist, TngFramework.Settings, keyOnly: false), ArmorStatusSection))
            {
                if (TngLoc.Parse(entry.Key) is { } loc && int.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index)
                    && index >= 0 && index < TngStatus.All.Count)
                {
                    settings.TryAdd(loc, new TngEntry(TngStatus.All[index], entry.Source, loc, null, Chosen: true));
                }
            }
        }
        var records = TngStatus.All.ToDictionary(s => s, _ => inis.Records());
        var plugins = TngStatus.All.Where(s => s.ModKey is not null).ToDictionary(s => s, _ => inis.Plugins());
        foreach (var file in TngFramework.Inis(modlist))
        {
            var sections = IniFile.Read(modlist, file, keyOnly: false);
            foreach (var entry in Section(sections, ArmorSection))
            {
                foreach (var status in TngStatus.All)
                {
                    if (Is(entry, status.RecordKey) && TngLoc.Parse(entry.Value!) is { } loc)
                    {
                        records[status].TryAdd(loc, new TngEntry(status, entry.Source, loc, null));
                    }
                    else if (status.ModKey is { } modKey && Is(entry, modKey))
                    {
                        var plugin = TngLoc.Unquoted(entry.Value!);
                        plugins[status].TryAdd(plugin, new TngEntry(status, entry.Source, null, plugin));
                    }
                }
            }
            foreach (var entry in Section(sections, SkinSection))
            {
                if (Is(entry, "SkinRecord") && TngLoc.Parse(entry.Value!) is { } loc)
                {
                    inis._skinRecords.Add(loc);
                }
                else if (Is(entry, "SkinMod"))
                {
                    inis._skinPlugins.Add(TngLoc.Unquoted(entry.Value!));
                }
            }
        }
        return inis;
    }

    /// <summary>Whether TNG takes the armor for a skin and leaves it be (Inis.cpp:469-474).</summary>
    public bool IsSkin(TngLoc armor) => _skinPlugins.Contains(armor.Plugin) || _skinRecords.Contains(armor);

    /// <summary>The line giving the armor its status, the body slot asked about only once a status needs it (Inis.cpp:477-489).</summary>
    /// <param name="armor">The armor.</param>
    /// <param name="hasBody">Whether it takes the body slot.</param>
    /// <returns>Null when no line does.</returns>
    public TngEntry? StatusOf(TngLoc armor, Func<bool> hasBody) =>
        _records.Select(r => r.GetValueOrDefault(armor)).Concat(_plugins.Select(p => p.GetValueOrDefault(armor.Plugin)))
            .OfType<TngEntry>().FirstOrDefault(e => !e.NeedsBody || hasBody());

    // keys and sections compare in any case, as SimpleIni's default does
    private static bool Is(IniEntry entry, string key) => entry.Value is not null && entry.Key.Equals(key, StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<IniEntry> Section(IReadOnlyList<IniSection> sections, string name) =>
        sections.Where(s => s.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).SelectMany(s => s.Entries);

    private Dictionary<TngLoc, TngEntry> Records()
    {
        var added = new Dictionary<TngLoc, TngEntry>();
        _records.Add(added);
        return added;
    }

    private Dictionary<string, TngEntry> Plugins()
    {
        var added = new Dictionary<string, TngEntry>(StringComparer.Ordinal);
        _plugins.Add(added);
        return added;
    }
}
