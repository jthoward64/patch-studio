// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Tests.ReadBack;

public sealed class SpidReadBackTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mod = new(ModKey.FromFileName("Mod.esp"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _guard;
    private readonly Keyword _undead;
    private readonly Keyword _bandit;
    private readonly Keyword _marked;
    private readonly Race _nord;

    public SpidReadBackTests()
    {
        (_guard, _undead, _bandit, _marked) =
            (_master.Keywords.AddNew("GuardKw"), _master.Keywords.AddNew("ActorTypeUndead"), _master.Keywords.AddNew("BanditKw"), _mod.Keywords.AddNew("Marked"));
        _nord = _master.Races.AddNew("NordRace");
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _mod);
        modlist.Files[Po3Tweaks.Path] = "";
        return modlist;
    }

    [Fact]
    public void EveryKindOfThingSpidGivesAnNpcReadsBackAsTheSameChange()
    {
        var outfit = _master.Outfits.AddNew("GuardOutfit");
        var npc = _mod.Npcs.AddNew("Guard");
        npc.Race.SetTo(_nord);
        npc.DefaultOutfit.SetTo(outfit);
        var other = _master.Npcs.AddNew("Bandit");
        other.Race.SetTo(_nord);
        var gold = _master.MiscItems.AddNew("Gold001");
        var faction = _master.Factions.AddNew("GuardFaction");
        var perk = _master.Perks.AddNew("Armsman");
        var spell = _master.Spells.AddNew("Flames");
        var shout = _master.Shouts.AddNew("Unrelenting");
        var package = _master.Packages.AddNew("Patrol");
        var sleep = _master.Outfits.AddNew("Sleepwear");
        var skin = _master.Armors.AddNew("SkinNaked");
        (IMajorRecordGetter, Change)[] edits =
        [
            (npc, new AddKeyword(new KeywordForm(_marked.FormKey))),
            (npc, new AddKeyword(new RuntimeKeyword("SpidMade"))),
            (npc, new DistributeItem(gold.FormKey, Count: 3)),
            (npc, new AddEntry(RecordList.Factions, faction.FormKey, 1)),
            (npc, new AddEntry(RecordList.Perks, perk.FormKey, 1)),
            (npc, new AddEntry(RecordList.Spells, spell.FormKey)),
            (npc, new AddEntry(RecordList.Spells, shout.FormKey)),
            (npc, new AddEntry(RecordList.Packages, package.FormKey)),
            (npc, new SetLink(RecordLink.DefaultOutfit, sleep.FormKey)),
            (npc, new SetLink(RecordLink.SleepOutfit, sleep.FormKey)),
            (npc, new SetLink(RecordLink.Skin, skin.FormKey)),
            (other, new AddKeyword(new KeywordForm(_marked.FormKey))),
        ];
        var readBack = new WriterReadBack("spid", Modlist);

        readBack.Write(edits);

        readBack.ShouldExpandAsWritten(edits, after => new TestRecords(after, _nord));
    }

    [Fact]
    public void RulesOverKeywordsPluginsAndLevelsReadBackWithTheFiltersTheWriterSays()
    {
        var gold = _master.MiscItems.AddNew("Gold001");
        var mark = new AddKeyword(new KeywordForm(_marked.FormKey));
        WrittenRule[] rules =
        [
            new(new AllOf([new RecordTypeIs("Npc"), new HasKeyword(new KeywordForm(_guard.FormKey))]), "Npc", [mark]),
            new(new AllOf([new RecordTypeIs("Npc"), new HasKeyword(new KeywordForm(_guard.FormKey)), new HasKeyword(new KeywordForm(_bandit.FormKey)),
                new Negated(new HasKeyword(new KeywordForm(_undead.FormKey)))]), "Npc", [mark, new DistributeItem(gold.FormKey, Count: 2)]),
            new(new AllOf([new RecordTypeIs("Npc"), new AnyOf([new HasKeyword(new KeywordForm(_guard.FormKey)), new HasKeyword(new KeywordForm(_bandit.FormKey))]),
                new AnyOf([new DefinedIn("Mod.esp", TextCase.AsciiInsensitive)]), new InRange(RecordField.Level, 10, 30)]), "Npc", [mark]),
            new(new AllOf([new RecordTypeIs("Npc"), new InRange(RecordField.Level, 5, null)]), "Npc", [mark]),
        ];
        var readBack = new WriterReadBack("spid", Modlist);

        var writer = readBack.Write([], rules);

        readBack.ShouldApplyRulesAsRead(writer, rules,
        [
            Npc(_mod, "ModGuard", 20, _guard),
            Npc(_master, "MasterGuard", 3, _guard),
            Npc(_mod, "BanditGuard", 12, _guard, _bandit),
            Npc(_mod, "DraugrGuard", 40, _guard, _bandit, _undead),
            Npc(_mod, "Farmer", 2),
        ], after => new TestRecords(after, _nord));
    }

    private Npc Npc(SkyrimMod mod, string editorId, short level, params Keyword[] keywords)
    {
        var npc = mod.Npcs.AddNew(editorId);
        npc.Race.SetTo(_nord);
        npc.Configuration.Level = new NpcLevel { Level = level };
        npc.Keywords = [.. keywords.Select(k => k.ToLink())];
        return npc;
    }
}
