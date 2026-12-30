// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;
using ObjectModProperty = PatchStudio.Contract.Edits.ObjectModProperty;

namespace PatchStudio.Patchers.Tests.RobCo;

public sealed class RobCoWriterTests
{
    [Theory]
    [InlineData("A, B.esp", false)]
    [InlineData("A+B.esp", true)]
    public void NamesOnlyPluginsItsLinesKeepWhole(string plugin, bool written)
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var odd = new Fallout4Mod(ModKey.FromFileName(plugin), Fallout4Release.Fallout4);
        var (vest, oddVest) = (master.Armors.AddNew("Vest"), odd.Armors.AddNew("OddVest"));
        var tag = odd.Keywords.AddNew("Tag");
        var mod = new WeaponModification(master) { EditorID = "Barrel" };
        master.ObjectModifications.Add(mod);
        var modlist = new TestModlist(GameRelease.Fallout4, master, odd);
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        bool Can(Fallout4MajorRecord record, Change change) => writer.CanExpress(new Edit(record.FormKey, change), modlist.Context(record));

        Can(oddVest, new SetField(RecordField.Weight, 2)).ShouldBe(written);
        Can(vest, new AddKeyword(new KeywordForm(tag.FormKey))).ShouldBe(written);
        Can(mod, new AddObjectModProperty(new ObjectModProperty("Ammo", ObjectModValueType.FormInt, ObjectModFunction.Set, 0, 0, tag.FormKey))).ShouldBe(written);
    }

    [Fact]
    public void WritesAFractionRoundedForAKeyReadAsAWholeNumberAndAsGivenForOneThatKeepsIt()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var gun = master.Weapons.AddNew("Gun");
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new Edit(gun.FormKey, new SetField(RecordField.Weight, 2.5)),
            new Edit(gun.FormKey, new SetField(RecordField.Value, 12.5)),
            new Edit(gun.FormKey, new SetField(RecordField.Damage, 5.4)),
        ];
        var records = new[] { modlist.Context(gun) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "SAKR"));

        output.Lines("F4SE/Plugins/RobCo_Patcher/weapon/SAKR/Fallout4.esm.ini")[1].Split(':').Skip(1).ShouldBe(["weight=2.5", "value=13", "attackDamage=5"], ignoreOrder: true);
    }

    [Fact]
    public void WritesOneLinePerRecordInItsTypesFolderUnderTheGroupInAFileNamedForThePatchedPlugin()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var old = master.Keywords.AddNew("Old");
        var added = master.Keywords.AddNew("New");
        var vest = master.Armors.AddNew("Vest");
        vest.Name = "Vest";
        vest.Keywords = [old.ToLink()];
        var gun = master.Weapons.AddNew("Gun");
        var list = master.LeveledItems.AddNew("LL");
        var chest = master.Containers.AddNew("Chest");
        var raider = master.Npcs.AddNew("Raider");
        var forms = master.FormLists.AddNew("Forms");
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableArmorPatching=1\niEnableLeveledListPatching = 1\n";
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new Edit(vest.FormKey, new AddKeyword(new KeywordForm(added.FormKey))),
            new Edit(vest.FormKey, new RemoveKeyword(new KeywordForm(old.FormKey))),
            new Edit(vest.FormKey, new SetField(RecordField.Weight, 2.5)),
            new Edit(vest.FormKey, new AddNameTag(NameTagPosition.Suffix, "[X]")),
            new Edit(list.FormKey, new DistributeItem(gun.FormKey, 5, 2)),
            new Edit(chest.FormKey, new DistributeItem(gun.FormKey, Count: 3)),
            new Edit(raider.FormKey, new DistributeItem(gun.FormKey)),
            new Edit(forms.FormKey, new AddToFormList(gun.FormKey)),
            new Edit(forms.FormKey, new RemoveFromFormList(vest.FormKey)),
        ];
        var records = new[] { vest, gun, list, chest, raider, (Fallout4MajorRecord)forms }.Select(modlist.Context).ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        static string Pipe(FormKey key) => $"Fallout4.esm|{key.ID:X}";

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(vest.FormKey, new SetField(RecordField.Value, 10)), records[vest.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(vest.FormKey, new AddKeyword(new RuntimeKeyword("Missing"))), records[vest.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(vest.FormKey, new SetName("A~B")), records[vest.FormKey]).ShouldBeFalse();
        var result = writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "SAKR"));

        const string Root = "F4SE/Plugins/RobCo_Patcher";
        result.Files.ShouldBe([$"{Root}/armor/SAKR/Fallout4.esm.ini", $"{Root}/formList/SAKR/Fallout4.esm.ini", $"{Root}/leveledList/SAKR/Fallout4.esm.ini", $"{Root}/npc/SAKR/Fallout4.esm.ini"]);
        result.Problems.Count.ShouldBe(2);
        result.Problems.ShouldContain(p => p is PatcherText && ((PatcherText)p).Text.StartsWith("npc: RobCo Patcher skips this folder, because iEnableNPCPatching is disabled", StringComparison.Ordinal));
        output.Lines($"{Root}/armor/SAKR/Fallout4.esm.ini").ShouldBe(
        [
            "// Written by PatchStudio",
            $"filterByArmors={Pipe(vest.FormKey)}:keywordsToAdd={Pipe(added.FormKey)}:keywordsToRemove={Pipe(old.FormKey)}:weight=2.5:fullName=~Vest [X]~",
        ]);
        output.Lines($"{Root}/leveledList/SAKR/Fallout4.esm.ini").Skip(1).ShouldBe(
        [
            $"filterByLLs={Pipe(list.FormKey)}:addToLLs={Pipe(gun.FormKey)}~5~2~0",
            $"filterByContainers={Pipe(chest.FormKey)}:addToContainers={Pipe(gun.FormKey)}~3",
        ]);
        output.Lines($"{Root}/npc/SAKR/Fallout4.esm.ini").Skip(1).ShouldBe([$"filterByNpcs={Pipe(raider.FormKey)}:objectsToAdd={Pipe(gun.FormKey)}=1"]);
        output.Lines($"{Root}/formList/SAKR/Fallout4.esm.ini").Skip(1).ShouldBe([$"filterByFormLists={Pipe(forms.FormKey)}:formsToRemove={Pipe(vest.FormKey)}:formsToAdd={Pipe(gun.FormKey)}"]);
    }

    [Fact]
    public void WritesAWeaponsRangesActionPointCostAndAmmunitionAsRobCoReadsThemBack()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var shells = master.Ammunitions.AddNew("Shells");
        var shotgun = master.Weapons.AddNew("Shotgun");
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableWeaponPatching=1\n";
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        var records = new[] { modlist.Context(shotgun) }.ToDictionary(r => r.FormKey);
        Edit[] edits =
        [
            new Edit(shotgun.FormKey, new SetField(RecordField.RangeMin, 64)),
            new Edit(shotgun.FormKey, new SetField(RecordField.RangeMax, 512)),
            new Edit(shotgun.FormKey, new SetField(RecordField.ActionPointCost, 25.5)),
            new Edit(shotgun.FormKey, new SetField(RecordField.BashDamage, 12)),
            new Edit(shotgun.FormKey, new SetLink(RecordLink.Ammo, shells.FormKey)),
        ];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(shotgun.FormKey, new SetLink(RecordLink.Ammo, null)), records[shotgun.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(shotgun.FormKey, new SetField(RecordField.Speed, 2)), records[shotgun.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Guns")).Problems.ShouldBeEmpty();

        const string File = "F4SE/Plugins/RobCo_Patcher/weapon/Guns/Fallout4.esm.ini";
        var line = output.Lines(File).Skip(1).ShouldHaveSingleItem();
        line.ShouldContain($"setNewAmmo=Fallout4.esm|{shells.FormKey.ID:X}");
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(records[shotgun.FormKey]).Select(e => e.Change)
            .ShouldBe(edits.Select(e => e.Change), ignoreOrder: true);
    }

    [Fact]
    public void WritesAttachPointsNamingRulesAndWorkbenchesAsRobCoReadsThemBack()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var muzzle = master.Keywords.AddNew("ap_gun_Muzzle");
        muzzle.Type = Keyword.TypeEnum.AttachPoint;
        var bench = master.Keywords.AddNew("WorkbenchWeapon");
        var naming = master.InstanceNamingRules.AddNew("dn_Armor");
        var suppressor = new WeaponModification(master) { EditorID = "Suppressor" };
        master.ObjectModifications.Add(suppressor);
        var vest = master.Armors.AddNew("Vest");
        vest.InstanceNaming.SetTo(naming);
        var recipe = master.ConstructibleObjects.AddNew("Recipe");
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableArmorPatching=1\niEnableConstructibleObjectPatching=1\niEnableObjectModificationPatching=1\n";
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(suppressor), modlist.Context(vest), modlist.Context(recipe) }.ToDictionary(r => r.FormKey);
        Edit[] edits =
        [
            new Edit(suppressor.FormKey, new SetLink(RecordLink.AttachPoint, muzzle.FormKey)),
            new Edit(vest.FormKey, new SetLink(RecordLink.InstanceNamingRule, null)),
            new Edit(recipe.FormKey, new SetLink(RecordLink.WorkbenchKeyword, bench.FormKey)),
        ];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "ECO")).Problems.ShouldBeEmpty();

        foreach (var folder in new[] { "objectModification", "armor", "constructibleObject" })
        {
            var file = $"F4SE/Plugins/RobCo_Patcher/{folder}/ECO/Fallout4.esm.ini";
            modlist.Files[file] = string.Join('\n', output.Lines(file));
        }
        var layer = BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem();
        foreach (var edit in edits)
        {
            layer.ExpandDeclared(records[edit.Target]).Select(e => e.Change).ShouldBe([edit.Change]);
        }
    }

    [Fact]
    public void WritesAWeaponModsKeywordsAsPropertiesRobCoReadsBackAndNoneForAnNpcMod()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var scope = master.Keywords.AddNew("dn_HasScope");
        var featured = master.Keywords.AddNew("FeaturedItem");
        var mod = new WeaponModification(master) { EditorID = "mod_Scope" };
        mod.Properties.Add(new ObjectModFormLinkIntProperty<Weapon.Property>
        {
            Property = Weapon.Property.Keywords,
            Record = new FormLink<IFallout4MajorRecordGetter>(scope.FormKey),
            FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Add,
        });
        var npcMod = new NpcModification(master) { EditorID = "mod_Bot" };
        master.ObjectModifications.Add(mod);
        master.ObjectModifications.Add(npcMod);
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableObjectModificationPatching=1\n";
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(mod), modlist.Context(npcMod) }.ToDictionary(r => r.FormKey);
        Edit[] edits =
        [
            new Edit(mod.FormKey, new RemoveKeyword(new KeywordForm(scope.FormKey))),
            new Edit(mod.FormKey, new AddKeyword(new KeywordForm(featured.FormKey))),
        ];
        using var output = new TempTree();

        records[mod.FormKey].Keywords.ShouldBe([scope.FormKey]);
        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(npcMod.FormKey, new AddKeyword(new KeywordForm(featured.FormKey))), records[npcMod.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "ECO")).Problems.ShouldBeEmpty();

        const string File = "F4SE/Plugins/RobCo_Patcher/objectModification/ECO/Fallout4.esm.ini";
        var line = output.Lines(File).Skip(1).ShouldHaveSingleItem();
        line.ShouldContain($"oModPropertiesToAdd=keywords~form~add~Fallout4.esm|{featured.FormKey.ID:X}");
        line.ShouldContain($"removeOModPropertiesForm=Fallout4.esm|{scope.FormKey.ID:X}");
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(records[mod.FormKey]).Select(e => e.Change)
            .ShouldBe(edits.Select(e => e.Change), ignoreOrder: true);
    }

    [Fact]
    public void WritesEcosEntryPointKeywordAndAttachParentSlotAsRobCoReadsThemBack()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var hasEntry = master.Keywords.AddNew("ECO_HasEntryPoint");
        var entry = master.Keywords.AddNew("ap_any_ECO_EE");
        var legendary = master.Keywords.AddNew("ap_Legendary");
        var vest = master.Armors.AddNew("Vest");
        vest.AttachParentSlots = [legendary.ToLink()];
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableArmorPatching=1\n";
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        var records = new[] { modlist.Context(vest) }.ToDictionary(r => r.FormKey);
        Edit[] edits =
        [
            new Edit(vest.FormKey, new AddKeyword(new KeywordForm(hasEntry.FormKey))),
            new Edit(vest.FormKey, new AddAttachParentSlot(entry.FormKey)),
            new Edit(vest.FormKey, new RemoveAttachParentSlot(legendary.FormKey)),
        ];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "ECO")).Problems.ShouldBeEmpty();

        const string File = "F4SE/Plugins/RobCo_Patcher/armor/ECO/Fallout4.esm.ini";
        output.Lines(File).Skip(1).ShouldBe(
        [
            $"filterByArmors=Fallout4.esm|{vest.FormKey.ID:X}:keywordsToAdd=Fallout4.esm|{hasEntry.FormKey.ID:X}"
                + $":attachParentSlotKeywordsToAdd=Fallout4.esm|{entry.FormKey.ID:X}:attachParentSlotKeywordsToRemove=Fallout4.esm|{legendary.FormKey.ID:X}",
        ]);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(records[vest.FormKey]).Select(e => e.Change)
            .ShouldBe(edits.Select(e => e.Change), ignoreOrder: true);
    }

    [Fact]
    public void FillsAnObjectModsEmptyAmmoPropertiesByNameAndAddsFilledOnesThatReadBack()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var shells = master.Ammunitions.AddNew("Shells");
        var shellList = master.LeveledItems.AddNew("LL_Shells");
        var conversion = new WeaponModification(master) { EditorID = "mod_ECO_W_AC_Shells" };
        foreach (var property in new[] { Weapon.Property.NPCAmmoList, Weapon.Property.Ammo })
        {
            conversion.Properties.Add(new ObjectModFormLinkIntProperty<Weapon.Property>
            {
                Property = property,
                Record = new FormLink<IFallout4MajorRecordGetter>(FormKey.Null),
                FunctionType = Mutagen.Bethesda.Fallout4.ObjectModProperty.FormLinkFunctionType.Set,
            });
        }
        master.ObjectModifications.Add(conversion);
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableObjectModificationPatching=1\n";
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        var records = new[] { modlist.Context(conversion) }.ToDictionary(r => r.FormKey);
        static PatchStudio.Contract.Edits.ObjectModProperty Empty(string name) => new(name, ObjectModValueType.FormInt, ObjectModFunction.Set);
        Edit[] edits =
        [
            new Edit(conversion.FormKey, new DropObjectModProperties("Ammo")),
            new Edit(conversion.FormKey, new AddObjectModProperty(Empty("Ammo") with { Form = shells.FormKey })),
            new Edit(conversion.FormKey, new DropObjectModProperties("NPCAmmoList")),
            new Edit(conversion.FormKey, new AddObjectModProperty(Empty("NPCAmmoList") with { Form = shellList.FormKey })),
        ];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(conversion.FormKey, new AddObjectModProperty(new("Ammo", ObjectModValueType.FormInt, ObjectModFunction.Set, 3, Form: shells.FormKey))), records[conversion.FormKey])
            .ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "ECO")).Problems.ShouldBeEmpty();

        const string File = "F4SE/Plugins/RobCo_Patcher/objectModification/ECO/Fallout4.esm.ini";
        output.Lines(File).Skip(1).ShouldBe(
        [
            $"filterByOMod=Fallout4.esm|{conversion.FormKey.ID:X}:removeOModProperties=npcaddammolist,ammo"
                + $":oModPropertiesToAdd=ammo~form~set~Fallout4.esm|{shells.FormKey.ID:X},npcaddammolist~form~set~Fallout4.esm|{shellList.FormKey.ID:X}",
        ]);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(records[conversion.FormKey]).Select(e => e.Change)
            .ShouldBe([new RemoveObjectModProperty(Empty("Ammo")), new RemoveObjectModProperty(Empty("NPCAmmoList")), .. edits.Select(e => e.Change).OfType<AddObjectModProperty>()], ignoreOrder: true);
    }

    [Fact]
    public void WritesTheSlotsAnArmorGainsAndLoses()
    {
        var master = new Fallout4Mod(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
        var vest = master.Armors.AddNew("Vest");
        vest.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([33]) };
        var modlist = new TestModlist(GameRelease.Fallout4, master);
        modlist.Files["F4SE/Plugins/RobCo_Patcher.ini"] = "[Patcher]\niEnableArmorPatching=1\n";
        var writer = BuiltPatchers.Open("robco", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(vest) }.ToDictionary(r => r.FormKey);
        Edit[] edits = [new Edit(vest.FormKey, new AddBipedSlot(41)), new Edit(vest.FormKey, new AddBipedSlot(45)), new Edit(vest.FormKey, new RemoveBipedSlot(33))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Slots")).Problems.ShouldBeEmpty();

        output.Lines("F4SE/Plugins/RobCo_Patcher/armor/Slots/Fallout4.esm.ini").Skip(1).ShouldBe(
            [$"filterByArmors=Fallout4.esm|{vest.FormKey.ID:X}:bipedSlotsToAdd=11,15:bipedSlotsToRemove=3"]);
    }
}
