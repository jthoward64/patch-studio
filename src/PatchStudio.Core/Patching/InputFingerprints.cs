// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using PatchStudio.Core.Caching;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>Fingerprints of what runs read, as the modlist and the project's Edits stand.</summary>
internal static class InputFingerprints
{
    /// <summary>The file's mod and stamp; empty when absent.</summary>
    public static string File(ModlistContext modlist, string path) =>
        modlist.Data.Stamp(path) is { Stamp: { } at } ? $"{modlist.ModOf(path)}|{at.Length}|{at.Ticks}" : modlist.Data.TryGet(path, out _) ? $"{modlist.ModOf(path)}|archived" : "";

    // a listing of a folder's own files is named by the folder and this, which no file name holds
    private const string Shallow = "*";

    // what a modlist's data gives for a folder never changes, its stamps being those first seen
    private static readonly ConditionalWeakTable<GameData, ConcurrentDictionary<string, string>> Listed = [];

    /// <summary>What a listing is kept by.</summary>
    /// <param name="folder">The folder, normalised.</param>
    /// <param name="nested">Whether the files in folders under it count.</param>
    public static string ListingOf(string folder, bool nested) => nested ? folder : folder.Length == 0 ? Shallow : $"{folder}/{Shallow}";

    /// <summary>The files a listing gives.</summary>
    public static IEnumerable<string> FilesOf(ModlistContext modlist, string listing)
    {
        var (folder, nested) = FolderOf(listing);
        return modlist.Data.FilesUnder(folder, nested);
    }

    /// <summary>A hash of the files a listing gives, each with its mod and stamp.</summary>
    /// <param name="modlist">The modlist.</param>
    /// <param name="listing">The listing, as <see cref="ListingOf"/> names it.</param>
    public static string Listing(ModlistContext modlist, string listing) =>
        Listed.GetOrCreateValue(modlist.Data).GetOrAdd(listing, name =>
        {
            var files = FilesOf(modlist, name).Order(StringComparer.OrdinalIgnoreCase).ToList();
            return Hash(string.Join('\n', files.AsParallel().AsOrdered().Select(f => $"{f}|{File(modlist, f)}")));
        });

    /// <summary>The file as a run over the layers below sees it: the topmost one's that holds it, else the modlist's.</summary>
    public static string File(ModlistContext modlist, IReadOnlyList<LayerFiles> below, string path) =>
        below.LastOrDefault(l => l.List.ContainsKey(path)) is { } holds ? Held(holds.List[path]) : File(modlist, path);

    /// <summary>The listing as a run over the layers below sees it.</summary>
    public static string Listing(ModlistContext modlist, IReadOnlyList<LayerFiles> below, string listing)
    {
        var (folder, nested) = FolderOf(listing);
        var over = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (path, file) in below.SelectMany(l => l.List).Where(f => DataPath.IsUnder(f.Key, folder, nested)))
        {
            over[path] = Held(file);
        }
        var under = Listing(modlist, listing);
        return over.Count == 0 ? under : Hash(string.Join('\n', over.Select(f => $"{f.Key.ToUpperInvariant()}|{f.Value}").Prepend(under)));
    }

    private static string Held(LayerFile file) => $"layer|{file.Sha256}|{file.Written.Ticks}";

    private static (string Folder, bool Nested) FolderOf(string listing) =>
        listing.EndsWith(Shallow, StringComparison.Ordinal) ? (listing[..^Shallow.Length].TrimEnd('/'), false) : (listing, true);

    /// <summary>A hash of the game and each active plugin in order with its stamp, as the files stand now.</summary>
    public static string PluginsNow(GameData data) => Plugins(data, LoadOrderStamp.Of(data, 0));

    /// <summary>The same hash of the plugins as the data was read from them, which is what a run on it reads.</summary>
    public static string PluginsRead(GameData data) => Plugins(data, LoadOrderStamp.AsRead(data, 0));

    /// <summary>A hash of every plugin the load order lists, enabled or not, with its masters and why it cannot load.</summary>
    public static string PluginList(GameData data) =>
        Hash(string.Join('\n', data.LoadOrder.Plugins.Select(p => $"{p.ModKey.FileName}|{p.Enabled}|{p.Problem}|{p.Master?.FileName}|{string.Join(',', p.Masters.Select(m => m.FileName))}|{p.Header?.Light}|{p.Header?.Version}|{p.Header?.FormVersion}")));

    private static string Plugins(GameData data, string? stamp) => Hash(stamp ?? string.Join('\n', data.LoadOrder.Active.Select(p => p.ModKey.FileName)));

    /// <summary>Inputs of reading only these files, such as an import's.</summary>
    public static RunInputs OfFiles(ModlistContext modlist, IEnumerable<string> paths) =>
        RunInputs.None with { Files = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToDictionary(p => p, p => File(modlist, p), StringComparer.OrdinalIgnoreCase) };

    public static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
}
