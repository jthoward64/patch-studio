// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Health;

/// <summary>Materials and textures from mods that the game may not load or may draw wrong; reads each of them, so it runs when asked.</summary>
internal sealed class AssetsCheck : IHealthCheck
{
    private const int Shown = 5;

    public HealthCheckInfo Info { get; } = new("assets", Strings.CheckAssetsName, Strings.CheckAssetsDescription, Thorough: true, Kinds: new Dictionary<string, string>
    {
        ["JsonMaterial"] = Strings.KindAssetsJsonMaterial,
        ["LaterMaterial"] = Strings.KindAssetsLaterMaterial,
        ["BlendWithoutDecal"] = Strings.KindAssetsBlendWithoutDecal,
        ["MissingTexture"] = Strings.KindAssetsMissingTexture,
        ["TextureSize"] = Strings.KindAssetsTextureSize,
        ["DamagedCubemap"] = Strings.KindAssetsDamagedCubemap,
    });

    public bool Live => false;

    public HealthResult Run(HealthAsk ask)
    {
        ArgumentNullException.ThrowIfNull(ask);
        List<Finding> findings =
        [
            .. ask.Modlist.AssetFaults().GroupBy(f => (f.Problem, f.Mod)).OrderBy(g => g.Key.Problem).ThenBy(g => g.Key.Mod, StringComparer.CurrentCultureIgnoreCase)
                .Select(g => new Finding(
                    LevelOf(g.Key.Problem), g.Key.Problem.ToString(),
                    new PatcherText(Text(g.Key.Problem)(g.Count(), g.Key.Mod, Punctuation.Shortened([.. Listed(g)], Shown))),
                    [new ModSubject(g.Key.Mod), .. g.Select(f => new FileSubject(f.File))])),
        ];
        return new HealthResult(findings.Count == 0 ? Strings.CheckAssetsOk : Strings.CheckAssetsFound, findings);
    }

    // the game's own materials name missing textures, blend without being decals and, for the HUD, are JSON
    private static HealthLevel LevelOf(AssetProblem problem) => problem switch
    {
        AssetProblem.LaterMaterial or AssetProblem.TextureSize => HealthLevel.Problem,
        AssetProblem.JsonMaterial or AssetProblem.DamagedCubemap => HealthLevel.Warning,
        _ => HealthLevel.Info,
    };

    private static IEnumerable<string> Listed(IGrouping<(AssetProblem Problem, string Mod), AssetFault> faults) => faults.Key.Problem switch
    {
        AssetProblem.MissingTexture => faults.SelectMany(f => f.Details).Distinct(StringComparer.OrdinalIgnoreCase),
        AssetProblem.TextureSize or AssetProblem.LaterMaterial => faults.Select(f => Punctuation.Qualified(f.File, f.Details[0])),
        _ => faults.Select(f => f.File),
    };

    private static Func<object?, object?, object?, string> Text(AssetProblem problem) => problem switch
    {
        AssetProblem.JsonMaterial => Strings.FormatAssetsJsonMaterial,
        AssetProblem.LaterMaterial => Strings.FormatAssetsLaterMaterial,
        AssetProblem.BlendWithoutDecal => Strings.FormatAssetsBlendWithoutDecal,
        AssetProblem.MissingTexture => Strings.FormatAssetsMissingTexture,
        AssetProblem.TextureSize => Strings.FormatAssetsTextureSize,
        AssetProblem.DamagedCubemap => Strings.FormatAssetsDamagedCubemap,
        _ => throw new ArgumentOutOfRangeException(nameof(problem), problem, null),
    };
}
