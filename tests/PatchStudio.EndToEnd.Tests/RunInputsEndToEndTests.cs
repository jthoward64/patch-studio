// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Export;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

/// <summary>A Recipe run's layer going stale as the KID rule files installed for the types it read change.</summary>
public sealed class RunInputsEndToEndTests
{
    [Fact]
    public void AChangedInstalledKidFileForArmorStalesAnArmorRunThroughItsFilesWhileOneForWeaponsOrOneLeftUnreadDoesNot()
    {
        using var game = new SkyrimMo2("ArmorTag", "WeaponTag");
        var armory = game.Mod("Armory");
        var cuirass = armory.Armors.AddNew("IronCuirass");
        armory.Weapons.AddNew("IronSword");
        game.Files("Armor Rules", "Armor_KID.ini", "Keyword = ArmorTag|Armor|*Cuirass\n");
        game.Files("Weapon Rules", "Weapon_KID.ini", "Keyword = WeaponTag|Weapon|*Sword\n");
        var modlist = game.Write();
        var reading = new FakePatcher("reading", [], [new FakeRecipe("reads", _ => [], recordTypes: new HashSet<string> { "Armor" })]);
        IReadOnlyList<IPatcher> patchers = [BuiltPatchers.Get("kid"), reading];
        ProjectSession Open(Project project) => new(GameData.Load(modlist.Open().Source), project, game.Tree.Path("project"), patchers);
        Project Generated(Project project)
        {
            var session = Open(project);
            var run = session.RunRecipes(
                session.Resolved([cuirass.FormKey]), new SuggestionAsk([.. session.Patchers.Recipes], Running: true), TestContext.Current.CancellationToken);
            run.Inputs.Below.ShouldNotBeNull().Types.ShouldBe(["Armor"]);
            var version = RecipeRunType.Of(session.Patchers).Single(t => t.Id == RecipeRunType.SuggestionsId).Version;
            session.Generate("run", new GeneratedStep(
                "Run", EspWriter.Id, new LayerRun(RecipeRunType.SuggestionsId, version, new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = run.Inputs }, []));
            return session.Project;
        }
        var read = Generated(Project.New("P", null));
        var unread = Generated(Project.New("P", null) with { PluginsOnly = true });
        Open(read).StalenessOf("run").Stale.ShouldBeFalse();
        Open(unread).StalenessOf("run").Stale.ShouldBeFalse();

        game.Files("Weapon Rules", "Weapon_KID.ini", "Keyword = WeaponTag|Weapon|*Sword,*Dagger\n");
        Open(read).StalenessOf("run").Stale.ShouldBeFalse();

        game.Files("Armor Rules", "Armor_KID.ini", "Keyword = ArmorTag|Armor|*Cuirass,*Helmet\n");
        Open(read).StalenessOf("run").Reasons.ShouldBe([StaleReason.Files]);
        Open(unread).StalenessOf("run").Stale.ShouldBeFalse();
    }
}
