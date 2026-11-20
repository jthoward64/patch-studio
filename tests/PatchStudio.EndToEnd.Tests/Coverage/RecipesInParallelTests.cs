// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.Coverage;

/// <summary>
/// Every built patcher's Recipes run over several armors measured on vendored meshes at once: each armor gets what it gets run alone in a session of its own,
/// and a second session gives the same actions in the same order.
/// </summary>
public sealed class RecipesInParallelTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void SakrsArmorsRunTogetherGetWhatEachGetsAloneInTheSameOrderEachTime(bool women)
    {
        MaleFemaleGender? sex = women ? MaleFemaleGender.Female : null;
        RecipeRun Open(Func<IReadOnlyList<FormKey>, IReadOnlyList<FormKey>> armors)
        {
            using var tree = new TempTree();
            var (session, all) = Fallout4Wearers.Open(tree, "cbbe", "zex", SakrCoverageTests.Keywords);
            return Run(session, armors(all), sex);
        }

        Check(Open, Fallout4Wearers.Meshes.Length, "sakr:");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OutfitKeywordsArmorsRunTogetherGetWhatEachGetsAloneInTheSameOrderEachTime(bool women)
    {
        MaleFemaleGender? sex = women ? MaleFemaleGender.Female : null;
        RecipeRun Open(Func<IReadOnlyList<FormKey>, IReadOnlyList<FormKey>> armors)
        {
            using var game = new SkyrimMo2();
            var all = Outfits(game);
            var modlist = game.Write();
            return Run(SkyrimMo2.Open(modlist, new Project(modlist.Id, [])), armors(all), sex);
        }

        Check(Open, 4, "outfit:");
    }

    // a run opened afresh for every armor, for each armor alone, and for them all again
    private static void Check(Func<Func<IReadOnlyList<FormKey>, IReadOnlyList<FormKey>>, RecipeRun> open, int armors, string patcher)
    {
        var together = Text(open(all => all));
        var alone = Enumerable.Range(0, armors).SelectMany(i => Text(open(all => [all[i]]))).Order(StringComparer.Ordinal);

        together.Order(StringComparer.Ordinal).ShouldBe(alone);
        Text(open(all => all)).ShouldBe(together);
        together.ShouldContain(a => a.StartsWith(patcher, StringComparison.Ordinal));
    }

    // every Recipe run with follow-ons
    private static RecipeRun Run(ProjectSession session, IReadOnlyList<FormKey> armors, MaleFemaleGender? sex) =>
        session.RunRecipes(
            [.. armors.Select(a => ListedRecord.Of(session, a))], RecipeGroups.Run(session.Patchers, [.. session.Patchers.Recipes], new Dictionary<string, GroupChoice>(), sex, followOns: true),
            TestContext.Current.CancellationToken);

    // each Trait applied to each record, by which Recipe, in the order the run's actions give them
    private static List<string> Text(RecipeRun run) =>
        [.. RecipeRuns.Actions([run]).SelectMany(a => a is ApplyTrait t ? t.Records.Select(r => $"{t.Trait} {t.Recipe} {r}") : [a.ToString()])];

    // the vendored Skyrim outfits on 3BA, with AND's and SexLab Aroused's keyword plugins
    private static IReadOnlyList<FormKey> Outfits(SkyrimMo2 game)
    {
        OutfitFrameworks.Load(game, "ANDD Female", "ANDD Male", "SLA");
        var race = SkyrimWearers.Race(game, "3ba", "3ba");
        var mod = game.Mod("Outfits");
        return
        [
            SkyrimWearers.Outfit(game, mod, race, "executioner/boots_1.nif", BipedObjectFlag.Feet).FormKey,
            SkyrimWearers.Outfit(game, mod, race, "executioner/hood_1.nif", BipedObjectFlag.Hair).FormKey,
            SkyrimWearers.Outfit(game, mod, race, "guard/cuirassf_1.nif", BipedObjectFlag.Body).FormKey,
            SkyrimWearers.Outfit(game, mod, race, "barbarian/torsof_1.nif", BipedObjectFlag.Body).FormKey,
        ];
    }
}
