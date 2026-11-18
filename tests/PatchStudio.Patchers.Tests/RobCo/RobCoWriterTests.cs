// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.RobCo;

public sealed class RobCoWriterTests
{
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
        ];
        var records = new[] { vest, gun, list, chest, raider, (Fallout4MajorRecord)forms }.Select(modlist.Context).ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        static string Pipe(FormKey key) => $"Fallout4.esm|{key.ID:X}";

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(vest.FormKey, new SetField(RecordField.Value, 10)), records[vest.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(vest.FormKey, new AddKeyword(new RuntimeKeyword("Missing"))), records[vest.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(vest.FormKey, new SetName("A~B")), records[vest.FormKey]).ShouldBeFalse();
        var result = writer.Write(new WriteRequest(edits, records, modlist, output.Root, "SAKR - Fallout4", "SAKR", master.ModKey));

        const string Root = "F4SE/Plugins/RobCo_Patcher";
        result.Files.ShouldBe([$"{Root}/armor/SAKR/Fallout4.esm.ini", $"{Root}/formList/SAKR/Fallout4.esm.ini", $"{Root}/leveledList/SAKR/Fallout4.esm.ini", $"{Root}/npc/SAKR/Fallout4.esm.ini"]);
        result.Problems.Count.ShouldBe(2);
        result.Problems.ShouldContain(p => p.StartsWith("npc: iEnableNPCPatching", StringComparison.Ordinal));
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
        output.Lines($"{Root}/formList/SAKR/Fallout4.esm.ini").Skip(1).ShouldBe([$"filterByFormLists={Pipe(forms.FormKey)}:formsToAdd={Pipe(gun.FormKey)}"]);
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
            new Edit(shotgun.FormKey, new SetLink(RecordLink.Ammo, shells.FormKey)),
        ];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(shotgun.FormKey, new SetLink(RecordLink.Ammo, null)), records[shotgun.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(shotgun.FormKey, new SetField(RecordField.Speed, 2)), records[shotgun.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Guns", "Guns", master.ModKey)).Problems.ShouldBeEmpty();

        const string File = "F4SE/Plugins/RobCo_Patcher/weapon/Guns/Fallout4.esm.ini";
        var line = output.Lines(File).Skip(1).ShouldHaveSingleItem();
        line.ShouldContain($"setNewAmmo=Fallout4.esm|{shells.FormKey.ID:X}");
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        BuiltPatchers.Open("robco", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(records[shotgun.FormKey]).Select(e => e.Change)
            .ShouldBe(edits.Select(e => e.Change), ignoreOrder: true);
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
        writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Slots", "Slots", master.ModKey)).Problems.ShouldBeEmpty();

        output.Lines("F4SE/Plugins/RobCo_Patcher/armor/Slots/Fallout4.esm.ini").Skip(1).ShouldBe(
            [$"filterByArmors=Fallout4.esm|{vest.FormKey.ID:X}:bipedSlotsToAdd=11,15:bipedSlotsToRemove=3"]);
    }
}
