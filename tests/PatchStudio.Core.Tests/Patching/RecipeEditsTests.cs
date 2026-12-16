// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class RecipeEditsTests
{
    [Fact]
    public void ARecipesItemsAndConditionsAreReadAndChangedAsEditsLeaveThem()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var (iron, leather, steel) = (master.MiscItems.AddNew("Iron"), master.MiscItems.AddNew("Leather"), master.MiscItems.AddNew("Steel"));
        var option = new GlobalShort(master) { EditorID = "Option" };
        master.Globals.Add(option);
        var recipe = master.ConstructibleObjects.AddNew("Recipe");
        recipe.Items =
        [
            new ContainerEntry { Item = new ContainerItem { Item = iron.ToLink<IItemGetter>(), Count = 1 } },
            new ContainerEntry { Item = new ContainerItem { Item = leather.ToLink<IItemGetter>(), Count = 2 } },
            new ContainerEntry { Item = new ContainerItem { Item = iron.ToLink<IItemGetter>(), Count = 2 } },
        ];
        var data = new GetGlobalValueConditionData();
        data.Global.Link.SetTo(option.FormKey);
        recipe.Conditions.Add(new ConditionFloat { CompareOperator = CompareOperator.EqualTo, ComparisonValue = 1, Data = data, Flags = Condition.Flag.OR });
        recipe.Conditions.Add(new ConditionFloat { CompareOperator = CompareOperator.LessThan, ComparisonValue = 6, Data = new GetCurrentTimeConditionData() });
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        EffectiveContext Of(params Change[] changes) => EffectiveContext.Of(modlist.Context(recipe), [.. changes.Select(c => new Edit(recipe.FormKey, c))], modlist);
        var optioned = new RecordCondition("GetGlobalValue", option.FormKey, "EqualTo", 1, Or: true);
        var evening = new RecordCondition("GetCurrentTime", null, "LessThan", 6);

        var read = Of();
        read.Ingredients.ShouldBe([new(iron.FormKey, 1), new(leather.FormKey, 2), new(iron.FormKey, 2)]);
        read.Conditions!.Select(c => c.Unplaced()).ShouldBe([optioned, evening]);
        read.Conditions!.Select(c => c.Source).ShouldBe([0, 1]);

        var changed = Of(new SetIngredient(iron.FormKey, 4), new RemoveIngredient(leather.FormKey), new SetIngredient(steel.FormKey, 1),
            new RemoveCondition(optioned), new AddCondition(optioned with { Value = 0 }, First: true), new AddCondition(evening));
        changed.Ingredients.ShouldBe([new(iron.FormKey, 4), new(steel.FormKey, 1)]);
        changed.Conditions.ShouldBe([optioned with { Value = 0 }, evening with { Source = 1 }, evening]);
        Of(new RemoveCondition(evening)).Conditions!.Select(c => c.Unplaced()).ShouldBe([optioned]);
        Of(new ReplaceLinks(option.FormKey, steel.FormKey), new ReplaceLinks(iron.FormKey, steel.FormKey)).ShouldSatisfyAllConditions(
            r => r.Ingredients.ShouldBe([new(steel.FormKey, 1), new(leather.FormKey, 2), new(steel.FormKey, 2)]),
            r => r.Conditions![0].Parameter.ShouldBe(steel.FormKey));
        ChangeParts.Of(new SetIngredient(iron.FormKey, 4)).ShouldBe(ChangeParts.Of(new RemoveIngredient(iron.FormKey)));
    }
}
