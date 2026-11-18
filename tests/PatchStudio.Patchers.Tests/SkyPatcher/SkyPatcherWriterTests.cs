// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherWriterTests
{
    [Fact]
    public void WritesOneLinePerRecordWithSkyPatchersShapesUnderTheGroupInAFileNamedForThePatchedPlugin()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var heavy = master.Keywords.AddNew("ArmorHeavy");
        var light = master.Keywords.AddNew("ArmorLight");
        var helmet = master.Armors.AddNew("Helmet");
        helmet.Name = "Helmet";
        helmet.Keywords = [heavy.ToLink()];
        var list = master.LeveledItems.AddNew("LL");
        var outfit = master.Outfits.AddNew("Outfit");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableArmorPatching=1\niEnableLeveledListPatching=2\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        static string Pipe(FormKey k) => $"Skyrim.esm|{k.ID:X}";
        Edit[] edits =
        [
            new Edit(helmet.FormKey, new RemoveKeyword(new KeywordForm(heavy.FormKey))),
            new Edit(helmet.FormKey, new AddKeyword(new KeywordForm(light.FormKey))),
            new Edit(helmet.FormKey, new AddNameTag(NameTagPosition.Prefix, "[L]")),
            new Edit(list.FormKey, new DistributeItem(helmet.FormKey, 3, 1)),
            new Edit(outfit.FormKey, new DistributeItem(helmet.FormKey)),
        ];
        var records = new IRecordContext[] { modlist.Context(helmet), modlist.Context(list), modlist.Context(outfit) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(helmet.FormKey, new SetName("Helm: Steel")), records[helmet.FormKey]).ShouldBeFalse();
        var result = writer.Write(new WriteRequest(edits, records, modlist, output.Root, "SLA - Skyrim", "SLA", master.ModKey));
        var ungrouped = writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Out"));

        const string Root = "SKSE/Plugins/SkyPatcher";
        result.Files.ShouldBe([$"{Root}/armor/SLA/Skyrim.esm.ini", $"{Root}/leveledList/SLA/Skyrim.esm.ini", $"{Root}/outfit/SLA/Skyrim.esm.ini"]);
        result.Problems.ShouldHaveSingleItem().ShouldStartWith("outfit: iEnableOutfitPatching");
        ungrouped.Files.ShouldBeEmpty();
        ungrouped.Problems.ShouldBe(["SkyPatcher writes a file per group and patched plugin"]);
        output.Lines($"{Root}/armor/SLA/Skyrim.esm.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"filterByArmors={Pipe(helmet.FormKey)}:keywordsToAdd={Pipe(light.FormKey)}:keywordsToRemove={Pipe(heavy.FormKey)}:fullName=~[L] Helmet~",
        ]);
        output.Lines($"{Root}/leveledList/SLA/Skyrim.esm.ini").Skip(1).ShouldBe([$"filterByLLs={Pipe(list.FormKey)}:addToLLs={Pipe(helmet.FormKey)}~3~1"]);
        output.Lines($"{Root}/outfit/SLA/Skyrim.esm.ini").Skip(1).ShouldBe([$"filterByOutfits={Pipe(outfit.FormKey)}:formsToAdd={Pipe(helmet.FormKey)}"]);
    }

    [Fact]
    public void WritesALocationsKeywordsAndNameAsSkyPatcherReadsThemBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var house = master.Keywords.AddNew("LocTypeHouse");
        var playerHouse = master.Keywords.AddNew("LocTypePlayerHouse");
        var home = master.Locations.AddNew("RiverwoodHome");
        home.Name = "Riverwood Home";
        home.Keywords = [house.ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableLocationPatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new Dictionary<FormKey, IRecordContext> { [home.FormKey] = modlist.Context(home) };
        Change[] changes = [new AddKeyword(new KeywordForm(playerHouse.FormKey)), new RemoveKeyword(new KeywordForm(house.FormKey)), new SetName("Lakeview Cottage")];
        Edit[] edits = [.. changes.Select(c => new Edit(home.FormKey, c))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Homes", "Homes", master.ModKey)).Problems.ShouldBeEmpty();

        const string File = "SKSE/Plugins/SkyPatcher/location/Homes/Skyrim.esm.ini";
        output.Lines(File).Skip(1).ShouldBe(
            [$"filterByLocations=Skyrim.esm|{home.FormKey.ID:X}:keywordsToAdd=Skyrim.esm|{playerHouse.FormKey.ID:X}:keywordsToRemove=Skyrim.esm|{house.FormKey.ID:X}:fullName=~Lakeview Cottage~"]);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.ExpandDeclared(modlist.Context(home)).Select(e => e.Change).ShouldBe(changes, ignoreOrder: true);
    }

    [Fact]
    public void WritesTheSlotsAnArmorGainsAndLoses()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var cuirass = master.Armors.AddNew("Cuirass");
        cuirass.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        var sword = master.Weapons.AddNew("Sword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableArmorPatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(cuirass), modlist.Context(sword) }.ToDictionary(r => r.FormKey);
        Edit[] edits = [new Edit(cuirass.FormKey, new AddBipedSlot(52)), new Edit(cuirass.FormKey, new RemoveBipedSlot(32))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(sword.FormKey, new AddBipedSlot(52)), records[sword.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, output.Root, "Slots", "Slots", master.ModKey)).Problems.ShouldBeEmpty();

        output.Lines("SKSE/Plugins/SkyPatcher/armor/Slots/Skyrim.esm.ini").Skip(1).ShouldBe(
            [$"filterByArmors=Skyrim.esm|{cuirass.FormKey.ID:X}:bipedSlotsToAdd=22:bipedSlotsToRemove=2"]);
    }
}
