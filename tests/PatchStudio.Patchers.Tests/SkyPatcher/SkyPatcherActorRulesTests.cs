// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.SkyPatcher;

/// <summary>SkyPatcher's actor, magic and world folders as docs/rule-syntax/skypatcher-actors.md maps them.</summary>
public sealed class SkyPatcherActorRulesTests
{
    private const string Root = "SKSE/Plugins/SkyPatcher";

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _a;
    private readonly Keyword _b;
    private readonly TestModlist _modlist;

    public SkyPatcherActorRulesTests()
    {
        _a = _master.Keywords.AddNew("KwA");
        _b = _master.Keywords.AddNew("KwB");
        _modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        _modlist.Files["SKSE/Plugins/SkyPatcher.ini"] = """
            [Patcher]
            iEnableNPCPatching=1
            iEnableRacePatching=1
            iEnableSpellPatching=1
            iEnableMagicEffectPatching=1
            iEnableLocationPatching=1
            iEnableCellPatching=1
            """;
    }

    private static string Pipe(IMajorRecordGetter record) => $"{record.FormKey.ModKey.FileName}|{record.FormKey.ID:X}";

    private IRuntimeLayer Layer() => BuiltPatchers.Open("skypatcher", _modlist).RuntimeLayers.ShouldHaveSingleItem();

    // the same plugins and files with po3 Tweaks, as a new modlist, since a modlist's editor ID lookup is read once
    private TestModlist Tweaked()
    {
        var tweaked = new TestModlist(GameRelease.SkyrimSE, _master);
        foreach (var (path, text) in _modlist.Files)
        {
            tweaked.Files[path] = text;
        }
        tweaked.Binary[Po3Tweaks.Path] = [];
        return tweaked;
    }

    private static IReadOnlyList<Change> Changes(TestModlist modlist, IMajorRecordGetter record) =>
        [.. BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem().ExpandDeclared(modlist.Context(record)).Select(e => e.Change)];

    private IReadOnlyList<Change> Changes(IMajorRecordGetter record) => [.. Layer().ExpandDeclared(_modlist.Context(record)).Select(e => e.Change)];

    private static AddKeyword Adds(Keyword keyword) => new(new KeywordForm(keyword.FormKey));

    [Fact]
    public void NamedNpcsTakeKeywordsNamesAndInventory()
    {
        var guard = _master.Npcs.AddNew("Guard");
        var sword = _master.Weapons.AddNew("Sword");
        _modlist.Files[$"{Root}/npc/a.ini"] = $"filterByNpcs={Pipe(guard)}:keywordsToAdd={Pipe(_a)}:objectsToAdd={Pipe(sword)}=2:fullName=~Captain~";

        Changes(guard).ShouldBe([Adds(_a), new DistributeItem(sword.FormKey, Count: 2), new SetName("Captain")], ignoreOrder: true);
    }

    [Fact]
    public void ALineWithoutPositiveFiltersSkipsThePlayer()
    {
        var guard = _master.Npcs.AddNew("Guard");
        var hero = new Npc(FormKey.Factory("000007:Skyrim.esm"), SkyrimRelease.SkyrimSE) { EditorID = "Player" };
        _master.Npcs.Add(hero);
        _modlist.Files[$"{Root}/npc/a.ini"] = $"keywordsToAdd={Pipe(_a)}";

        Changes(guard).ShouldBe([Adds(_a)]);
        Changes(hero).ShouldBeEmpty();
    }

    [Fact]
    public void AnNpcKeywordFilterIsDecidedOnTheNpcAndItsRaceAndNotByAnotherRace()
    {
        var nord = _master.Races.AddNew("NordRace");
        nord.Keywords = [_a.ToLink()];
        var elf = _master.Races.AddNew("HighElfRace");
        var guard = _master.Npcs.AddNew("Guard");
        guard.Race.SetTo(nord);
        var tagged = _master.Npcs.AddNew("Tagged");
        tagged.Keywords = [_a.ToLink()];
        var elder = _master.Npcs.AddNew("Elder");
        elder.Race.SetTo(elf);
        _modlist.Files[$"{Root}/npc/a.ini"] = $"filterByKeywords={Pipe(_a)}:keywordsToAdd={Pipe(_b)}";

        var layer = Layer();
        layer.Connect(new TestRecords(_modlist, nord, elf));

        layer.ExpandDeclared(_modlist.Context(tagged)).Select(e => e.Change).ShouldBe([Adds(_b)]);
        layer.ExpandDeclared(_modlist.Context(guard)).Select(e => e.Change).ShouldBe([Adds(_b)]);
        layer.ExpandDeclared(_modlist.Context(elder)).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void RacesMatchANeedleInTheirSkeletonPathsAsSkyPatcherNormalizesBoth()
    {
        var nord = _master.Races.AddNew("NordRace");
        nord.SkeletalModel = new GenderedItem<SimpleModel?>(
            new SimpleModel { File = "Actors\\Character\\Character Assets\\skeleton.nif" },
            new SimpleModel { File = "Actors\\Character\\Character Assets Female\\skeleton_female.nif" });
        var dragon = _master.Races.AddNew("DragonRace");
        dragon.SkeletalModel = new GenderedItem<SimpleModel?>(new SimpleModel { File = "Actors\\Dragon\\Character Assets\\skeleton.nif" }, null);
        _modlist.Files[$"{Root}/race/a.ini"] = string.Join('\n',
            $"filterByMaleModelContains= actors/CHARACTER/ :keywordsToAdd={Pipe(_a)}",
            $"filterByFemaleModelContains=assets female\\skeleton:keywordsToAdd={Pipe(_b)}");

        Changes(nord).ShouldBe([Adds(_a), Adds(_b)], ignoreOrder: true);
        Changes(dragon).ShouldBeEmpty();
        Layer().Problems.ShouldBeEmpty();
    }

    [Fact]
    public void ARaceTakesAKeywordOnlyWhileNoKeywordItCarriesByThenHasThePartInItsEditorId()
    {
        var human = _master.Keywords.AddNew("SkyValor_NPC_Stats_Human");
        var other = _master.Keywords.AddNew("SkyValor_NPC_Stats_Other");
        var elf = _master.Keywords.AddNew("SKYVALOR_NPC_STATS_ELF");
        var nord = _master.Races.AddNew("NordRace");
        nord.SkeletalModel = new GenderedItem<SimpleModel?>(new SimpleModel { File = "Actors\\Character\\Character Assets\\skeleton.nif" }, null);
        var altmer = _master.Races.AddNew("HighElfRace");
        altmer.SkeletalModel = nord.SkeletalModel;
        altmer.Keywords = [elf.ToLink()];
        var keyed = _master.Races.AddNew("KeyedRace");
        keyed.Keywords = [_a.ToLink()];
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master);
        foreach (var (path, text) in _modlist.Files)
        {
            modlist.Files[path] = text;
        }
        modlist.Files[$"{Root}/race/a.ini"] = string.Join('\n',
            $"filterByMaleModelContains=character assets:keywordToAddIfKeywordsEIDDoesNotContain=SkyValor_NPC_Stats~{Pipe(human)}, npc_stats ~ {Pipe(other)}",
            $"filterByKeywords={Pipe(_a)}:keywordToAddIfKeywordsEIDDoesNotContain=Nothing~{Pipe(human)}");
        var layer = BuiltPatchers.Open("skypatcher", modlist).RuntimeLayers.ShouldHaveSingleItem();
        IEnumerable<Change> Of(IMajorRecordGetter race) => layer.ExpandDeclared(modlist.Context(race)).Select(e => e.Change);

        Of(nord).ShouldBe([Adds(human)]);
        Of(altmer).ShouldBeEmpty();
        Of(keyed).ShouldBeEmpty();
        layer.Problems.Select(p => p.Text).ShouldHaveSingleItem().ShouldContain("keywordToAddIfKeywordsEIDDoesNotContain");
    }

    [Fact]
    public void RacesKeepTheirEditorIdsWithoutPo3Tweaks()
    {
        var nord = _master.Races.AddNew("NordRace");
        var elf = _master.Races.AddNew("HighElfRace");
        _modlist.Files[$"{Root}/race/a.ini"] = $"filterByEditorIdContains=nord:keywordsToAdd={Pipe(_a)}";

        Changes(nord).ShouldBe([Adds(_a)]);
        Changes(elf).ShouldBeEmpty();
    }

    [Fact]
    public void LocationsRemoveKeywordsBeforeAddingThem()
    {
        var town = _master.Locations.AddNew("Town");
        town.Keywords = [_a.ToLink()];
        _modlist.Files[$"{Root}/location/a.ini"] = $"filterByLocations={Pipe(town)}:keywordsToAdd={Pipe(_a)}:keywordsToRemove={Pipe(_a)}";

        Changes(town).ShouldBeEmpty();
    }

    [Fact]
    public void SpellsAndMagicEffectsTakeKeywords()
    {
        var spell = _master.Spells.AddNew("Flames");
        var effect = _master.MagicEffects.AddNew("FireDamage");
        _modlist.Files[$"{Root}/spell/a.ini"] = $"filterBySpells={Pipe(spell)}:keywordsToAdd={Pipe(_a)}";
        _modlist.Files[$"{Root}/magicEffect/a.ini"] = $"filterByMgefs={Pipe(effect)}:keywordsToAdd={Pipe(_b)}:fullName=~Burn~";

        Changes(spell).ShouldBe([Adds(_a)]);
        Changes(effect).ShouldBe([Adds(_b), new SetName("Burn")], ignoreOrder: true);
    }

    [Fact]
    public void CellsKeepEveryOtherKeyAsAnAction()
    {
        var cell = new Cell(_master) { EditorID = "Inn" };
        _master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [cell] }] });
        _modlist.Files[$"{Root}/cell/a.ini"] = $"filterByCells={Pipe(cell)}:fogNear=12:fullName=~Tavern~";

        var layer = Layer();

        layer.ExpandDeclared(_modlist.Context(cell)).Select(e => e.Change).ShouldBe([new SetName("Tavern")]);
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("fogNear", StringComparison.Ordinal));
    }

    [Fact]
    public void CellsTakeALocationAsSkyPatcherResolvesIt()
    {
        var town = _master.Locations.AddNew("Town");
        var rock = _master.Statics.AddNew("Rock");
        var cells = Enumerable.Range(0, 6).Select(i => new Cell(_master) { EditorID = $"Cell{i}", Flags = Cell.Flag.IsInteriorCell }).ToArray();
        cells[1].Location.SetTo(town);
        _master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [.. cells] }] });
        _modlist.Files[$"{Root}/cell/a.ini"] = string.Join('\n',
            $"filterByCells={Pipe(cells[0])}:location={Pipe(town)}",
            $"filterByCells={Pipe(cells[1])}:location= NULL ",
            $"filterByCells={Pipe(cells[2])}:location={Pipe(rock)}",
            $"filterByCells={Pipe(cells[3])}:location=Missing.esp|800",
            $"filterByCells={Pipe(cells[4])}:location=Town",
            $"filterByCells={Pipe(cells[5])}:location=none");

        var layer = Layer();

        IReadOnlyList<Change> Of(Cell cell) => [.. layer.ExpandDeclared(_modlist.Context(cell)).Select(e => e.Change)];
        Of(cells[0]).ShouldBe([new SetLink(RecordLink.Location, town.FormKey)]);
        Of(cells[1]).ShouldBe([new SetLink(RecordLink.Location, null)]);
        cells[2..].Select(c => Of(c).Count).ShouldBe([0, 0, 0, 0]);
        layer.Problems.ShouldBeEmpty();
        Changes(Tweaked(), cells[4]).ShouldBe([new SetLink(RecordLink.Location, town.FormKey)]);
    }

    [Fact]
    public void CellsTakeTheirFormsAndAWholeWaterHeightAsSkyPatcherReadsThem()
    {
        var template = _master.LightingTemplates.AddNew("Template");
        var space = _master.ImageSpaces.AddNew("Space");
        var music = _master.MusicTypes.AddNew("Music");
        var acoustic = _master.AcousticSpaces.AddNew("Acoustic");
        var zone = _master.EncounterZones.AddNew("Zone");
        var region = _master.Regions.AddNew("Region");
        var cells = Enumerable.Range(0, 4).Select(i => new Cell(_master) { EditorID = $"Formed{i}", Flags = Cell.Flag.IsInteriorCell }).ToArray();
        cells[1].Music.SetTo(music);
        _master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [.. cells] }] });
        _modlist.Files[$"{Root}/cell/forms.ini"] = string.Join('\n',
            $"filterByCells={Pipe(cells[0])}:lightingTemplate={Pipe(template)}:imageSpace={Pipe(space)}:musicType={Pipe(music)}:acousticSpace={Pipe(acoustic)}:encounterZone={Pipe(zone)}:skyRegion={Pipe(region)}:waterHeight=-12.5",
            $"filterByCells={Pipe(cells[1])}:imageSpace={Pipe(music)}:musicType=null:waterHeight=10abc",
            $"filterByCells={Pipe(cells[2])}:waterHeight=default",
            $"filterByCells={Pipe(cells[3])}:encounterZone=Zone");

        var layer = Layer();

        IReadOnlyList<Change> Of(Cell cell) => [.. layer.ExpandDeclared(_modlist.Context(cell)).Select(e => e.Change)];
        Of(cells[0]).ShouldBe(
        [
            new SetField(RecordField.WaterHeight, -12.5),
            new SetLink(RecordLink.AcousticSpace, acoustic.FormKey),
            new SetLink(RecordLink.Music, music.FormKey),
            new SetLink(RecordLink.SkyRegion, region.FormKey),
            new SetLink(RecordLink.ImageSpace, space.FormKey),
            new SetLink(RecordLink.EncounterZone, zone.FormKey),
            new SetLink(RecordLink.LightingTemplate, template.FormKey),
        ], ignoreOrder: true);
        Of(cells[1]).ShouldBe([new SetLink(RecordLink.Music, null)]);
        Of(cells[2]).ShouldBeEmpty();
        Of(cells[3]).ShouldBeEmpty();
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("waterHeight", StringComparison.Ordinal));
        layer.Problems.Select(p => p.Text).ShouldNotContain(p => p.Contains("encounterZone", StringComparison.Ordinal));
        Changes(Tweaked(), cells[3]).ShouldBe([new SetLink(RecordLink.EncounterZone, zone.FormKey)]);
    }

    [Fact]
    public void CellFlagsAreSetThenRemovedByNameIgnoringCaseWithInteriorAndUnknownNamesDoingNothing()
    {
        var hall = new Cell(_master) { EditorID = "FlagHall", Flags = Cell.Flag.IsInteriorCell | Cell.Flag.ShowSky };
        var yard = new Cell(_master) { EditorID = "FlagYard", Flags = Cell.Flag.IsInteriorCell };
        _master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [hall, yard] }] });
        _modlist.Files[$"{Root}/cell/flags.ini"] = string.Join('\n',
            $"filterByCells={Pipe(hall)}:setCellFlags=PublicArea, isinteriorcell, bogus, HasTempData:removeCellFlags=showsky",
            $"filterByCells={Pipe(yard)}:setCellFlags=publicarea:removeCellFlags=publicarea,isinteriorcell");

        var layer = Layer();

        IReadOnlyList<Change> Of(Cell cell) => [.. layer.ExpandDeclared(_modlist.Context(cell)).Select(e => e.Change)];
        Of(hall).ShouldBe([new SetRecordFlag(RecordFlagKind.PublicArea, true), new SetRecordFlag(RecordFlagKind.ShowSky, false)], ignoreOrder: true);
        Of(yard).ShouldBeEmpty();
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("setCellFlags", StringComparison.Ordinal));
    }

    [Fact]
    public void RacesTakeAndLoseSpellsLeveledSpellsAndShoutsOfTheTypeEachKeyNames()
    {
        var flames = _master.Spells.AddNew("Flames");
        var old = _master.Spells.AddNew("OldSpell");
        var levelled = _master.LeveledSpells.AddNew("LeveledFlames");
        var shout = _master.Shouts.AddNew("Unrelenting");
        var nord = _master.Races.AddNew("NordRace");
        nord.ActorEffect = [old.ToLink<ISpellRecordGetter>()];
        _modlist.Files[$"{Root}/race/a.ini"] =
            $"filterByRaces={Pipe(nord)}:spellsToAdd={Pipe(flames)},{Pipe(shout)}:spellsToRemove={Pipe(old)}:levSpellsToAdd={Pipe(levelled)}:shoutsToAdd={Pipe(shout)}";

        Changes(nord).ShouldBe(
        [
            new AddEntry(RecordList.Spells, flames.FormKey),
            new RemoveEntry(RecordList.Spells, old.FormKey),
            new AddEntry(RecordList.Spells, levelled.FormKey),
            new AddEntry(RecordList.Spells, shout.FormKey),
        ], ignoreOrder: true);
        Layer().Problems.ShouldBeEmpty();
    }

    [Fact]
    public void ReferencesTakeABoundBaseOfAnAllowedTypeAndADisableSwitchOnlyWithUpdateRefsOn()
    {
        var chair = _master.Furniture.AddNew("Chair");
        var rock = _master.Statics.AddNew("Rock");
        var guard = _master.Npcs.AddNew("Guard");
        var refs = Enumerable.Range(0, 4).Select(i => new PlacedObject(_master) { EditorID = $"Ref{i}", Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) }).ToArray();
        var inn = new Cell(_master) { EditorID = "RefInn", Flags = Cell.Flag.IsInteriorCell };
        inn.Temporary.AddRange(refs);
        _master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [inn] }] });
        _modlist.Files[$"{Root}/reference/a.ini"] = string.Join('\n',
            $"filterByRefs={Pipe(refs[0])}:replaceBaseObject={Pipe(rock)}:disable= On ",
            $"filterByRefs={Pipe(refs[1])}:replaceBaseObject={Pipe(guard)}:disable=false",
            $"filterByRefs={Pipe(refs[2])}:replaceBaseObject=Rock",
            $"filterByRefs={Pipe(refs[3])}:disable=no");
        IReadOnlyList<Change> Of(PlacedObject reference) => [.. Layer().ExpandDeclared(_modlist.Context(reference)).Select(e => e.Change)];

        refs.Select(r => Of(r).Count).ShouldBe([0, 0, 0, 0]);
        _modlist.Files["SKSE/Plugins/SkyPatcher.ini"] += "\niEnableReferencePatching=1\n[Features]\niUpdateRefs=1\n";

        Of(refs[0]).ShouldBe([new SetLink(RecordLink.BaseObject, rock.FormKey), new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true)], ignoreOrder: true);
        Of(refs[1]).ShouldBeEmpty();
        Of(refs[2]).ShouldBeEmpty();
        Of(refs[3]).ShouldBeEmpty();
        Layer().Problems.Select(p => p.Text).ShouldNotContain(p => p.Contains("replaceBaseObject", StringComparison.Ordinal));
        Changes(Tweaked(), refs[2]).ShouldBe([new SetLink(RecordLink.BaseObject, rock.FormKey)]);
    }

    [Fact]
    public void AReferenceTakesAMoveableStaticAsItsBase()
    {
        var chair = _master.Furniture.AddNew("Chair");
        var cart = _master.MoveableStatics.AddNew("Cart");
        var placed = new PlacedObject(_master) { EditorID = "CartRef", Base = new FormLinkNullable<IPlaceableObjectGetter>(chair.FormKey) };
        var yard = new Cell(_master) { EditorID = "CartYard", Flags = Cell.Flag.IsInteriorCell };
        yard.Temporary.Add(placed);
        _master.Cells.Records.Add(new CellBlock { BlockNumber = 0, SubBlocks = [new CellSubBlock { BlockNumber = 0, Cells = [yard] }] });
        _modlist.Files[$"{Root}/reference/cart.ini"] = $"filterByRefs={Pipe(placed)}:replaceBaseObject={Pipe(cart)}";
        _modlist.Files["SKSE/Plugins/SkyPatcher.ini"] += "\niEnableReferencePatching=1\n[Features]\niUpdateRefs=1\n";

        Layer().ExpandDeclared(_modlist.Context(placed)).Select(e => e.Change).ShouldBe([new SetLink(RecordLink.BaseObject, cart.FormKey)]);
    }

    [Fact]
    public void LocationsTakeAParentLocationAsSkyPatcherResolvesIt()
    {
        var hold = _master.Locations.AddNew("Hold");
        var rock = _master.Statics.AddNew("Rock");
        var locations = Enumerable.Range(0, 4).Select(i => _master.Locations.AddNew($"Place{i}")).ToArray();
        locations[1].ParentLocation.SetTo(hold);
        _modlist.Files[$"{Root}/location/a.ini"] = string.Join('\n',
            $"filterByLocations={Pipe(locations[0])}:parentLocation={Pipe(hold)}",
            $"filterByLocations={Pipe(locations[1])}:parentLocation=null",
            $"filterByLocations={Pipe(locations[2])}:parentLocation={Pipe(rock)}",
            $"filterByLocations={Pipe(locations[3])}:parentLocation=Hold");

        var layer = Layer();

        IReadOnlyList<Change> Of(Location location) => [.. layer.ExpandDeclared(_modlist.Context(location)).Select(e => e.Change)];
        Of(locations[0]).ShouldBe([new SetLink(RecordLink.ParentLocation, hold.FormKey)]);
        Of(locations[1]).ShouldBe([new SetLink(RecordLink.ParentLocation, null)]);
        Of(locations[2]).ShouldBeEmpty();
        Of(locations[3]).ShouldBeEmpty();
        layer.Problems.ShouldBeEmpty();
        Changes(Tweaked(), locations[3]).ShouldBe([new SetLink(RecordLink.ParentLocation, hold.FormKey)]);
    }
}
