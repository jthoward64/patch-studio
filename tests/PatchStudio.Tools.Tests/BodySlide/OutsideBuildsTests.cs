// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.BodySlide;
using PatchStudio.Core.Modlists;
using Shouldly;

namespace PatchStudio.Tests.BodySlide;

public sealed class OutsideBuildsTests
{
    private const string Root = "CalienteTools/BodySlide";

    private static readonly string[] Outputs = ["dress", "boots", "hat", "cape", "gone"];

    [Fact]
    public void ModsMostlyOfMeshesSeveralModsOutfitsBuildAreOutputsAndEachMeshIsMissingShippedOrLeftOver()
    {
        using var game = BodySlideGame.Make();
        static string Set(string name, string output, string source = "s.nif") =>
            $"""<SliderSetInfo version="1"><SliderSet name="{name}"><DataFolder>S</DataFolder><SourceFile>{source}</SourceFile><OutputPath>meshes</OutputPath><OutputFile>{output}</OutputFile><Shape target="S">S</Shape></SliderSet></SliderSetInfo>""";
        game.Files("Earlier", $"{Root}/SliderSets/hat.osp", Set("Hat", "hat"));
        game.Files("Cape Mod", $"{Root}/SliderSets/cape.osp", Set("Cape", "cape"));
        Weighted(game, "Cape Mod", "meshes/cape");
        game.Files("Gone Mod", $"{Root}/SliderSets/gone.osp", Set("Gone", "gone", "absent.nif"));
        Weighted(game, "Output", "meshes/dress");
        Weighted(game, "Output", "meshes/hat");
        game.Files("Output", "meshes/old_0.nif", "built long ago");
        game.Files("Output", "meshes/old.tri", "morphs");
        game.Files("Rewrites", "meshes/dress_0.nif", "rewritten");
        game.Files("Rewrites", "meshes/hat_0.nif", "rewritten");
        foreach (var other in new[] { "a", "b", "c", "d", "e" })
        {
            game.Files("Rewrites", $"meshes/{other}.nif", "rewritten");
        }

        var built = OutsideBuilds.Of(GameData.Load(game.Write().Open().Source));

        built.OutputMods.ShouldBe(["Output"]);
        built.BuiltMeshes.ShouldBe(["meshes/dress_0.nif", "meshes/dress_1.nif", "meshes/hat_0.nif", "meshes/hat_1.nif"], ignoreOrder: true);
        built.Missing.Select(o => $"{o.Output}: {string.Join(", ", o.Outfits)}").ShouldBe(["meshes/boots: Boots", "meshes/gone: Gone"], ignoreOrder: true);
        built.Shipped.Select(o => o.Output).ShouldBe(["meshes/cape"]);
        built.NoSource.Select(o => o.Outfits.Single()).ShouldBe(["Gone"]);
        built.Leftovers.ShouldBe(["meshes/old_0.nif"]);
        built.Files.ShouldBe([.. Outputs.SelectMany(o => new[] { $"meshes/{o}_0.nif", $"meshes/{o}_1.nif" })], ignoreOrder: true);
        built.Folders.ShouldBe([Root]);
    }

    [Fact]
    public void AModHoldingOneModsOutfitsIsNoOutputSoTheyAreShipped()
    {
        using var game = BodySlideGame.Make();
        Weighted(game, "Later", "meshes/dress");

        var built = OutsideBuilds.Of(GameData.Load(game.Write().Open().Source));

        (built.OutputMods.Count, built.Leftovers.Count, built.BuiltMeshes.Count).ShouldBe((0, 0, 0));
        built.Missing.Select(o => o.Output).ShouldBe(["meshes/boots"]);
        built.Shipped.Select(o => o.Output).ShouldBe(["meshes/dress"]);
    }

    // the mesh for each end of the weight slider, as Skyrim's outfits build
    private static void Weighted(SkyrimMo2 game, string mod, string output)
    {
        game.Files(mod, $"{output}_0.nif", "thin");
        game.Files(mod, $"{output}_1.nif", "fat");
    }
}
