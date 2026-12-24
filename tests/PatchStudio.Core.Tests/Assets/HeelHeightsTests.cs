// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using NiflySharp;
using NiflySharp.Blocks;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class HeelHeightsTests
{
    [Theory]
    [InlineData("Height=13.1", 13.1f)]
    [InlineData("height = 8.2\r\n", 8.2f)]
    [InlineData("; a comment\nHeight=11", 11f)]
    [InlineData("Height=6,5", 6.5f)]
    public void AHeightLineIsReadAsTheHighHeelsSystemReadsIt(string text, float height) =>
        HeelHeights.Height(text)!.Value.ShouldBe(height, tolerance: 1e-4f);

    [Theory]
    [InlineData("Scale=2")]
    [InlineData("SoleHeight=3")]
    [InlineData("Height=tall")]
    public void TextWithoutAHeightHasNone(string text) => HeelHeights.Height(text).ShouldBeNull();

    [Fact]
    public void JsonOfAnotherShapeIsPassedOverAndTheRestStillRead()
    {
        using var tree = new TempTree();
        new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4).WriteToBinary(Path.Combine(tree.Dir("game/Data"), "Fallout4.esm"));
        tree.File("plugins.txt", "*Fallout4.esm\n");
        tree.File("game/Data/F4SE/Plugins/HHS/array.json", "[1]");
        tree.File("game/Data/F4SE/Plugins/HHS/more/nested.json", """{ "a": [{ "key": "Shoes/Flats.nif", "value": 1 }] }""");
        tree.File("game/Data/F4SE/Plugins/HHS/mixed.json", """
            {
              "Fallout4.esm": [
                { "key": 5, "value": 1 },
                { "formid": -1, "value": 1 },
                { "formid": 1.5, "value": 1 },
                { "formid": 2048, "gender": 0.5, "value": 1 },
                { "key": "Shoes\\Heels.nif", "value": 7.5 }
              ]
            }
            """);
        var data = GameData.Load(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt")));
        var session = new ProjectSession(data, Project.Of([]), tree.Path("project"), []);

        new HeelHeights(session).JsonText().ShouldBe($"Meshes/Shoes/Heels.nif={BitConverter.SingleToInt32Bits(7.5f):x}");
    }

    [Theory]
    [InlineData("""[{"name":"NPC","pos":[0,0,4]}]""", 4f)]
    [InlineData("""[{"name":1,"pos":[0,0,4]}]""", null)]
    [InlineData("""[{"name":"NPC","pos":4}]""", null)]
    [InlineData("""[{"name":"NPC","pos":[0,0,"4"]}]""", null)]
    public void AMeshsRootOffsetOfAnotherShapeLiftsNothing(string text, float? lift)
    {
        var nif = new NifFile();
        nif.Create(NiVersion.GetSSE(), withRootNode: true);
        nif.AddBlock(new NiStringExtraData { Name = new NiStringRef("SDTA"), StringData = new NiStringRef(text) });

        HeelHeights.Lift(nif).ShouldBe(lift);
    }
}
