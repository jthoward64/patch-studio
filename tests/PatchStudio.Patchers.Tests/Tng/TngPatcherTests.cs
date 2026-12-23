// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging.Abstractions;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Tng;

public sealed class TngPatcherTests
{
    private const BipedObjectFlag Hands = BipedObjectFlag.Hands;
    private const BipedObjectFlag Genitals = (BipedObjectFlag)(1u << (52 - 30));

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _tng = new(ModKey.FromFileName("TheNewGentleman.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Mod.esp"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _whole = new(ModKey.FromFileName("Whole [Set].esp"), SkyrimRelease.SkyrimSE);
    private readonly Race _defaultRace;
    private readonly Race _otherRace;
    private readonly ArmorAddon _addon;
    private readonly ArmorAddon _genitalAddon;

    public TngPatcherTests()
    {
        _defaultRace = new Race(new FormKey(_master.ModKey, 0x19), SkyrimRelease.SkyrimSE) { EditorID = "DefaultRace" };
        _master.Races.Add(_defaultRace);
        _otherRace = _master.Races.AddNew("OtherRace");
        foreach (var (id, editorId) in new (uint, string)[] { (0xFF3, "TNG_Ignored"), (0xFFB, "TNG_RevealingOnlyWomen"), (0xFFC, "TNG_RevealingOnlyMen"), (0xFFD, "TNG_Covering"), (0xFFE, "TNG_Underwear"), (0xFFF, "TNG_Revealing") })
        {
            _tng.Keywords.Add(new Keyword(new FormKey(_tng.ModKey, id), SkyrimRelease.SkyrimSE) { EditorID = editorId });
        }
        _addon = _master.ArmorAddons.AddNew("Addon");
        _addon.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body };
        _genitalAddon = _master.ArmorAddons.AddNew("GenitalAddon");
        _genitalAddon.BodyTemplate = new BodyTemplate { FirstPersonFlags = Genitals };
    }

    private FormKey Status(uint id) => new(_tng.ModKey, id);

    private Armor Armor(SkyrimMod mod, string editorId, BipedObjectFlag slots, Race? race = null, ArmorAddon? addon = null, params FormKey[] keywords)
    {
        var armor = mod.Armors.AddNew(editorId);
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = slots };
        armor.Race.SetTo(race ?? _defaultRace);
        armor.Armature.Add(addon ?? _addon);
        armor.Keywords = [.. keywords.Select(k => new FormLink<IKeywordGetter>(k))];
        return armor;
    }

    [Fact]
    public void GivesArmorsTheStatusTheirLinesAndTheSettingsGiveAsTngChecksArmors()
    {
        var covering = Armor(_mod, "Covering", Hands);
        var revealing = Armor(_mod, "Revealing", BipedObjectFlag.Body);
        var handsOnly = Armor(_mod, "HandsOnly", Hands);
        var byPlugin = Armor(_whole, "ByPlugin", BipedObjectFlag.Body);
        var chosen = Armor(_mod, "Chosen", Hands);
        var settled = Armor(_mod, "Settled", BipedObjectFlag.Body, keywords: Status(0xFFE));
        var genital = Armor(_mod, "Genital", BipedObjectFlag.Body | Genitals);
        var genitalAddon = Armor(_mod, "GenitalAddon", BipedObjectFlag.Body, addon: _genitalAddon);
        var skin = Armor(_mod, "Skin", BipedObjectFlag.Body);
        var otherRace = Armor(_mod, "OtherRace", BipedObjectFlag.Body, _otherRace);
        var decimalId = Armor(_mod, "Decimal", BipedObjectFlag.Body);
        var wrongCase = Armor(_mod, "WrongCase", BipedObjectFlag.Body);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _tng, _mod, _whole);
        modlist.Files["SKSE/Plugins/TNG/Mod_TNG.ini"] = $"""
            [Armor]
            CoveringRecord = 0x{covering.FormKey.ID:x}~Mod.esp
            RevealingRecord = 0x{revealing.FormKey.ID:X6}~Mod.esp
            RevealingRecord = 0x{handsOnly.FormKey.ID:x}~Mod.esp
            CoveringRecord = 0x{chosen.FormKey.ID:x}~Mod.esp
            revealingrecord = 0x{settled.FormKey.ID:x}~Mod.esp
            RevealingRecord = 0x{genital.FormKey.ID:x}~Mod.esp
            RevealingRecord = 0x{genitalAddon.FormKey.ID:x}~Mod.esp
            RevealingRecord = 0x{skin.FormKey.ID:x}~Mod.esp
            RevealingRecord = 0x{otherRace.FormKey.ID:x}~Mod.esp
            FemaleRevealingRecord = {decimalId.FormKey.ID}~Mod.esp
            RevealingRecord = 0x{wrongCase.FormKey.ID:x}~mod.esp

            [Skin]
            SkinRecord = 0x{skin.FormKey.ID:x}~Mod.esp

            [Armor]
            MaleRevealingMod = "Whole [Set].esp"
            """;
        modlist.Files["SKSE/Plugins/TheNewGentleman5.ini"] = $"""
            [ArmorStatus]
            0x{chosen.FormKey.ID:x}~Mod.esp = 3
            """;
        modlist.Files["SKSE/Plugins/TNG/Sub/Deeper_TNG.ini"] = $"[Armor]\nCoveringRecord = 0x{wrongCase.FormKey.ID:x}~Mod.esp";
        modlist.Files["SKSE/Plugins/TNG/Other.ini"] = $"[Armor]\nCoveringRecord = 0x{wrongCase.FormKey.ID:x}~Mod.esp";
        modlist.Files["SKSE/Plugins/TNG/Packed_TNG.ini"] = $"[Armor]\nCoveringRecord = 0x{wrongCase.FormKey.ID:x}~Mod.esp";
        modlist.Archived.Add("SKSE/Plugins/TNG/Packed_TNG.ini");
        modlist.Files["Root_TNG.ini"] = $"[Armor]\nCoveringRecord = 0x{wrongCase.FormKey.ID:x}~Mod.esp";
        var layer = BuiltPatchers.Open("tng", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, _addon, _genitalAddon));

        IEnumerable<Change> Added(Armor armor) => layer.ExpandDeclared(modlist.Context(armor)).Select(e => e.Change);
        AddKeyword Adds(uint id) => new(new KeywordForm(Status(id)));

        Added(covering).ShouldBe([Adds(0xFFD)]);
        layer.Expand(modlist.Context(covering)).ShouldHaveSingleItem().Source.ShouldBe(new RuleSource("SKSE/Plugins/TNG/Mod_TNG.ini", 2));
        Added(revealing).ShouldBe([Adds(0xFFF)]);
        Added(handsOnly).ShouldBeEmpty();
        Added(byPlugin).ShouldBe([Adds(0xFFC)]);
        Added(chosen).ShouldBe([Adds(0xFFC)]);
        layer.Expand(modlist.Context(chosen)).ShouldHaveSingleItem().Source.ShouldBe(new RuleSource("SKSE/Plugins/TheNewGentleman5.ini", 2));
        Added(settled).ShouldBeEmpty();
        Added(genital).ShouldBeEmpty();
        Added(genitalAddon).ShouldBeEmpty();
        Added(skin).ShouldBeEmpty();
        Added(otherRace).ShouldBeEmpty();
        layer.Matches(modlist.Context(otherRace)).ShouldHaveSingleItem().Decided.ShouldBeFalse();
        Added(decimalId).ShouldBe([Adds(0xFFB)]);
        Added(wrongCase).ShouldBeEmpty();
        layer.Rules.Count.ShouldBe(13);
    }

    [Fact]
    public void GivesBodyArmorsCarryingSosRevealingThatNoLineNamesRevealingAndAlwaysCoversDragonbornsHardCodedArmor()
    {
        var sos = _master.Keywords.AddNew("sos_revealing").FormKey;
        var body = Armor(_mod, "SosBody", BipedObjectFlag.Body, keywords: sos);
        var hands = Armor(_mod, "SosHands", Hands, keywords: sos);
        var lined = Armor(_mod, "SosLined", BipedObjectFlag.Body, keywords: sos);
        var otherRace = Armor(_mod, "SosOtherRace", BipedObjectFlag.Body, _otherRace, keywords: sos);
        var bare = Armor(_mod, "Bare", BipedObjectFlag.Body);
        var dragonborn = new SkyrimMod(ModKey.FromFileName("Dragonborn.esm"), SkyrimRelease.SkyrimSE);
        var hardCoded = new Armor(new FormKey(dragonborn.ModKey, 0x3D306), SkyrimRelease.SkyrimSE)
        {
            EditorID = "HardCoded",
            Keywords = [new FormLink<IKeywordGetter>(Status(0xFFF)), new FormLink<IKeywordGetter>(Status(0xFF3))],
        };
        dragonborn.Armors.Add(hardCoded);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, dragonborn, _tng, _mod);
        modlist.Files["SKSE/Plugins/TNG/Mod_TNG.ini"] = $"[Armor]\nCoveringRecord = 0x{lined.FormKey.ID:x}~Mod.esp";
        var layer = BuiltPatchers.Open("tng", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, _addon, _genitalAddon));

        IEnumerable<Change> Added(IRecordContext armor) => layer.ExpandDeclared(armor).Select(e => e.Change);
        AddKeyword Adds(uint id) => new(new KeywordForm(Status(id)));

        Added(modlist.Context(body)).ShouldBe([Adds(0xFFF)]);
        layer.Expand(modlist.Context(body)).ShouldHaveSingleItem().Source.ShouldBe(new RuleSource("SOS_Revealing", 0));
        Added(modlist.Context(hands)).ShouldBeEmpty();
        Added(modlist.Context(lined)).ShouldBe([Adds(0xFFD)]);
        layer.Matches(modlist.Context(otherRace)).ShouldHaveSingleItem().Decided.ShouldBeFalse();
        // a framework giving the keyword may run after TNG has looked
        var given = EffectiveContext.Of(modlist.Context(bare), [new Edit(bare.FormKey, new AddKeyword(new RuntimeKeyword("SOS_Revealing")))], modlist);
        Added(given).ShouldBeEmpty();
        layer.Matches(given).ShouldHaveSingleItem().Decided.ShouldBeFalse();
        Added(modlist.Context(hardCoded)).ShouldBe(
            [new RemoveKeyword(new KeywordForm(Status(0xFFF))), new RemoveKeyword(new KeywordForm(Status(0xFF3))), Adds(0xFFD)], ignoreOrder: true);
    }

    [Fact]
    public void AnAddonsSlotsUnreadLeaveTheStatusUndecided()
    {
        var revealing = Armor(_mod, "Revealing", BipedObjectFlag.Body);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _tng, _mod);
        modlist.Files["SKSE/Plugins/TNG/Mod_TNG.ini"] = $"[Armor]\nRevealingRecord = 0x{revealing.FormKey.ID:x}~Mod.esp";
        var layer = BuiltPatchers.Open("tng", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.ExpandDeclared(modlist.Context(revealing)).ShouldBeEmpty();
        layer.Matches(modlist.Context(revealing)).ShouldHaveSingleItem().Decided.ShouldBeFalse();
    }

    [Fact]
    public void OffersEachStatusAsAKeywordReplacingTheOthers()
    {
        var revealing = Armor(_mod, "Revealing", BipedObjectFlag.Body, keywords: Status(0xFFD));
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _tng, _mod);
        var traits = BuiltPatchers.Open("tng", modlist).Traits;

        traits.Select(t => t.Info.Name).ShouldBe(["TNG_Covering", "TNG_Revealing", "TNG_RevealingOnlyWomen", "TNG_RevealingOnlyMen"]);
        traits.ShouldAllBe(t => t.Info.ExclusiveGroup == "TNG" && t.Info.Group == "TNG");
        BuiltPatchers.Open("tng", modlist).Layout.ShouldBeOfType<TraitSection>().Children.ShouldHaveSingleItem().ShouldBeOfType<TraitSection>().Children.ShouldHaveSingleItem().ShouldBeOfType<TraitSelect>().Traits
            .ShouldBe(["TNG_Covering", "TNG_Revealing", "TNG_RevealingOnlyWomen", "TNG_RevealingOnlyMen"]);
        traits[1].Expand(modlist.Context(revealing)).Select(e => e.Change).ShouldBe(
            [new RemoveKeyword(new KeywordForm(Status(0xFFD))), new AddKeyword(new KeywordForm(Status(0xFFF)))]);
        traits[0].IsPresent(modlist.Context(revealing)).ShouldBeTrue();
    }

    [Fact]
    public void DoesNotOpenWithoutTngsPlugin()
    {
        var opening = BuiltPatchers.Get("tng").Open(new TestModlist(GameRelease.SkyrimSE, _master), NullLogger.Instance);

        opening.Session.ShouldBeNull();
        opening.Reason.ShouldNotBeNull().ShouldContain("The New Gentleman");
    }

    [Fact]
    public void WritesStatusesAsArmorLinesOfAnIniInTngsFolderThatItsLayerReadsBack()
    {
        var covering = Armor(_mod, "Covering", Hands);
        var revealing = Armor(_whole, "Revealing", BipedObjectFlag.Body);
        var handsOnly = Armor(_mod, "HandsOnly", Hands);
        var settled = Armor(_mod, "Settled", BipedObjectFlag.Body, keywords: Status(0xFF3));
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _tng, _mod, _whole);
        var writer = BuiltPatchers.Open("tng", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new Edit(revealing.FormKey, new AddKeyword(new KeywordForm(Status(0xFFF)))),
            new Edit(covering.FormKey, new AddKeyword(new KeywordForm(Status(0xFFD)))),
        ];
        var records = new[] { covering, revealing, handsOnly, settled }.Select(modlist.Context).ToDictionary(r => r.FormKey);
        using var output = new TempTree();

        writer.CanExpress(edits[0], records[revealing.FormKey]).ShouldBeTrue();
        writer.CanExpress(new Edit(handsOnly.FormKey, new AddKeyword(new KeywordForm(Status(0xFFC)))), records[handsOnly.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(handsOnly.FormKey, new AddKeyword(new KeywordForm(Status(0xFFD)))), records[handsOnly.FormKey]).ShouldBeTrue();
        writer.CanExpress(new Edit(settled.FormKey, new AddKeyword(new KeywordForm(Status(0xFFF)))), records[settled.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(covering.FormKey, new RemoveKeyword(new KeywordForm(Status(0xFFD)))), records[covering.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(covering.FormKey, new AddKeyword(new KeywordForm(Status(0xFFE)))), records[covering.FormKey]).ShouldBeFalse();
        var result = writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out"));

        result.Problems.ShouldBeEmpty();
        result.Files.ShouldBe(["SKSE/Plugins/TNG/Out_TNG.ini"]);
        output.Lines("SKSE/Plugins/TNG/Out_TNG.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            "[Armor]",
            $"CoveringRecord = 0x{covering.FormKey.ID:x}~Mod.esp",
            $"RevealingRecord = 0x{revealing.FormKey.ID:x}~\"Whole [Set].esp\"",
        ]);

        modlist.Files["SKSE/Plugins/TNG/Out_TNG.ini"] = File.ReadAllText(Path.Combine(output.Root, "SKSE/Plugins/TNG/Out_TNG.ini"));
        var layer = BuiltPatchers.Open("tng", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, _addon));
        layer.ExpandDeclared(modlist.Context(covering)).ShouldBe([edits[1]]);
        layer.ExpandDeclared(modlist.Context(revealing)).ShouldBe([edits[0]]);
    }

    [Fact]
    public void AStatusKeywordTheArmorMayCarryMakesTheOneTngGivesOnlyPossible()
    {
        var revealing = Armor(_mod, "Revealing", BipedObjectFlag.Body);
        var other = _mod.Keywords.AddNew("Other");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _tng, _mod, _whole);
        modlist.Files["SKSE/Plugins/TNG/Mod_TNG.ini"] = $"[Armor]\nRevealingRecord = 0x{revealing.FormKey.ID:x}~Mod.esp\n";
        var layer = BuiltPatchers.Open("tng", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, _addon, _genitalAddon));

        layer.Lines(modlist.MayCarry(revealing, Status(0xFFE))).ShouldBe([(2, 100)]);
        layer.Expand(modlist.MayCarry(revealing, Status(0xFFE))).ShouldBeEmpty();
        layer.Lines(modlist.MayCarry(revealing, other.FormKey)).ShouldBe([(2, null)]);
    }
}
