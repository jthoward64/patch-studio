// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins.Records;
using F = Mutagen.Bethesda.Fallout4;
using S = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Modlists.Bash;

/// <summary>The Bash tags of a modlist's plugins: those in each plugin's header, with those LOOT's masterlist suggests where their conditions hold, less
/// those it takes away.</summary>
public sealed partial class BashTags : ITagFacts
{
    private static readonly ConditionalWeakTable<GameData, BashTags> Read = [];

    private readonly GameData _data;
    private readonly MasterlistTags _masterlist;
    private readonly HashSet<string> _active;
    private readonly ConcurrentDictionary<string, uint?> _checksums = new(StringComparer.OrdinalIgnoreCase);

    private BashTags(GameData data)
    {
        _data = data;
        _masterlist = MasterlistTags.For(data.Source.Release);
        _active = data.LoadOrder.Active.Select(p => p.ModKey.FileName.String).ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Those of the modlist, kept while its data is.</summary>
    public static BashTags Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return Read.GetValue(data, d => new BashTags(d));
    }

    /// <summary>A plugin's tags.</summary>
    /// <param name="plugin">The plugin, whose header is read.</param>
    public IReadOnlySet<string> For(IModGetter plugin)
    {
        ArgumentNullException.ThrowIfNull(plugin);
        var description = plugin switch
        {
            S.ISkyrimModGetter skyrim => skyrim.ModHeader.Description,
            F.IFallout4ModGetter fallout => fallout.ModHeader.Description,
            _ => null,
        };
        var tags = description is not null && InHeader().Match(description) is { Success: true } found
            ? found.Groups[1].Value.Split(',').Select(t => t.Trim()).Where(t => t.Length > 0).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : [with(StringComparer.OrdinalIgnoreCase)];
        var (added, removed) = _masterlist.Of(plugin.ModKey.FileName, this);
        tags.UnionWith(added);
        tags.ExceptWith(removed);
        return tags;
    }

    bool ITagFacts.Exists(string path) => _data.TryGet(path, out _);

    bool ITagFacts.Active(string plugin) => _active.Contains(plugin);

    uint? ITagFacts.Checksum(string path) => _checksums.GetOrAdd(path, p => _data.LoosePath(p) is { } real && File.Exists(real) ? ChecksumOf(real) : null);

    private static uint ChecksumOf(string path)
    {
        using var file = File.OpenRead(path);
        return Crc32.Of(file);
    }

    [GeneratedRegex(@"\{\{BASH:([^}]*)\}\}")]
    private static partial Regex InHeader();
}
