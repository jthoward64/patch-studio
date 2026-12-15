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
}
