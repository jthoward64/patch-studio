// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.BodySlide;

/// <summary>BodySlide's outfits as built into the modlist's output mod, outside any project.</summary>
public static class OutsideBuilds
{
    /// <param name="data">The modlist's data.</param>
    public static BodySlideBuilds Of(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var outputs = BodySlideData.Of(data).Outfits.GroupBy(o => o.Output, StringComparer.OrdinalIgnoreCase).ToList();
        var built = outputs.SelectMany(g => g.SelectMany(o => o.Files(false))).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var outputMod = built.SelectMany(data.Providers).Where(f => f.Source is DataFile).GroupBy(f => f.Installed.Layer.Name, StringComparer.OrdinalIgnoreCase)
            .MaxBy(g => g.Count())?.Key;
        List<BodySlideOutput> missing = [], shipped = [];
        foreach (var output in outputs)
        {
            var providers = output.SelectMany(o => o.Files(false)).Distinct(StringComparer.OrdinalIgnoreCase).SelectMany(data.Providers).ToList();
            if (providers.Count == 0)
            {
                missing.Add(Named(output));
            }
            else if (!providers.Exists(p => p.Source is DataFile && string.Equals(p.Installed.Layer.Name, outputMod, StringComparison.OrdinalIgnoreCase)))
            {
                shipped.Add(Named(output));
            }
        }
        List<string> leftovers = outputMod is null ? [] :
        [
            .. data.Loose.Files.Where(f => string.Equals(f.Layer.Name, outputMod, StringComparison.OrdinalIgnoreCase)
                    && f.Path.EndsWith(".nif", StringComparison.OrdinalIgnoreCase) && !built.Contains(f.Path))
                .Select(f => f.Path).Order(StringComparer.OrdinalIgnoreCase),
        ];
        return new(outputMod, missing, shipped, NoSource(outputs), leftovers) { Files = [.. built], Folders = [BodySlideData.FolderOf(data.Source.Release)] };
    }

    private static BodySlideOutput Named(IGrouping<string, Outfit> output) => new(output.Key, [.. output.Select(o => o.Id.Name)]);

    private static List<BodySlideOutput> NoSource(List<IGrouping<string, Outfit>> outputs) =>
        [.. outputs.SelectMany(g => g).Where(o => o.Mesh is null).Select(o => new BodySlideOutput(o.Output, [o.Id.Name]))];
}
