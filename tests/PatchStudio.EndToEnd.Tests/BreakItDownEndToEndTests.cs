// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests;

public sealed class BreakItDownEndToEndTests
{
    [Fact]
    public void ARunMakesABreakdownRecipeForEachForgedItemThatExportsAsTheGameReadsItAndKeepsItsFormKeyOnARerun()
    {
        using var game = new SkyrimMo2();
        var forge = game.Master.Keywords.AddNew("CraftingSmithingForge");
        var smelter = new Keyword(new FormKey(game.Master.ModKey, 0x0A5CCE), SkyrimRelease.SkyrimSE) { EditorID = "CraftingSmelter" };
        game.Master.Keywords.Add(smelter);
        var steel = game.Master.MiscItems.AddNew("IngotSteel");
        var arms = game.Mod("Arms");
        var cuirass = arms.Armors.AddNew("SteelCuirass");
        var forged = arms.ConstructibleObjects.AddNew("RecipeSteelCuirass");
        forged.CreatedObject.SetTo(cuirass);
        forged.WorkbenchKeyword.SetTo(forge);
        forged.Items = [new ContainerEntry { Item = new ContainerItem { Item = steel.ToLink<IItemGetter>(), Count = 3 } }];
        var session = SkyrimMo2.Open(game.Write(), Project.New("P", null));
        var armor = session.Records.Kind("Armor");
        var ask = new SuggestionAsk([.. session.Patchers.Recipes.Where(r => r.Patcher.Id == "breakitdown")], Running: true);
        RecipeRun Run(string? again) => session.RunRecipes(session.Contexts(armor, session.Records.Catalog(armor).Records), ask, null, again, TestContext.Current.CancellationToken);

        var run = Run(null);
        session.Generate("b", new GeneratedStep("Break It Down", EspWriter.Id, new LayerRun("breakitdown:breakdown", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch), RecipeRuns.Actions([run])));
        session.ExportAs(ExportFormat.Plugin, game.Tree.Path("out"), "Out", zip: false).Problems.ShouldBeEmpty();

        using (var written = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE))
        {
            var breakdown = written.ConstructibleObjects.ShouldHaveSingleItem();
            (breakdown.EditorID, breakdown.WorkbenchKeyword.FormKey, breakdown.CreatedObject.FormKey, breakdown.CreatedObjectCount).ShouldBe(("BreakdownSteelCuirass", smelter.FormKey, steel.FormKey, (ushort?)2));
            breakdown.Items!.Select(i => (i.Item.Item.FormKey, i.Item.Count)).ShouldBe([(cuirass.FormKey, 1)]);
            var condition = breakdown.Conditions.ShouldHaveSingleItem().ShouldBeAssignableTo<IConditionFloatGetter>()!;
            (condition.Data.Function, condition.CompareOperator, condition.ComparisonValue).ShouldBe((Condition.Function.GetItemCount, CompareOperator.GreaterThanOrEqualTo, 1f));
        }
        var made = session.Project.Layers.Single(l => l.Id == "b").Created.ShouldHaveSingleItem();
        Run("b").Made.OfType<CreateRecord>().ShouldHaveSingleItem().Record.ShouldBe(made.Record);
    }

    [Fact]
    public void ARunBreaksAnItemDownIntoWhatItsRecipeTakesAsTheProjectLeavesIt()
    {
        using var game = new SkyrimMo2();
        var forge = game.Master.Keywords.AddNew("CraftingSmithingForge");
        game.Master.Keywords.Add(new Keyword(new FormKey(game.Master.ModKey, 0x0A5CCE), SkyrimRelease.SkyrimSE) { EditorID = "CraftingSmelter" });
        var steel = game.Master.MiscItems.AddNew("IngotSteel");
        var iron = game.Master.MiscItems.AddNew("IngotIron");
        var arms = game.Mod("Arms");
        var cuirass = arms.Armors.AddNew("SteelCuirass");
        var forged = arms.ConstructibleObjects.AddNew("RecipeSteelCuirass");
        forged.CreatedObject.SetTo(cuirass);
        forged.WorkbenchKeyword.SetTo(forge);
        forged.Items = [new ContainerEntry { Item = new ContainerItem { Item = steel.ToLink<IItemGetter>(), Count = 3 } }];
        var session = SkyrimMo2.Open(game.Write(), Project.New("P", null));
        var armor = session.Records.Kind("Armor");
        var ask = new SuggestionAsk([.. session.Patchers.Recipes.Where(r => r.Patcher.Id == "breakitdown")], Running: true);
        FormKey? Gives() => session.RunRecipes(session.Contexts(armor, session.Records.Catalog(armor).Records), ask, TestContext.Current.CancellationToken).Made
            .OfType<AddRule>().SelectMany(a => a.Rule.Changes).OfType<Contract.Edits.SetLink>()
            .SingleOrDefault(l => l.Link == Contract.Edits.RecordLink.CreatedObject)?.Value;

        Gives().ShouldBe(steel.FormKey);
        session.Do(
        [
            new AddRule(new Contract.Edits.Edit(forged.FormKey, new Contract.Edits.RemoveIngredient(steel.FormKey))),
            new AddRule(new Contract.Edits.Edit(forged.FormKey, new Contract.Edits.SetIngredient(iron.FormKey, 3))),
        ]).Problems.ShouldBeEmpty();
        Gives().ShouldBe(iron.FormKey);
    }

    [Fact]
    public void ARunBreaksDownAnItemByARecipeTheProjectMade()
    {
        using var game = new SkyrimMo2();
        var forge = game.Master.Keywords.AddNew("CraftingSmithingForge");
        game.Master.Keywords.Add(new Keyword(new FormKey(game.Master.ModKey, 0x0A5CCE), SkyrimRelease.SkyrimSE) { EditorID = "CraftingSmelter" });
        var steel = game.Master.MiscItems.AddNew("IngotSteel");
        var cuirass = game.Mod("Arms").Armors.AddNew("SteelCuirass");
        var session = SkyrimMo2.Open(game.Write(), Project.New("P", null));
        var armor = session.Records.Kind("Armor");
        var ask = new SuggestionAsk([.. session.Patchers.Recipes.Where(r => r.Patcher.Id == "breakitdown")], Running: true);
        List<ProjectAction> Made() => [.. session.RunRecipes(session.Contexts(armor, session.Records.Catalog(armor).Records), ask, TestContext.Current.CancellationToken).Made];
        var recipe = new FormKey(ProjectRecords.Plugin, 0x800);

        Made().ShouldBeEmpty();
        session.Do(
        [
            new CreateRecord("ConstructibleObject", recipe, "RecipeSteelCuirass"),
            new AddRule(new Contract.Edits.Edit(recipe, new Contract.Edits.SetLink(Contract.Edits.RecordLink.CreatedObject, cuirass.FormKey))),
            new AddRule(new Contract.Edits.Edit(recipe, new Contract.Edits.SetLink(Contract.Edits.RecordLink.WorkbenchKeyword, forge.FormKey))),
            new AddRule(new Contract.Edits.Edit(recipe, new Contract.Edits.SetIngredient(steel.FormKey, 3))),
        ]).Problems.ShouldBeEmpty();
        Made().OfType<AddRule>().SelectMany(a => a.Rule.Changes).OfType<Contract.Edits.SetLink>()
            .Single(l => l.Link == Contract.Edits.RecordLink.CreatedObject).Value.ShouldBe(steel.FormKey);
    }
}
