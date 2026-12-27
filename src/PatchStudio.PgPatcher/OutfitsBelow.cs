// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Security.Cryptography;
using System.Text;
using PatchStudio.BodySlide;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;

namespace PatchStudio.PgPatcher;

/// <summary>The outfits the layers below a PGPatcher layer have built, as it has to see them.</summary>
/// <param name="Builds">The outfits, with their recipes.</param>
internal sealed record OutfitsBelow(IReadOnlyList<(OutfitBuild Build, string Recipe)> Builds)
{
    /// <param name="session">The project.</param>
    /// <param name="layer">The PGPatcher layer.</param>
    public static OutfitsBelow Of(ProjectSession session, string layer)
    {
        List<RulesLayer> below = [.. session.Project.Enabled(session.LayerOrder).TakeWhile(l => l.Id != layer)];
        if (!below.Exists(l => l.Settings is OutfitChoices))
        {
            return new([]);
        }
        var data = session.Records.Data;
        var builds = BuildPlan.Of(BodySlideData.Of(data), below, session.FilesOf).Builds;
        var recipes = new OutfitRecipes(data);
        return new([.. builds.AsParallel().AsOrdered().Select(b => (b, recipes.Of(b)))]);
    }

    /// <summary>Another once any of them would come out otherwise, or one that failed is built; empty for none.</summary>
    /// <param name="built">What the mod has built.</param>
    public string Print(BuiltMod built)
    {
        if (Builds.Count == 0)
        {
            return "";
        }
        var there = built.Parts;
        var print = string.Join('\n', Builds.Select(b => $"{b.Build.Outfit.Output}|{b.Recipe}{(there.GetValueOrDefault(b.Build.Outfit.Output)?.Failed == b.Recipe ? "|failed" : "")}"));
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(print)))[..32];
    }

    /// <summary>Those with files the mod has not, as a layer above replaced them there.</summary>
    /// <param name="built">What the mod has built.</param>
    public IReadOnlyList<(OutfitBuild Build, string Recipe)> Missing(BuiltMod built)
    {
        var there = built.Parts;
        return [.. Builds.Where(b => !there.TryGetValue(b.Build.Outfit.Output, out var part) || !b.Build.Files.All(part.Files.ContainsKey))];
    }
}
