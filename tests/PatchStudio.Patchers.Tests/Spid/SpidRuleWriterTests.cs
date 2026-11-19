// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Spid;

public sealed class SpidRuleWriterTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly SkyrimMod _mods = new(ModKey.FromFileName("Mods.esp"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _guard;
    private readonly Keyword _undead;
    private readonly Keyword _actor;
    private readonly Keyword _marked;
    private readonly MiscItem _gold;
    private readonly Race _nord;

    public SpidRuleWriterTests()
    {
        (_guard, _undead, _actor, _marked) =
            (_master.Keywords.AddNew("GuardKw"), _master.Keywords.AddNew("ActorTypeUndead"), _master.Keywords.AddNew("ActorTypeNPC"), _master.Keywords.AddNew("Marked"));
        _gold = _master.MiscItems.AddNew("Gold001");
        _nord = _master.Races.AddNew("NordRace");
        _nord.Keywords = [_actor.ToLink()];
    }

    private AllOf Filter(params RuleFilter[] more) => new(
    [
        new RecordTypeIs("Npc"),
        new HasKeyword(new KeywordForm(_guard.FormKey)),
        new Negated(new HasKeyword(new KeywordForm(_undead.FormKey))),
        new AnyOf([new DefinedIn("Mods.esp", TextCase.AsciiInsensitive)]),
        new InRange(RecordField.Level, 10, null),
        .. more,
    ]);

    [Fact]
    public void WritesARuleAsOneLinePerChangeThatSpidGivesTheNpcsItsOwnReadingFinds()
    {
        var rule = new WrittenRule(Filter(), "Npc", [new AddKeyword(new KeywordForm(_marked.FormKey)), new DistributeItem(_gold.FormKey, Count: 3)]);
        var npcs = new Dictionary<string, Npc>
        {
            ["guard"] = Npc(_mods, "ModGuard", 20, _guard),
            ["in the master"] = Npc(_master, "MasterGuard", 20, _guard),
            ["too low"] = Npc(_mods, "YoungGuard", 5, _guard),
            ["undead"] = Npc(_mods, "DraugrGuard", 20, _guard, _undead),
            ["named like the keyword"] = Npc(_mods, "Impostor", 20, name: "guardkw"),
            ["by editor ID"] = Npc(_mods, "GuardKw", 20),
        };
        npcs["templated on the guard"] = Npc(_master, "Recruit", 20, _guard);
        npcs["templated on the guard"].Template.SetTo(npcs["guard"]);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _mods);
        modlist.Files[Po3Tweaks.Path] = "";
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        using var output = new TempTree();

        var asRead = writer.AsRead(rule).ShouldNotBeNull();
        writer.Write(new WriteRequest([], new Dictionary<FormKey, IRecordContext>(), modlist, output.Root, "Out") { Rules = [rule] });

        output.Lines("Out_DISTR.ini").ShouldBe(
        [
            "; Written by PatchStudio",
            "Keyword = Marked|GuardKw,-ActorTypeUndead|Mods.esp|10",
            $"Item = 0x{_gold.FormKey.ID:X}~Skyrim.esm|GuardKw,-ActorTypeUndead|Mods.esp|10|NONE|3",
        ]);
        var reread = new TestModlist(GameRelease.SkyrimSE, _master, _mods);
        reread.Files[Po3Tweaks.Path] = "";
        reread.Files["Out_DISTR.ini"] = File.ReadAllText(Path.Combine(output.Root, "Out_DISTR.ini"));
        var layer = BuiltPatchers.Open("spid", reread).RuntimeLayers.ShouldHaveSingleItem();
        layer.Connect(new Races(reread, _nord));
        var given = npcs.Where(n => layer.ExpandDeclared(reread.Context(n.Value)).Count > 0).Select(n => n.Key).ToList();
        given.ShouldBe(["guard", "named like the keyword", "by editor ID", "templated on the guard"], ignoreOrder: true);
        npcs.Where(n => asRead.Matches(modlist.Context(n.Value), modlist) == true).Select(n => n.Key).ShouldBe(given, ignoreOrder: true);
        layer.ExpandDeclared(reread.Context(npcs["guard"])).Select(e => e.Change)
            .ShouldBe([new AddKeyword(new KeywordForm(_marked.FormKey)), new DistributeItem(_gold.FormKey, Count: 3)], ignoreOrder: true);
    }

    [Fact]
    public void ReadsAKeywordAnNpcsRaceCarriesAsSpidDoes()
    {
        var plain = Npc(_mods, "Villager", 20);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _mods);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        var rule = new WrittenRule(
            new AllOf([new RecordTypeIs("Npc"), new HasKeyword(new KeywordForm(_actor.FormKey))]), "Npc", [new AddKeyword(new KeywordForm(_marked.FormKey))]);

        new HasKeyword(new KeywordForm(_actor.FormKey)).Matches(modlist.Context(plain), modlist).ShouldBe(false);
        writer.AsRead(rule).ShouldNotBeNull().Matches(modlist.Context(plain), modlist).ShouldBe(true);
    }

    [Fact]
    public void ARuleSpidCannotSayAsWrittenHasNoReading()
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master, _mods);
        var writer = BuiltPatchers.Open("spid", modlist).Writers.ShouldHaveSingleItem();
        var outfit = _master.Outfits.AddNew("Plain");
        Change mark = new AddKeyword(new KeywordForm(_marked.FormKey));

        writer.AsRead(new WrittenRule(Filter(), "Npc", [mark])).ShouldNotBeNull();
        writer.AsRead(new WrittenRule(Filter(new TextMatches(TextSource.Name, TextMatch.Contains, "Guard", TextCase.AsciiInsensitive)), "Npc", [mark])).ShouldBeNull();
        writer.AsRead(new WrittenRule(Filter(new InRange(RecordField.Weight, 10, null)), "Npc", [mark])).ShouldBeNull();
        writer.AsRead(new WrittenRule(Filter(), "Npc", [new SetLink(RecordLink.DefaultOutfit, outfit.FormKey)])).ShouldBeNull();
        writer.AsRead(new WrittenRule(Filter(), "Npc", [new RemoveKeyword(new KeywordForm(_guard.FormKey))])).ShouldBeNull();
        writer.AsRead(new WrittenRule(new AllOf([new RecordTypeIs("Npc"), new InRange(RecordField.Level, 10.5, null)]), "Npc", [mark])).ShouldBeNull();
        writer.AsRead(new WrittenRule(new AllOf([new RecordTypeIs("Npc"), new AnyOf([new DefinedIn("Mods", TextCase.AsciiInsensitive)])]), "Npc", [mark])).ShouldBeNull();
        writer.AsRead(new WrittenRule(new AllOf([new RecordTypeIs("Armor"), new HasKeyword(new KeywordForm(_guard.FormKey))]), "Armor", [mark])).ShouldBeNull();
    }

    private Npc Npc(SkyrimMod mod, string editorId, short level, params Keyword[] keywords) => Npc(mod, editorId, level, null, keywords);

    private Npc Npc(SkyrimMod mod, string editorId, short level, string? name, params Keyword[] keywords)
    {
        var npc = mod.Npcs.AddNew(editorId);
        npc.Name = name ?? editorId;
        npc.Race.SetTo(_nord);
        npc.Configuration.Level = new NpcLevel { Level = level };
        npc.Keywords = keywords.Length > 0 ? [.. keywords.Select(k => k.ToLink())] : null;
        return npc;
    }

    // races as the plugins leave them
    private sealed class Races(TestModlist modlist, params Race[] races) : IRuntimeRecords
    {
        public IProgress<RuntimeWork?> Progress { get; } = new Progress<RuntimeWork?>();

        public long Version => 0;

        public IReadOnlyList<IRecordContext> All(string recordType) => [.. races.Select(modlist.Context)];
    }
}
