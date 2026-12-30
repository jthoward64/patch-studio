// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

public sealed class SkyPatcherWriterTests
{
    [Fact]
    public void WritesOneLinePerRecordWithSkyPatchersShapesUnderItsNameInAFileNamedForThePatchedPlugin()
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
        var result = writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "SLA"));

        const string Root = "SKSE/Plugins/SkyPatcher";
        result.Files.ShouldBe([$"{Root}/armor/SLA/Skyrim.esm.ini", $"{Root}/leveledList/SLA/Skyrim.esm.ini", $"{Root}/outfit/SLA/Skyrim.esm.ini"]);
        result.Problems.ShouldHaveSingleItem().ShouldBeOfType<PatcherText>().Text.ShouldStartWith("outfit: SkyPatcher skips this folder, because iEnableOutfitPatching is disabled");
        output.Lines($"{Root}/armor/SLA/Skyrim.esm.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"filterByArmors={Pipe(helmet.FormKey)}:keywordsToAdd={Pipe(light.FormKey)}:keywordsToRemove={Pipe(heavy.FormKey)}:fullName=~[L] Helmet~",
        ]);
        output.Lines($"{Root}/leveledList/SLA/Skyrim.esm.ini").Skip(1).ShouldBe([$"filterByLLs={Pipe(list.FormKey)}:addToLLs={Pipe(helmet.FormKey)}~3~1"]);
        output.Lines($"{Root}/outfit/SLA/Skyrim.esm.ini").Skip(1).ShouldBe([$"filterByOutfits={Pipe(outfit.FormKey)}:formsToAdd={Pipe(helmet.FormKey)}"]);
    }

    [Fact]
    public void WritesAnNpcsHeightAndWeightAsSkyPatcherReadsThemBackAndANonNumberChangesNothing()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var lydia = master.Npcs.AddNew("Lydia");
        lydia.Height = 1f;
        var hermit = master.Npcs.AddNew("Hermit");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableNPCPatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new Dictionary<FormKey, IRecordContext> { [lydia.FormKey] = modlist.Context(lydia) };
        Change[] changes = [new SetField(RecordField.Height, 1.05), new SetField(RecordField.Weight, 60)];
        Edit[] edits = [.. changes.Select(c => new Edit(lydia.FormKey, c))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Heights")).Problems.ShouldBeEmpty();

        const string File = "SKSE/Plugins/SkyPatcher/npc/Heights/Skyrim.esm.ini";
        modlist.Files[File] = string.Join('\n', [.. output.Lines(File), $"filterByNpcs=Skyrim.esm|{hermit.FormKey.ID:X}:height=tall"]);
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.ExpandDeclared(modlist.Context(lydia)).Select(e => e.Change).ShouldBe(changes, ignoreOrder: true);
        layer.ExpandDeclared(modlist.Context(hermit)).ShouldBeEmpty();
    }

    [Fact]
    public void WritesAFractionRoundedForAKeyReadAsAWholeNumberAndAsGivenForOneThatKeepsIt()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var (helmet, sword, arrow) = (master.Armors.AddNew("Helmet"), master.Weapons.AddNew("Sword"), master.Ammunitions.AddNew("Arrow"));
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new Edit(helmet.FormKey, new SetField(RecordField.ArmorRating, 24.5)),
            new Edit(sword.FormKey, new SetField(RecordField.Damage, 5.4)),
            new Edit(arrow.FormKey, new SetField(RecordField.Damage, 5.5)),
        ];
        var records = new IMajorRecordGetter[] { helmet, sword, arrow }.Select(modlist.Context).ToDictionary(r => r.FormKey);
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "SLA"));

        string Line(string folder) => output.Lines($"SKSE/Plugins/SkyPatcher/{folder}/SLA/Skyrim.esm.ini")[1];
        Line("armor").ShouldEndWith(":damageResist=25");
        Line("weapon").ShouldEndWith(":attackDamage=5");
        Line("ammo").ShouldEndWith("=5.5");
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
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Homes")).Problems.ShouldBeEmpty();

        const string File = "SKSE/Plugins/SkyPatcher/location/Homes/Skyrim.esm.ini";
        output.Lines(File).Skip(1).ShouldBe(
            [$"filterByLocations=Skyrim.esm|{home.FormKey.ID:X}:keywordsToAdd=Skyrim.esm|{playerHouse.FormKey.ID:X}:keywordsToRemove=Skyrim.esm|{house.FormKey.ID:X}:fullName=~Lakeview Cottage~"]);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.ExpandDeclared(modlist.Context(home)).Select(e => e.Change).ShouldBe(changes, ignoreOrder: true);
    }

    [Fact]
    public void WritesAnInteriorCellsFormsWaterHeightAndFlagsAsSkyPatcherReadsThemBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var template = master.LightingTemplates.AddNew("Template");
        var zone = master.EncounterZones.AddNew("Zone");
        var cave = new Cell(master) { EditorID = "Cave", Flags = Cell.Flag.IsInteriorCell | Cell.Flag.HandChanged };
        cave.Music.SetTo(master.MusicTypes.AddNew("Drums"));
        master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [cave] }] });
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableCellPatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new[] { modlist.Context(cave) }.ToDictionary(r => r.FormKey);
        Edit[] edits =
        [
            new Edit(cave.FormKey, new SetLink(RecordLink.LightingTemplate, template.FormKey)),
            new Edit(cave.FormKey, new SetLink(RecordLink.EncounterZone, zone.FormKey)),
            new Edit(cave.FormKey, new SetLink(RecordLink.Music, null)),
            new Edit(cave.FormKey, new SetField(RecordField.WaterHeight, -12.5)),
            new Edit(cave.FormKey, new SetRecordFlag(RecordFlagKind.PublicArea, true)),
            new Edit(cave.FormKey, new SetRecordFlag(RecordFlagKind.HandChanged, false)),
        ];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(cave.FormKey, new SetRecordFlag(RecordFlagKind.SunlightShadows, true)), records[cave.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Caves")).Problems.ShouldBeEmpty();

        const string File = "SKSE/Plugins/SkyPatcher/cell/Caves/Skyrim.esm.ini";
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(records[cave.FormKey]).Select(e => e.Change)
            .ShouldBe(edits.Select(e => e.Change), ignoreOrder: true);
    }

    [Fact]
    public void WritesAReferencesNewBaseAndDisableAsSkyPatcherReadsThemBackAndSaysWhenUpdateRefsIsOff()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var chair = master.Furniture.AddNew("Chair");
        var bench = master.Furniture.AddNew("Bench");
        var guard = master.Npcs.AddNew("Guard");
        var seat = new PlacedObject(master) { EditorID = "Seat", Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) };
        var sentry = new PlacedNpc(master) { EditorID = "Sentry", Base = new FormLinkNullable<INpcGetter>(guard.FormKey) };
        var inn = new Cell(master) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        inn.Temporary.Add(seat);
        inn.Persistent.Add(sentry);
        master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inn] }] });
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableReferencePatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(seat), modlist.Context(sentry) }.ToDictionary(r => r.FormKey);
        Edit[] edits =
        [
            new Edit(seat.FormKey, new SetLink(RecordLink.BaseObject, bench.FormKey)),
            new Edit(sentry.FormKey, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true)),
        ];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(seat.FormKey, new SetLink(RecordLink.BaseObject, guard.FormKey)), records[seat.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(seat.FormKey, new SetRecordFlag(RecordFlagKind.InitiallyDisabled, false)), records[seat.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Refs")).Problems
            .ShouldBe([new PatcherText("reference: SkyPatcher does not apply this folder, because [Features] iUpdateRefs is disabled in SKSE/Plugins/SkyPatcher.ini")]);

        const string File = "SKSE/Plugins/SkyPatcher/reference/Refs/Skyrim.esm.ini";
        output.Lines(File).Skip(1).ShouldBe(
        [
            $"filterByRefs=Skyrim.esm|{seat.FormKey.ID:X}:replaceBaseObject=Skyrim.esm|{bench.FormKey.ID:X}",
            $"filterByRefs=Skyrim.esm|{sentry.FormKey.ID:X}:disable=true",
        ], ignoreOrder: true);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] += "[Features]\niUpdateRefs=1\n";
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        foreach (var edit in edits)
        {
            layer.ExpandDeclared(records[edit.Target]).Select(e => e.Change).ShouldBe([edit.Change]);
        }
    }

    [Fact]
    public void WritesARecipesWorkbenchAsSkyPatcherReadsItBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var forge = master.Keywords.AddNew("CraftingSmithingForge");
        var tanning = master.Keywords.AddNew("CraftingTanningRack");
        var recipe = master.ConstructibleObjects.AddNew("RecipeLeather");
        recipe.WorkbenchKeyword.SetTo(forge);
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableConstructibleObjectPatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new[] { modlist.Context(recipe) }.ToDictionary(r => r.FormKey);
        Edit[] edits = [new Edit(recipe.FormKey, new SetLink(RecordLink.WorkbenchKeyword, tanning.FormKey))];
        using var output = new TempTree();

        writer.CanExpress(edits[0], records[recipe.FormKey]).ShouldBeTrue();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Benches")).Problems.ShouldBeEmpty();

        const string File = "SKSE/Plugins/SkyPatcher/constructibleObject/Benches/Skyrim.esm.ini";
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(records[recipe.FormKey]).Select(e => e.Change)
            .ShouldBe([edits[0].Change]);
    }

    [Fact]
    public void WritesAWeaponsStatsAsSkyPatcherReadsThemBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var sword = master.Weapons.AddNew("Sword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableWeaponPatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new[] { modlist.Context(sword) }.ToDictionary(r => r.FormKey);
        Edit[] edits =
        [
            new Edit(sword.FormKey, new SetField(RecordField.CritDamage, 20)),
            new Edit(sword.FormKey, new SetField(RecordField.Speed, 1.25)),
            new Edit(sword.FormKey, new SetField(RecordField.Reach, 0.75)),
            new Edit(sword.FormKey, new SetField(RecordField.RangeMin, 100)),
            new Edit(sword.FormKey, new SetField(RecordField.RangeMax, 500)),
            new Edit(sword.FormKey, new SetField(RecordField.Stagger, 0.5)),
            new Edit(sword.FormKey, new SetField(RecordField.CritChanceMult, 1.5)),
        ];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(sword.FormKey, new SetField(RecordField.ActionPointCost, 2)), records[sword.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Blades")).Problems.ShouldBeEmpty();

        const string File = "SKSE/Plugins/SkyPatcher/weapon/Blades/Skyrim.esm.ini";
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(records[sword.FormKey]).Select(e => e.Change)
            .ShouldBe(edits.Select(e => e.Change), ignoreOrder: true);
    }

    [Fact]
    public void WritesALocationsParentAsSkyPatcherReadsItBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var hold = master.Locations.AddNew("Hold");
        var town = master.Locations.AddNew("Town");
        var camp = master.Locations.AddNew("Camp");
        camp.ParentLocation.SetTo(hold);
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableLocationPatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(town), modlist.Context(camp) }.ToDictionary(r => r.FormKey);
        Edit[] edits = [new Edit(town.FormKey, new SetLink(RecordLink.ParentLocation, hold.FormKey)), new Edit(camp.FormKey, new SetLink(RecordLink.ParentLocation, null))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(town.FormKey, new SetLink(RecordLink.Location, hold.FormKey)), records[town.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Places")).Problems.ShouldBeEmpty();

        const string File = "SKSE/Plugins/SkyPatcher/location/Places/Skyrim.esm.ini";
        output.Lines(File).Skip(1).ShouldBe(
        [
            $"filterByLocations=Skyrim.esm|{town.FormKey.ID:X}:parentLocation=Skyrim.esm|{hold.FormKey.ID:X}",
            $"filterByLocations=Skyrim.esm|{camp.FormKey.ID:X}:parentLocation=null",
        ]);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        foreach (var edit in edits)
        {
            layer.ExpandDeclared(records[edit.Target]).Select(e => e.Change).ShouldBe([edit.Change]);
        }
    }

    [Fact]
    public void WritesAnInteriorCellsLocationAsSkyPatcherReadsItBackAndRefusesExteriorCells()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var town = master.Locations.AddNew("Town");
        var home = new Cell(master) { EditorID = "Home", Flags = Cell.Flag.IsInteriorCell };
        var inn = new Cell(master) { EditorID = "Inn", Flags = Cell.Flag.IsInteriorCell };
        inn.Location.SetTo(town);
        master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [home, inn] }] });
        var field = new Cell(master) { EditorID = "Field" };
        master.Worldspaces.AddNew("World").SubCells.Add(new WorldspaceBlock { Items = [new WorldspaceSubBlock { Items = [field] }] });
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = "[Patcher]\niEnableCellPatching=1\n";
        var writer = BuiltPatchers.Open("skypatcher", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(home), modlist.Context(inn), modlist.Context(field) }.ToDictionary(r => r.FormKey);
        Edit[] edits = [new Edit(home.FormKey, new SetLink(RecordLink.Location, town.FormKey)), new Edit(inn.FormKey, new SetLink(RecordLink.Location, null))];
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(field.FormKey, new SetLink(RecordLink.Location, town.FormKey)), records[field.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(home.FormKey, new SetLink(RecordLink.Location, FormKey.Factory("000800:PatchStudioProject.esp"))), records[home.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Homes")).Problems.ShouldBeEmpty();

        const string File = "SKSE/Plugins/SkyPatcher/cell/Homes/Skyrim.esm.ini";
        output.Lines(File).Skip(1).ShouldBe(
        [
            $"filterByCells=Skyrim.esm|{home.FormKey.ID:X}:location=Skyrim.esm|{town.FormKey.ID:X}",
            $"filterByCells=Skyrim.esm|{inn.FormKey.ID:X}:location=null",
        ]);
        modlist.Files[File] = string.Join('\n', output.Lines(File));
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        foreach (var edit in edits)
        {
            layer.ExpandDeclared(records[edit.Target]).Select(e => e.Change).ShouldBe([edit.Change]);
        }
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
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Slots")).Problems.ShouldBeEmpty();

        output.Lines("SKSE/Plugins/SkyPatcher/armor/Slots/Skyrim.esm.ini").Skip(1).ShouldBe(
            [$"filterByArmors=Skyrim.esm|{cuirass.FormKey.ID:X}:bipedSlotsToAdd=22:bipedSlotsToRemove=2"]);
    }
}
