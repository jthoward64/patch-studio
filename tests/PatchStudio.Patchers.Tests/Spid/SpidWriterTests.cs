// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Spid;

public sealed class SpidWriterTests
{
    [Fact]
    public void WritesSanitizedLinesFilteredToTheNpcs()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var undead = master.Keywords.AddNew("ActorTypeUndead");
        var a = master.Npcs.AddNew("A");
        var b = master.Npcs.AddNew("B");
        var sword = master.Weapons.AddNew("Sword");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        Edit[] edits =
        [
            new Edit(b.FormKey, new AddKeyword(new KeywordForm(undead.FormKey))),
            new Edit(a.FormKey, new AddKeyword(new KeywordForm(undead.FormKey))),
            new Edit(a.FormKey, new DistributeItem(sword.FormKey, Count: 2)),
            new Edit(b.FormKey, new AddKeyword(new RuntimeKeyword("PS_Cursed"))),
        ];
        var records = new IRecordContext[] { modlist.Context(a), modlist.Context(b) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        static string Tilde(FormKey k) => $"0x{k.ID:X}~Skyrim.esm";

        writer.CanExpress(new Edit(a.FormKey, new AddKeyword(new RuntimeKeyword("PS_Cursed"))), records[a.FormKey]).ShouldBeTrue();
        writer.CanExpress(new Edit(a.FormKey, new AddKeyword(new RuntimeKeyword("Two Words"))), records[a.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(a.FormKey, new AddKeyword(new RuntimeKeyword("0x800"))), records[a.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out")).Files.ShouldBe(["Out_DISTR.ini"]);

        output.Lines("Out_DISTR.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            $"Item = {Tilde(sword.FormKey)}|NONE|{Tilde(a.FormKey)}|NONE|NONE|2",
            $"Keyword = ActorTypeUndead|NONE|{Tilde(a.FormKey)},{Tilde(b.FormKey)}",
            $"Keyword = PS_Cursed|NONE|{Tilde(b.FormKey)}",
        ]);
    }

    [Fact]
    public void WritesFactionsPerksSpellsShoutsPackagesOutfitsAndSkinsThatReadBackToTheSameChangesAndCarriedLinesAsWritten()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var race = master.Races.AddNew("NordRace");
        var guild = master.Factions.AddNew("GuildFaction");
        var perk = master.Perks.AddNew("Armsman");
        var flames = master.Spells.AddNew("Flames");
        var shout = master.Shouts.AddNew("Unrelenting");
        var patrol = master.Packages.AddNew("Patrol");
        var plain = master.Outfits.AddNew("PlainOutfit");
        var fancy = master.Outfits.AddNew("FancyOutfit");
        var skin = master.Armors.AddNew("SkinScaled");
        var guard = master.Npcs.AddNew("Guard");
        guard.Race.SetTo(race);
        guard.DefaultOutfit.SetTo(plain);
        var hermit = master.Npcs.AddNew("Hermit");
        hermit.Race.SetTo(race);
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        Change[] changes =
        [
            new AddEntry(RecordList.Factions, guild.FormKey, 1),
            new AddEntry(RecordList.Perks, perk.FormKey, 1),
            new AddEntry(RecordList.Spells, flames.FormKey),
            new AddEntry(RecordList.Spells, shout.FormKey),
            new AddEntry(RecordList.Packages, patrol.FormKey),
            new SetLink(RecordLink.DefaultOutfit, fancy.FormKey),
            new SetLink(RecordLink.SleepOutfit, plain.FormKey),
            new SetLink(RecordLink.Skin, skin.FormKey),
        ];
        Edit[] edits = [.. changes.Select(c => new Edit(guard.FormKey, c)), new(guard.FormKey, new FrameworkAction("spid", "DeathItem", "Gold001|NONE"))];
        var records = new IRecordContext[] { modlist.Context(guard), modlist.Context(hermit) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();

        edits.ShouldAllBe(e => writer.CanExpress(e, records[e.Target]));
        writer.CanExpress(new Edit(guard.FormKey, new AddEntry(RecordList.Factions, guild.FormKey, 2)), records[guard.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(guard.FormKey, new RemoveEntry(RecordList.Spells, flames.FormKey)), records[guard.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(guard.FormKey, new SetLink(RecordLink.Race, race.FormKey)), records[guard.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(hermit.FormKey, new SetLink(RecordLink.DefaultOutfit, fancy.FormKey)), records[hermit.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest(edits, records, modlist, new FolderFiles(output.Root), "Out"));

        output.Lines("Out_DISTR.ini").ShouldContain("DeathItem = Gold001|NONE");
        var reread = new TestModlist(GameRelease.SkyrimSE, master);
        reread.Files["Out_DISTR.ini"] = File.ReadAllText(Path.Combine(output.Root, "Out_DISTR.ini"));
        var layer = BuiltPatchers.Open("spid", reread).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(reread, race));
        layer.ExpandDeclared(reread.Context(guard)).Select(e => e.Change).ShouldBe(changes, ignoreOrder: true);
    }

    [Fact]
    public void ALoadedKeywordWhoseEditorIdSpidWouldMisreadIsWrittenByIdAndReadsBack()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        string[] misread = ["0xBEEF", "Has|Bar", "Has~Tilde", "Has,Comma", "Has Space", "Kw.esque", "Kw-001"];
        var keywords = misread.Append("Plain").Select(id => master.Keywords.AddNew(id)).ToList();
        var npc = master.Npcs.AddNew("Guard");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        var records = new IRecordContext[] { modlist.Context(npc) }.ToDictionary(r => r.FormKey);
        using var output = new TempTree();
        Change[] changes = [.. keywords.Select(k => new AddKeyword(new KeywordForm(k.FormKey)))];

        writer.CanExpress(new Edit(npc.FormKey, new AddKeyword(new RuntimeKeyword("Other.esque"))), records[npc.FormKey]).ShouldBeFalse();
        writer.CanExpress(new Edit(npc.FormKey, new AddKeyword(new RuntimeKeyword("Other-001"))), records[npc.FormKey]).ShouldBeFalse();
        writer.Write(new WriteRequest([.. changes.Select(c => new Edit(npc.FormKey, c))], records, modlist, new FolderFiles(output.Root), "Out"));

        var lines = output.Lines("Out_DISTR.ini");
        lines.ShouldContain($"Keyword = Plain|NONE|0x{npc.FormKey.ID:X}~Skyrim.esm");
        lines.Count(l => l.StartsWith("Keyword = 0x", StringComparison.Ordinal) && l.Contains("~Skyrim.esm|NONE|", StringComparison.Ordinal)).ShouldBe(misread.Length);
        var reread = new TestModlist(GameRelease.SkyrimSE, master);
        reread.Files["Out_DISTR.ini"] = string.Join('\n', lines);
        var layer = BuiltPatchers.Open("spid", reread).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new TestRecords(reread));
        layer.ExpandDeclared(reread.Context(npc)).Select(e => e.Change).ShouldBe(changes, ignoreOrder: true);
        layer.Problems.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(2, true)]
    public void AnItemCountSpidSkipsTheLineForCannotBeWrittenAsAnEditOrARule(int count, bool writable)
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var npc = master.Npcs.AddNew("Guard");
        var give = new DistributeItem(master.Weapons.AddNew("Sword").FormKey, Count: count);
        var rule = new WrittenRule(new AllOf([new RecordTypeIs("Npc"), new HasKeyword(new KeywordForm(master.Keywords.AddNew("GuardKw").FormKey))]), "Npc", [give]);
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();

        writer.CanExpress(new Edit(npc.FormKey, give), modlist.Context(npc)).ShouldBe(writable);
        (writer.AsRead(rule) is not null).ShouldBe(writable);
    }

    [Fact]
    public void AnEditWhoseNpcIsNotGivenIsReportedNotWritable()
    {
        var master = new SkyrimMod(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
        var undead = master.Keywords.AddNew("ActorTypeUndead");
        var kept = master.Npcs.AddNew("Kept");
        var lost = master.Npcs.AddNew("Lost");
        var modlist = new TestModlist(GameRelease.SkyrimSE, master);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        var adds = new AddKeyword(new KeywordForm(undead.FormKey));
        Edit[] edits = [new(kept.FormKey, adds), new(lost.FormKey, adds), new(lost.FormKey, new AddKeyword(new RuntimeKeyword("PS_Cursed")))];
        using var output = new TempTree();

        var result = writer.Write(new WriteRequest(edits, new IRecordContext[] { modlist.Context(kept) }.ToDictionary(r => r.FormKey), modlist, new FolderFiles(output.Root), "Out"));

        result.Problems.ShouldBe([new NotWritable(lost.FormKey)]);
        output.Lines("Out_DISTR.ini").ShouldBe(["; Written by PatchStudio", $"Keyword = ActorTypeUndead|NONE|0x{kept.FormKey.ID:X}~Skyrim.esm"]);
    }

    // races as the plugins leave them
}
