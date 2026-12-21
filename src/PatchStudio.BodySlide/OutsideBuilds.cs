// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.BodySlide;

/// <summary>BodySlide's outfits as built into the modlist's output mods, outside any project.</summary>
public static class OutsideBuilds
{
    // other mods whose slider sets a mod holds built meshes of, at least, for it to be an output rather than a mod shipping one mod's outfits
    private const int OutputOf = 2;

    // the share of its meshes an output mod's built ones make up at least, past a mod rewriting every mod's meshes
    private const double MostlyBuilt = .5;

    /// <param name="data">The modlist's data.</param>
    public static BodySlideBuilds Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var bodySlide = BodySlideData.Of(data);
        var outputs = bodySlide.Outfits.GroupBy(o => o.Output, StringComparer.OrdinalIgnoreCase).ToList();
        var built = outputs.SelectMany(g => g.SelectMany(o => o.Files(false))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var holders = outputs.SelectMany(g => g)
            .SelectMany(o => o.Files(false).Select(f => (File: f, Holder: LooseWinner(data, f), Sets: ModOf(data, $"{bodySlide.Folder}/SliderSets/{o.Id.File}"))))
            .Where(h => h.Holder is not null && !string.Equals(h.Holder, h.Sets, StringComparison.OrdinalIgnoreCase)).ToList();
        var meshes = data.Loose.Files.Where(f => f.Path.EndsWith(".nif", StringComparison.OrdinalIgnoreCase))
            .GroupBy(f => f.Layer.Name, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.Count(), StringComparer.OrdinalIgnoreCase);
        List<string> outputMods =
        [
            .. holders.GroupBy(h => h.Holder!, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Select(h => h.Sets).Distinct(StringComparer.OrdinalIgnoreCase).Count() >= OutputOf
                    && g.Select(h => h.File).Distinct(StringComparer.OrdinalIgnoreCase).Count() >= MostlyBuilt * meshes.GetValueOrDefault(g.Key))
                .OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase).Select(g => g.Key),
        ];
        var isOutput = outputMods.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var builtMeshes = built.Where(f => LooseHolders(data, f).Any(isOutput.Contains)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        List<BodySlideOutput> missing = [], shipped = [];
        foreach (var output in outputs)
        {
            var files = output.SelectMany(o => o.Files(false)).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            if (!files.Exists(f => data.TryGet(f, out _)))
            {
                missing.Add(Named(output));
            }
            else if (!files.Exists(builtMeshes.Contains))
            {
                shipped.Add(Named(output));
            }
        }
        List<string> leftovers =
        [
            .. data.Loose.Files.Where(f => isOutput.Contains(f.Layer.Name) && f.Path.EndsWith(".nif", StringComparison.OrdinalIgnoreCase) && !built.Contains(f.Path))
                .Select(f => f.Path).Order(StringComparer.OrdinalIgnoreCase),
        ];
        var builders = outputs.SelectMany(g => g).SelectMany(o => o.Files(false).Select(f => (File: f, Set: new BodySlideSet(o.Id.File, o.Id.Name))))
            .GroupBy(b => b.File, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => (IReadOnlyList<BodySlideSet>)[.. g.Select(b => b.Set)], StringComparer.OrdinalIgnoreCase);
        return new(outputMods, missing, shipped, NoSource(outputs), leftovers)
        {
            Files = [.. built],
            Folders = [BodySlideData.FolderOf(data.Source.Release)],
            Builders = builders,
            BuiltMeshes = builtMeshes,
        };
    }

    // the mod whose loose file the game uses, null when an archive or nothing gives it
    private static string? LooseWinner(GameData data, string path) =>
        data.TryGet(path, out var file) && file.Source is DataFile ? file.Installed.Layer.Name : null;

    // every mod giving the file loose, whether or not the game uses its copy
    private static IEnumerable<string> LooseHolders(GameData data, string path) =>
        data.Providers(path).Where(f => f.Source is DataFile).Select(f => f.Installed.Layer.Name);

    private static string? ModOf(GameData data, string path) => data.TryGet(path, out var file) ? file.Installed.Layer.Name : null;

    private static BodySlideOutput Named(IGrouping<string, Outfit> output) => new(output.Key, [.. output.Select(o => o.Id.Name)]);

    private static List<BodySlideOutput> NoSource(List<IGrouping<string, Outfit>> outputs) =>
        [.. outputs.SelectMany(g => g).Where(o => o.Mesh is null).Select(o => new BodySlideOutput(o.Output, [o.Id.Name]))];
}
