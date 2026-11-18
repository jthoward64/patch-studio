// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Coverage;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

/// <summary>Outfit keywords' coverage recipe on vendored outfits, with AND's and SexLab Aroused's keywords loaded.</summary>
public sealed class OutfitKeywordsCoverageTests
{
    private const string Recipe = "outfit:coverage";

    [Theory]
    [InlineData("cbbe")]
    [InlineData("3ba")]
    public void BootsGetNothingHoodsNoBottomAndArmorsTheirBottom(string body)
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, body);
        var session = Open(game);

        Suggested(session, outfits.Boots).ShouldBeEmpty();
        Suggested(session, outfits.Hood).ShouldNotContain(t => t.Contains("Bottom", StringComparison.Ordinal) || t.Contains("Skirt", StringComparison.Ordinal));
        Suggested(session, outfits.Guard).ShouldContain("outfit:AND_ArmorBottom");
        Suggested(session, outfits.Barbarian).ShouldContain("outfit:AND_ArmorBottom");
    }

    [Theory]
    [InlineData("cbbe")]
    [InlineData("3ba")]
    public void AFullCuirassIsAnArmorTop(string body)
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, body);
        var session = Open(game);

        Suggested(session, outfits.Guard).ShouldContain("outfit:AND_ArmorTop");
    }

    [Fact]
    public void AcceptingTheRecipeWritesTheFrameworksKeywordsToThePlugin()
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, "3ba");
        var session = Open(game);

        var replay = session.Do([new ApplyRecipe(Recipe, [outfits.Guard])]);
        var result = ExportRun.Write(session, ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false);

        replay.Problems.ShouldBeEmpty();
        result.Problems.ShouldBeEmpty();
        using var written = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        var keywords = written.Armors.Single(a => a.FormKey == outfits.Guard).Keywords!.Select(k => k.FormKey).ToList();
        keywords.ShouldContain(Keyword(game, "AND_ArmorTop"));
        keywords.ShouldContain(Keyword(game, "AND_ArmorBottom"));
    }

    [Fact]
    public void WithoutCoverageThereIsNoCoverageRecipeAndNoRays()
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, "3ba");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []), SessionOptions.Default);

        session.Modlist.Coverage.ShouldBeNull();
        session.Patchers.FindRecipe(Recipe).ShouldBeNull();
        Suggested(session, outfits.Guard).ShouldBeEmpty();
        CoverageDebug.Results(session, ListedRecord.Of(session, outfits.Guard), MaleFemaleGender.Female).ShouldBeEmpty();
    }

    [Fact]
    public void AQuietPatcherSuggestsNothingButItsAcceptedRecipeStillApplies()
    {
        using var game = new SkyrimMo2();
        var outfits = Outfits(game, "3ba");
        var modlist = game.Write();
        var session = SkyrimMo2.Open(modlist, new Project(modlist.Id, []), new SessionOptions(true, new HashSet<string> { "outfit" }));

        Suggested(session, outfits.Guard).ShouldBeEmpty();
        var replay = session.Do([new ApplyRecipe(Recipe, [outfits.Guard])]);

        replay.Problems.ShouldBeEmpty();
        replay.Traits[outfits.Guard].Keys.ShouldContain("outfit:AND_ArmorBottom");
    }

    private sealed record Worn(FormKey Boots, FormKey Hood, FormKey Guard, FormKey Barbarian);

    // the vendored Skyrim outfits on that body and the 3BA skeleton, with the frameworks' keyword plugins
    private static Worn Outfits(SkyrimMo2 game, string body)
    {
        Frameworks(game, "ANDD Female", "ANDD Male", "SLA");
        var race = SkyrimWearers.Race(game, body, "3ba");
        var mod = game.Mod("Outfits");
        return new Worn(
            SkyrimWearers.Outfit(game, mod, race, "executioner/boots_1.nif", BipedObjectFlag.Feet).FormKey,
            SkyrimWearers.Outfit(game, mod, race, "executioner/hood_1.nif", BipedObjectFlag.Hair).FormKey,
            SkyrimWearers.Outfit(game, mod, race, "guard/cuirassf_1.nif", BipedObjectFlag.Body).FormKey,
            SkyrimWearers.Outfit(game, mod, race, "barbarian/torsof_1.nif", BipedObjectFlag.Body).FormKey);
    }

    private static ProjectSession Open(SkyrimMo2 game)
    {
        var modlist = game.Write();
        return SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
    }

    private static List<string> Suggested(ProjectSession session, FormKey armor) =>
        [.. SuggestionStates.For(session.Patchers, session.Replay, [ListedRecord.Of(session, armor)], session.Modlist, TestContext.Current.CancellationToken).Where(s => s.Recipe.QualifiedName == Recipe).Select(s => s.Trait.QualifiedName)];

    private static FormKey Keyword(SkyrimMo2 game, string editorId)
    {
        using var plugin = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("MO2/mods/Advanced Nudity Detection/Advanced Nudity Detection.esp"), SkyrimRelease.SkyrimSE);
        return plugin.Keywords.Single(k => k.EditorID == editorId).FormKey;
    }

    // each keyword group's plugin, with the keywords at the IDs Outfit Keyword Tagger's catalogue gives them
    private static void Frameworks(SkyrimMo2 game, params string[] groups)
    {
        using var stream = BuiltPatchers.Get("outfit").GetType().Assembly.GetManifestResourceStream("Keywords.json")!;
        using var catalog = JsonDocument.Parse(stream);
        var plugins = new Dictionary<string, SkyrimMod>(StringComparer.OrdinalIgnoreCase);
        foreach (var group in catalog.RootElement.GetProperty("groups").EnumerateArray().Where(g => groups.Contains(g.GetProperty("name_en").GetString())))
        {
            foreach (var keyword in group.GetProperty("keywords").EnumerateArray())
            {
                var file = keyword.TryGetProperty("plugin", out var own) ? own.GetString()! : group.GetProperty("plugin").GetString()!;
                if (!plugins.TryGetValue(file, out var plugin))
                {
                    plugins[file] = plugin = game.Plugin(ModKey.FromFileName(file));
                }
                // groups share some keywords
                var key = new FormKey(plugin.ModKey, Convert.ToUInt32(keyword.GetProperty("formID").GetString(), 16));
                if (!plugin.Keywords.ContainsKey(key))
                {
                    plugin.Keywords.Add(new Keyword(key, SkyrimRelease.SkyrimSE) { EditorID = keyword.GetProperty("editorID").GetString() });
                }
            }
        }
    }
}
