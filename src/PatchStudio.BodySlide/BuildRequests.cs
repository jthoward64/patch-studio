// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.BodySlide.Helper;
using PatchStudio.Core.Modlists;
using PatchStudio.Tools;
using PatchStudio.VirtualFolder;

namespace PatchStudio.BodySlide;

/// <summary>Outfits as PatchStudio's helper is asked for them.</summary>
internal static class BuildRequests
{
    private static readonly string Program = Path.Combine(AppContext.BaseDirectory, "PatchStudio.BodySlide.Helper" + (OperatingSystem.IsWindows() ? ".exe" : ""));

    /// <param name="helper">The helper; null for PatchStudio's own.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <param name="folder">The folder it starts in.</param>
    public static ToolCommand Helper(string? helper, IReadOnlyList<string> arguments, string folder) =>
        new(helper ?? Program, arguments, folder) { Environment = new Dictionary<string, string?> { [AppRuntime.Variable] = AppRuntime.Root } };

    /// <param name="data">The modlist's data.</param>
    /// <param name="output">The folder to write into, as if it were the data folder.</param>
    /// <param name="outfits">The outfits.</param>
    public static BuildRequest Of(GameData data, string output, IReadOnlyList<RequestedOutfit> outfits) =>
        new(data.Source.Release.ToCategory() == GameCategory.Fallout4, BodySlideData.FolderOf(data.Source.Release), output, outfits);

    /// <returns>Null when its slider set file is gone.</returns>
    public static RequestedOutfit? Of(GameData data, OutfitBuild build)
    {
        var outfit = build.Outfit;
        var project = $"{BodySlideData.FolderOf(data.Source.Release)}/SliderSets/{outfit.Id.File}";
        if (data.LoosePath(project) is null)
        {
            return null;
        }
        var files = outfit.Data.Concat(outfit.LinkedProjects).Concat(outfit.LinkedFiles).Prepend(outfit.Mesh!).Prepend(project).Select(f => (Path: f, Real: data.LoosePath(f))).Where(f => f.Real is not null)
            .DistinctBy(f => f.Path, StringComparer.OrdinalIgnoreCase).ToDictionary(f => f.Path, f => f.Real!);
        return new(outfit.Id.File, outfit.Id.Name, outfit.Output, files, build.Preset.Sliders.ToDictionary(s => s.Key, s => new RequestedSlider(s.Value.Small, s.Value.Big)), build.Zaps, build.Morphs);
    }
}
