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
/// <param name="Builds">The outfits.</param>
/// <param name="Print">Another once any of them would come out otherwise; empty for none.</param>
internal sealed record OutfitsBelow(IReadOnlyList<OutfitBuild> Builds, string Print)
{
    /// <param name="session">The project.</param>
    /// <param name="layer">The PGPatcher layer.</param>
    /// <param name="version">The BodySlide that builds them, as it tells its version; empty when there is none.</param>
    public static OutfitsBelow Of(ProjectSession session, string layer, string version)
    {
        List<RulesLayer> below = [.. session.Project.Enabled(session.LayerOrder).TakeWhile(l => l.Id != layer)];
        if (!below.Exists(l => l.Outfits is not null))
        {
            return new([], "");
        }
        var data = session.Records.Data;
        var builds = BuildPlan.Of(BodySlideData.Of(data), below, session.FilesOf).Builds;
        var recipes = new OutfitRecipes(data, version);
        var print = string.Join('\n', builds.AsParallel().AsOrdered().Select(b => $"{b.Outfit.Output}|{recipes.Of(b)}"));
        return new(builds, Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(print)))[..32]);
    }

    /// <summary>Those with files the mod has not, as a layer above replaced them there.</summary>
    /// <param name="built">What the mod has built.</param>
    public IReadOnlyList<OutfitBuild> Missing(BuiltMod built)
    {
        var there = built.Parts;
        return [.. Builds.Where(b => !there.TryGetValue(b.Outfit.Output, out var part) || !b.Files.All(part.Files.ContainsKey))];
    }
}
