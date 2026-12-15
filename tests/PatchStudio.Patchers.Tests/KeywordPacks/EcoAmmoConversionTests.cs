// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using Shouldly;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Patchers.Tests.KeywordPacks;

public sealed class EcoAmmoConversionTests
{
    [Fact]
    public void FillsAnEmptyConversionWithTheAmmoAndTheListItsWeaponsGiveNpcsAndSetsTheGlobalItsRecipeWaitsOn()
    {
        var game = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var eco = new Fallout4Mod(ModKey.FromFileName("Dank_ECO.esp"), Fallout4Release.Fallout4);
        var ammoMod = new Fallout4Mod(ModKey.FromFileName("Calibers.esp"), Fallout4Release.Fallout4);
        var recipesOn = new GlobalFloat(eco) { EditorID = "ECO_RecipeMod_W_AC", Data = 1 };
        var framework = new GlobalFloat(eco) { EditorID = "ECO_AmmoFramework_455Caliber", Data = 0 };
        eco.Globals.Add(recipesOn);
        eco.Globals.Add(framework);
        var empty = Conversion(eco, "mod_ECO_W_AC_455Caliber", "AC: .455 Conversion", null);
        var taken = Conversion(eco, "mod_ECO_W_AC_556mm", "AC: 5.56mm Conversion", game.Ammunitions.AddNew("Ammo556").FormKey);
        var recipe = eco.ConstructibleObjects.AddNew("co_mod_ECO_W_AC_455Caliber");
        recipe.CreatedObject.SetTo(empty.FormKey);
        recipe.Conditions.Add(Global(recipesOn));
        recipe.Conditions.Add(Global(framework));
        var rounds = ammoMod.Ammunitions.AddNew("Ammo455");
        var npcRounds = ammoMod.LeveledItems.AddNew("LL_Ammo455");
        var other = ammoMod.LeveledItems.AddNew("LL_Ammo455_Rare");
        foreach (var (id, list) in new[] { ("Webley", npcRounds), ("Enfield", npcRounds), ("Odd", other) })
        {
            var gun = ammoMod.Weapons.AddNew(id);
            gun.Ammo.SetTo(rounds);
            gun.NpcAddAmmoList.SetTo(list);
        }
        var modlist = new TestModlist(GameRelease.Fallout4, game, eco, ammoMod);
        var traits = BuiltPatchers.Open("packs", modlist).Traits.Where(t => t.Info.ExclusiveGroup == "ECO_AmmoConversion").ToList();
        var trait = traits.Single(t => t.Info.Name == "ECO_AmmoConversion_mod_ECO_W_AC_455Caliber");
        DeclaredTypes.ShouldCover(trait, modlist, game, eco, ammoMod);
        var shot = modlist.Context(rounds);

        traits.Select(t => t.Info.DisplayName).ShouldBe(["AC: .455 Conversion", "AC: 5.56mm Conversion"]);
        traits.Where(t => t.AppliesTo(shot)).Select(t => t.Info.DisplayName).ShouldBe(["AC: .455 Conversion"]);
        trait.AppliesTo(modlist.Context(npcRounds)).ShouldBeFalse();
        trait.IsPresent(shot).ShouldBeFalse();
        static ObjectModProperty Empty(string name) => new(name, ObjectModValueType.FormInt, ObjectModFunction.Set);
        trait.Expand(shot).ShouldBe(
        [
            new Edit(empty.FormKey, new DropObjectModProperties("Ammo")),
            new Edit(empty.FormKey, new AddObjectModProperty(Empty("Ammo") with { Form = rounds.FormKey })),
            new Edit(empty.FormKey, new DropObjectModProperties("NPCAmmoList")),
            new Edit(empty.FormKey, new AddObjectModProperty(Empty("NPCAmmoList") with { Form = npcRounds.FormKey })),
            new Edit(framework.FormKey, new SetField(RecordField.GlobalValue, 1)),
        ]);
        BuiltPatchers.Open("packs", new TestModlist(GameRelease.Fallout4, game, ammoMod)).Traits.ShouldNotContain(t => t.Info.ExclusiveGroup == "ECO_AmmoConversion");
        taken.ShouldNotBeNull();
    }

    private static WeaponModification Conversion(Fallout4Mod eco, string editorId, string name, FormKey? ammo)
    {
        var mod = new WeaponModification(eco) { EditorID = editorId, Name = name };
        foreach (var (property, form) in new[] { (Weapon.Property.NPCAmmoList, null), (Weapon.Property.Ammo, ammo) })
        {
            mod.Properties.Add(new ObjectModFormLinkIntProperty<Weapon.Property>
            {
                Property = property,
                Record = new FormLink<IFallout4MajorRecordGetter>(form ?? FormKey.Null),
                FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Set,
            });
        }
        eco.ObjectModifications.Add(mod);
        return mod;
    }

    private static ConditionFloat Global(GlobalFloat global) => new()
    {
        CompareOperator = CompareOperator.EqualTo,
        ComparisonValue = 1,
        Data = new FunctionConditionData { Function = Condition.Function.GetGlobalValue, ParameterOneRecord = new FormLink<IFallout4MajorRecordGetter>(global.FormKey) },
    };
}
