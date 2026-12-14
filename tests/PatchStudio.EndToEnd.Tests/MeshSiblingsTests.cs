// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>The host's Copy From Mesh Siblings type, on armors sharing meshes with the outfit patcher's ANDD Traits.</summary>
public sealed class MeshSiblingsTests
{
    private const string Type = "host:mesh-siblings";

    private static readonly MeshSiblingsWords Words = new(
        "PatchStudio", new RecipeType(Type, "Copy From Mesh Siblings"), "From siblings", f => f, n => $"shared by {n}", (r, f) => $"{r}; disagree on {string.Join(", ", f)}");

    [Fact]
    public void CopiesWhatEverySiblingSayingAFactAgreesOnAndSaysWhichFactsTheyDisagreeOn()
    {
        using var game = new SkyrimMo2();
        var set = Armors.Add(game);
        var session = Open(game);
        session.Do([new ApplyTrait("outfit:AND_Bra", [set.First, set.Second]), new ApplyTrait("outfit:AND_Thong", [set.First]), new ApplyTrait("outfit:AND_Underwear", [set.Second])])
            .Problems.ShouldBeEmpty();

        var run = Run(session, set.Third);

        run.Suggestions.Select(s => (s.Trait.QualifiedName, s.Reason)).ShouldBe([("outfit:AND_Bra", "shared by 2; disagree on panties, pantiesSheer")]);
        Run(session, set.Apart).Suggestions.ShouldBeEmpty();
        session.Do(RecipeRuns.Actions([run])).Traits[set.Third].Keys.ShouldBe(["outfit:AND_Bra"]);
    }

    [Fact]
    public void LeavesAFactTheRecordAnswersInThatVocabularyAndOneTurnedOff()
    {
        using var game = new SkyrimMo2();
        var set = Armors.Add(game);
        var session = Open(game);
        session.Do([new ApplyTrait("outfit:AND_Bra", [set.First, set.Second]), new ApplyTrait("outfit:AND_Thong", [set.First, set.Second]), new ApplyTrait("outfit:AND_NipplePasties", [set.Third])])
            .Problems.ShouldBeEmpty();
        var type = RecipeRunType.Of(session.Patchers).Single(t => t.Id == Type);

        type.Settings.Select(s => s.Id).ShouldContain("fact:panties");
        Run(session, set.Third).Suggestions.Select(s => s.Trait.QualifiedName).ShouldBe(["outfit:AND_Thong"]);
        Run(session, set.Third, new Dictionary<string, object> { ["fact:panties"] = false }).Suggestions.ShouldBeEmpty();
    }

    [Fact]
    public void ReplacingTheGroupCopiesOverWhatTheRecordSaid()
    {
        using var game = new SkyrimMo2();
        var set = Armors.Add(game);
        var session = Open(game);
        session.Do([new ApplyTrait("outfit:AND_Bra", [set.First, set.Second]), new ApplyTrait("outfit:AND_NipplePasties", [set.Third])]).Problems.ShouldBeEmpty();
        var type = RecipeRunType.Of(session.Patchers).Single(t => t.Id == Type);
        var replace = RecipeGroups.Of(session.Patchers, type.Recipes).ToDictionary(g => g.Group, _ => GroupChoice.Replace);

        var run = session.RunRecipes(
            [ListedRecord.Of(session, set.Third)], type.Ask(session.Patchers, type.Recipes, replace, null, true, new Dictionary<string, object>()), TestContext.Current.CancellationToken);
        var replay = session.Do(RecipeRuns.Actions([run]));

        replay.Traits[set.Third].Keys.ShouldBe(["outfit:AND_Bra"]);
    }

    private static RecipeRun Run(ProjectSession session, FormKey armor, IReadOnlyDictionary<string, object>? settings = null)
    {
        var type = RecipeRunType.Of(session.Patchers).Single(t => t.Id == Type);
        return session.RunRecipes(
            [ListedRecord.Of(session, armor)], type.Ask(session.Patchers, type.Recipes, new Dictionary<string, GroupChoice>(), null, true, settings ?? new Dictionary<string, object>()),
            TestContext.Current.CancellationToken);
    }

    private static ProjectSession Open(SkyrimMo2 game)
    {
        var modlist = game.Write();
        return SkyrimMo2.Open(modlist, new Project(modlist.Id, []), SessionOptions.Default with { MeshSiblings = Words });
    }

    // three armors drawn from one addon, and one from another addon with a mesh of its own
    private sealed record Armors(FormKey First, FormKey Second, FormKey Third, FormKey Apart)
    {
        public static Armors Add(SkyrimMo2 game)
        {
            OutfitFrameworks.Load(game, "ANDD Female");
            var mod = game.Mod("Outfits");
            var shared = Addon(mod, "Shared", @"test\shared.nif");
            var own = Addon(mod, "Own", @"test\own.nif");
            return new Armors(Armor(mod, "First", shared), Armor(mod, "Second", shared), Armor(mod, "Third", shared), Armor(mod, "Apart", own));
        }

        private static ArmorAddon Addon(SkyrimMod mod, string name, string mesh)
        {
            var addon = mod.ArmorAddons.AddNew(name + "AA");
            addon.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
            addon.WorldModel = new GenderedItem<Model?>(null, new Model { File = mesh });
            return addon;
        }

        private static FormKey Armor(SkyrimMod mod, string name, ArmorAddon addon)
        {
            var armor = mod.Armors.AddNew(name);
            armor.Name = name;
            armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
            armor.Armature.Add(addon);
            return armor.FormKey;
        }
    }
}
