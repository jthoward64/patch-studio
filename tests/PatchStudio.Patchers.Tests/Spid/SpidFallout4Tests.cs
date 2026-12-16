// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Spid;

/// <summary>SPID-F4 where it differs from Skyrim's SPID.</summary>
public sealed class SpidFallout4Tests
{
    private readonly Fallout4Mod _master = new(ModKey.FromFileName("Fallout4.esm"), Fallout4Release.Fallout4);
    private readonly Race _human;
    private readonly Race _child;
    private readonly Faction _town;

    public SpidFallout4Tests()
    {
        _human = _master.Races.AddNew("HumanRace");
        _child = _master.Races.AddNew("HumanChild");
        _child.Flags |= Race.Flag.Child;
        _town = _master.Factions.AddNew("TownFaction");
    }

    [Fact]
    public void ReadsTraitsLevelsChanceOutfitsAndFiltersAsSpidF4DoesAndDistributesOutfitsBeforeItems()
    {
        var list = _master.FormLists.AddNew("TownList");
        list.Items.Add(new FormLink<IFallout4MajorRecordGetter>(_town.FormKey));
        var rags = _master.Outfits.AddNew("Rags");
        _master.Outfits.AddNew("CombatArmor");
        var caps = _master.MiscItems.AddNew("Caps001");
        var tape = _master.Holotapes.AddNew("Tape");
        var armsman = _master.Perks.AddNew("Armsman");
        var settler = _master.Npcs.AddNew("SettlerTemplate");
        var player = new Npc(new FormKey(_master.ModKey, 0x7), Fallout4Release.Fallout4) { EditorID = "Player" };
        _master.Npcs.Add(player);
        var piper = AddNpc("Piper", "Piper Wright", _human, 10);
        piper.Flags |= Npc.Flag.Female | Npc.Flag.Unique;
        piper.Factions.Add(new RankPlacement { Faction = _town.ToLink() });
        piper.DefaultTemplate.SetTo(settler);
        var kid = AddNpc("Kid", "Kid", _child, 1);
        var modlist = new TestModlist(GameRelease.Fallout4, _master);
        // Skyrim's SPID would read T, FinalOutfit and a lone ! chance, find Piper by editor ID, give Rags only to an NPC with a default outfit,
        // and give items before outfits
        modlist.Files["A_DISTR.ini"] = """
            Keyword = SPID_Female|NONE|NONE|NONE|F/U
            Keyword = SPID_Teammate|NONE|NONE|NONE|T
            Keyword = SPID_Child|NONE|NONE|NONE|C
            Keyword = SPID_ByEditorId|Piper
            Keyword = SPID_ByName|Piper Wright
            Keyword = SPID_Template|NONE|SettlerTemplate
            Keyword = SPID_List|NONE|TownList
            Keyword = SPID_Level|NONE|NONE|5/20
            Keyword = SPID_Value|NONE|NONE|Strength(5 10)
            Keyword = SPID_Bang|NONE|NONE|NONE|NONE|NONE|!
            Keyword = SPID_Chance|NONE|NONE|NONE|NONE|NONE|50!
            FinalOutfit = CombatArmor|NONE
            Outfit = Rags|NONE|TownFaction
            Item = Caps001|NONE|Rags
            Form = Tape|NONE|TownFaction
            Perk = Armsman|NONE
            DeathItem = Caps001
            """;

        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, _human, _child));

        layer.Info.Stage.ShouldBe(new RuntimeStage(ExtenderMessage.F4seActorLoad, "po3_SpellPerkItemDistributorF4.dll"));
        var given = layer.ExpandDeclared(modlist.Context(piper)).Select(e => e.Change).ToList();
        Keywords(given).ShouldBe(["SPID_Female", "SPID_Teammate", "SPID_ByName", "SPID_Template", "SPID_List", "SPID_Level"], ignoreOrder: true);
        given.Where(c => c is not AddKeyword).ShouldBe(
        [
            new SetLink(RecordLink.DefaultOutfit, rags.FormKey),
            new DistributeItem(caps.FormKey),
            new DistributeItem(tape.FormKey),
            new AddEntry(RecordList.Perks, armsman.FormKey, 1),
        ], ignoreOrder: true);
        var kidGiven = layer.ExpandDeclared(modlist.Context(kid)).Select(e => e.Change).ToList();
        Keywords(kidGiven).ShouldBe(["SPID_Teammate", "SPID_Child"], ignoreOrder: true);
        kidGiven.Where(c => c is not AddKeyword).ShouldBe([new AddEntry(RecordList.Perks, armsman.FormKey, 1)]);
        layer.Expand(modlist.Context(player)).ShouldBeEmpty();
        layer.Problems.Select(p => p[..p.IndexOf(':', StringComparison.Ordinal)]).ShouldBe(
        [
            "a chance roll, made per actor in game, so not simulated",
            "actor value filters, read from the NPC in game, so not simulated",
            "a linked or death distribution, kept as written and not simulated",
        ], ignoreOrder: true);
        layer.ProblemFiles.ShouldBe(["A_DISTR.ini"]);
    }

    [Fact]
    public void AFormListFilterReadsTheListAsTheProjectsEditsLeaveIt()
    {
        var list = _master.FormLists.AddNew("TownList");
        var other = _master.Factions.AddNew("OtherTown");
        var piper = AddNpc("Piper", "Piper Wright", _human, 10);
        piper.Factions.Add(new RankPlacement { Faction = other.ToLink() });
        var modlist = new TestModlist(GameRelease.Fallout4, _master);
        modlist.Files["A_DISTR.ini"] = "Keyword = SPID_List|NONE|TownList";
        var layer = BuiltPatchers.Open("spid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(modlist, _human, list) { Edits = [new Edit(list.FormKey, new AddToFormList(other.FormKey))] });

        layer.Info.Reads.ShouldNotBeNull().ShouldContain("FormList");
        Keywords([.. layer.ExpandDeclared(modlist.Context(piper)).Select(e => e.Change)]).ShouldBe(["SPID_List"]);
    }

    [Fact]
    public void WritesAnOutfitForAnNpcWithoutOneAndARuleGivingOutfitsThatReadBackAsWritten()
    {
        var rags = _master.Outfits.AddNew("Rags");
        var settlerKw = _master.Keywords.AddNew("SettlerKw");
        var piper = AddNpc("Piper", "Piper Wright", _human, 10);
        var marked = AddNpc("Marked", "Marked Settler", _human, 10);
        marked.Keywords = [settlerKw.ToLink()];
        var modlist = new TestModlist(GameRelease.Fallout4, _master);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(piper) }.ToDictionary(r => r.FormKey);
        var outfit = new SetLink(RecordLink.DefaultOutfit, rags.FormKey);
        var rule = new WrittenRule(new AllOf([new RecordTypeIs("Npc"), new HasKeyword(new KeywordForm(settlerKw.FormKey))]), "Npc", [outfit]);
        using var output = new TempTree();

        writer.CanExpress(new Edit(piper.FormKey, outfit), records[piper.FormKey]).ShouldBeTrue();
        var asRead = writer.AsRead(rule).ShouldNotBeNull();
        writer.Write(new WriteRequest([new Edit(piper.FormKey, outfit)], records, modlist, new FolderFiles(output.Root), "Out") { Rules = [rule] });

        output.Lines("Out_DISTR.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"Outfit = 0x{rags.FormKey.ID:X}~Fallout4.esm|NONE|0x{piper.FormKey.ID:X}~Fallout4.esm",
            $"Outfit = 0x{rags.FormKey.ID:X}~Fallout4.esm|SettlerKw|NONE|NONE",
        ]);
        var reread = new TestModlist(GameRelease.Fallout4, _master);
        reread.Files["Out_DISTR.ini"] = File.ReadAllText(Path.Combine(output.Root, "Out_DISTR.ini"));
        var layer = BuiltPatchers.Open("spid", reread).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(reread, _human));
        layer.ExpandDeclared(reread.Context(piper)).Select(e => e.Change).ShouldBe([outfit]);
        layer.ExpandDeclared(reread.Context(marked)).Select(e => e.Change).ShouldBe([outfit]);
        asRead.Matches(modlist.Context(marked), modlist).ShouldBe(true);
        asRead.Matches(modlist.Context(piper), modlist).ShouldBe(false);
    }

    private Npc AddNpc(string editorId, string name, Race race, short level)
    {
        var npc = _master.Npcs.AddNew(editorId);
        npc.Name = name;
        npc.Race.SetTo(race);
        npc.Level = new NpcLevel { Level = level };
        return npc;
    }

    private static IEnumerable<string> Keywords(IEnumerable<Change> changes) =>
        changes.OfType<AddKeyword>().Select(a => a.Keyword).OfType<RuntimeKeyword>().Select(k => k.EditorId);
}
