// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using Shouldly;

namespace PatchStudio.Core.Tests.Rules;

public sealed class RuleFilterTests
{
    private static readonly RuleFilter Yes = new AllOf([]);
    private static readonly RuleFilter No = new AnyOf([]);
    private static readonly RuleFilter Unknown = new Chance(50);

    private readonly SkyrimMod _base = new(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _heavy;
    private readonly Keyword _clothing;
    private readonly Armor _cuirass;
    private readonly TestModlist _modlist;

    public RuleFilterTests()
    {
        _heavy = _base.Keywords.AddNew("ArmorHeavy");
        _clothing = _base.Keywords.AddNew("ArmorClothing");
        _cuirass = _base.Armors.AddNew("SteelCuirass");
        _cuirass.Name = "Steel Cuirass";
        _cuirass.Weight = 35;
        _cuirass.Keywords = [_heavy.ToLink()];
        _cuirass.BodyTemplate = new BodyTemplate { FirstPersonFlags = BipedObjectFlag.Body | BipedObjectFlag.Hands };
        _modlist = new TestModlist(GameRelease.SkyrimSE, _base);
    }

    private IRecordContext Cuirass => _modlist.Context(_cuirass);

    private bool? On(RuleFilter filter) => filter.Matches(Cuirass, _modlist);

    [Fact]
    public void AModelPathIsMatchedIgnoringTheCaseOfAToZWithoutAllocating()
    {
        var gem = _base.MiscItems.AddNew("Gem");
        gem.Model = new Model { File = @"Clutter\Gems\Ruby.nif" };
        var record = EffectiveContext.From(_modlist.Context(gem), _modlist);
        RecordMatch Text(TextMatch match, string text) => new TextMatches(TextSource.Model, match, text, TextCase.AsciiInsensitive).Compile(_modlist);
        var (contains, equals) = (Text(TextMatch.Contains, @"GEMS\RUBY"), Text(TextMatch.Equals, @"clutter\gems\ruby.NIF"));

        (contains(record), equals(record), Text(TextMatch.Contains, "Sapphire")(record), Text(TextMatch.Equals, "Ruby.nif")(record)).ShouldBe((true, true, false, false));
        var before = GC.GetAllocatedBytesForCurrentThread();
        var matched = Matched(contains, equals, record);
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        (matched, allocated).ShouldBe((200, 0L));
    }

    [Fact]
    public void AllOfAndAnyOfCombineThreeValued()
    {
        On(Yes).ShouldBe(true);
        On(No).ShouldBe(false);
        On(Unknown).ShouldBeNull();
        On(new AllOf([Yes, Unknown])).ShouldBeNull();
        On(new AllOf([Unknown, No])).ShouldBe(false);
        On(new AnyOf([No, Unknown])).ShouldBeNull();
        On(new AnyOf([Unknown, Yes])).ShouldBe(true);
        On(new Negated(Yes)).ShouldBe(false);
        On(new Negated(Unknown)).ShouldBeNull();
        On(new Chance(100)).ShouldBe(true);
    }

    [Fact]
    public void ALinkedRecordFilterMatchesTheRecordTheLinkNamesWhenItIsOfTheType()
    {
        var race = _base.Races.AddNew("NordRace");
        race.Keywords = [_heavy.ToLink()];
        var nord = _base.Npcs.AddNew("Nord");
        nord.Race.SetTo(race);
        var raceless = _base.Npcs.AddNew("Raceless");
        var modlist = new TestModlist(GameRelease.SkyrimSE, _base);
        var heavy = new HasKeyword(new KeywordForm(_heavy.FormKey));

        new LinkedRecord(RecordLink.Race, "Race", heavy).Matches(modlist.Context(nord), modlist).ShouldBe(true);
        new LinkedRecord(RecordLink.Race, "Race", new Negated(heavy)).Matches(modlist.Context(nord), modlist).ShouldBe(false);
        new LinkedRecord(RecordLink.Race, "Npc", heavy).Matches(modlist.Context(nord), modlist).ShouldBe(false);
        new LinkedRecord(RecordLink.Race, "Race", heavy).Matches(modlist.Context(raceless), modlist).ShouldBe(false);
    }

    [Fact]
    public void SetsOfFormsAndKeywordsInAnAnyOfMatchAsTheirFiltersWouldOneByOne()
    {
        RuleFilter heavy = new HasKeyword(new KeywordForm(_heavy.FormKey));
        RuleFilter clothing = new HasKeyword(new KeywordForm(_clothing.FormKey));
        RuleFilter cuirass = new FormIs(_cuirass.FormKey);
        RuleFilter other = new FormIs(_clothing.FormKey);

        On(new AnyOf([clothing, other, new AnyOf([heavy])])).ShouldBe(true);
        On(new AnyOf([clothing, other])).ShouldBe(false);
        On(new AnyOf([clothing, Unknown, other])).ShouldBeNull();
        On(new AnyOf([Unknown, clothing, cuirass])).ShouldBe(true);
        On(new AllOf([new AllOf([heavy, cuirass]), Unknown])).ShouldBeNull();
        On(new AllOf([Unknown, new AllOf([heavy, clothing])])).ShouldBe(false);
    }

    [Fact]
    public void AFilterOnlyTheGameCanDecideCanNeverMatch()
    {
        var model = new FrameworkFilter("kid", "model", "armor.nif");
        var heavy = new HasKeyword(new KeywordForm(_heavy.FormKey));

        model.CanMatch.ShouldBeFalse();
        Unknown.CanMatch.ShouldBeFalse();
        new Chance(100).CanMatch.ShouldBeTrue();
        new Negated(model).CanMatch.ShouldBeFalse();
        new Negated(new Chance(100)).CanMatch.ShouldBeFalse();
        new AnyOf([model, heavy]).CanMatch.ShouldBeTrue();
        new AllOf([model, heavy]).CanMatch.ShouldBeFalse();
        new AllOf([new Negated(new AnyOf([])), heavy]).CanMatch.ShouldBeTrue();
        new AnyOf([]).CanMatch.ShouldBeFalse();
        new AllOf([]).CanMatch.ShouldBeTrue();
    }

    [Fact]
    public void RecordFiltersMatchTypeFormAndDefiningPlugin()
    {
        On(new RecordTypeIs("Armor")).ShouldBe(true);
        On(new RecordTypeIs("Weapon")).ShouldBe(false);
        On(new FormIs(_cuirass.FormKey)).ShouldBe(true);
        On(new FormIs(_heavy.FormKey)).ShouldBe(false);
        On(new DefinedIn("Base.esm", TextCase.Exact)).ShouldBe(true);
        On(new DefinedIn("base.ESM", TextCase.Exact)).ShouldBe(false);
        On(new DefinedIn("base.ESM", TextCase.AsciiInsensitive)).ShouldBe(true);
    }

    [Fact]
    public void AnOverrideDoesNotMakeAPluginDefineTheRecord()
    {
        var patch = new SkyrimMod(ModKey.FromFileName("Patch.esp"), SkyrimRelease.SkyrimSE);
        var overridden = patch.Armors.GetOrAddAsOverride(_cuirass);
        var modlist = new TestModlist(GameRelease.SkyrimSE, _base, patch);

        new DefinedIn("Patch.esp", TextCase.AsciiInsensitive).Matches(modlist.Context(overridden), modlist).ShouldBe(false);
        new DefinedIn("Base.esm", TextCase.AsciiInsensitive).Matches(modlist.Context(overridden), modlist).ShouldBe(true);
    }

    [Fact]
    public void KeywordsMatchByFormOrByEditorId()
    {
        On(new HasKeyword(new KeywordForm(_heavy.FormKey))).ShouldBe(true);
        On(new HasKeyword(new KeywordForm(_clothing.FormKey))).ShouldBe(false);
        On(new HasKeyword(new RuntimeKeyword("ArmorHeavy"))).ShouldBe(true);
        On(new HasKeyword(new RuntimeKeyword("ArmorClothing"))).ShouldBe(false);
    }

    [Fact]
    public void TextMatchesFoldOnlyAsciiLettersWhenAskedTo()
    {
        On(new TextMatches(TextSource.EditorId, TextMatch.Equals, "SteelCuirass", TextCase.Exact)).ShouldBe(true);
        On(new TextMatches(TextSource.EditorId, TextMatch.Equals, "steelcuirass", TextCase.Exact)).ShouldBe(false);
        On(new TextMatches(TextSource.EditorId, TextMatch.Equals, "steelcuirass", TextCase.AsciiInsensitive)).ShouldBe(true);
        On(new TextMatches(TextSource.EditorId, TextMatch.Equals, "Steel", TextCase.AsciiInsensitive)).ShouldBe(false);
        On(new TextMatches(TextSource.Name, TextMatch.Contains, "EL CUI", TextCase.AsciiInsensitive)).ShouldBe(true);
        On(new TextMatches(TextSource.Name, TextMatch.Contains, "EL CUI", TextCase.Exact)).ShouldBe(false);
        On(new TextMatches(TextSource.KeywordEditorIds, TextMatch.Contains, "heavy", TextCase.AsciiInsensitive)).ShouldBe(true);
        On(new TextMatches(TextSource.KeywordEditorIds, TextMatch.Contains, "Clothing", TextCase.AsciiInsensitive)).ShouldBe(false);

        _cuirass.Name = "Cuirasse d'Été";
        On(new TextMatches(TextSource.Name, TextMatch.Contains, "D'ÉTé", TextCase.AsciiInsensitive)).ShouldBe(true);
        On(new TextMatches(TextSource.Name, TextMatch.Contains, "d'été", TextCase.AsciiInsensitive)).ShouldBe(false);
    }

    [Fact]
    public void ARecordWithoutTheTextNeverMatchesIt()
    {
        _cuirass.Name = null;

        On(new TextMatches(TextSource.Name, TextMatch.Contains, "", TextCase.Exact)).ShouldBe(false);
        On(new TextMatches(TextSource.EditorId, TextMatch.Contains, "", TextCase.Exact)).ShouldBe(true);
    }

    [Fact]
    public void TraitFiltersReadFieldsAndSlots()
    {
        On(new InRange(RecordField.Weight, 35, 35)).ShouldBe(true);
        On(new InRange(RecordField.Weight, null, 34.9)).ShouldBe(false);
        On(new InRange(RecordField.Weight, 30, null)).ShouldBe(true);
        On(new InRange(RecordField.Damage, null, null)).ShouldBe(false);
        _cuirass.Weight = 0.7f;
        On(new InRange(RecordField.Weight, 0.7, 0.7)).ShouldBe(true);
        On(new InRange(RecordField.Weight, null, 0.69999)).ShouldBe(false);
        // two whole numbers a float cannot tell apart
        _cuirass.Value = 16_777_217;
        On(new InRange(RecordField.Value, null, 16_777_216)).ShouldBe(false);
        On(new InRange(RecordField.Value, 16_777_217, 16_777_217)).ShouldBe(true);
        On(new HasBipedSlot(32)).ShouldBe(true);
        On(new HasBipedSlot(33)).ShouldBe(true);
        On(new HasBipedSlot(34)).ShouldBe(false);
    }

    [Fact]
    public void ListFiltersReadAnNpcsFactionsAndARecordWithoutTheListNeverMatches()
    {
        var town = _base.Factions.AddNew("TownFaction");
        var guild = _base.Factions.AddNew("GuildFaction");
        var guard = _base.Npcs.AddNew("Guard");
        guard.Factions.Add(new RankPlacement { Faction = town.ToLink(), Rank = -1 });

        new InList(RecordList.Factions, town.FormKey).Matches(_modlist.Context(guard), _modlist).ShouldBe(true);
        new InList(RecordList.Factions, guild.FormKey).Matches(_modlist.Context(guard), _modlist).ShouldBe(false);
        On(new InList(RecordList.Factions, town.FormKey)).ShouldBe(false);
        guard.Class.SetTo(new FormKey(_base.ModKey, 0xABC));
        new LinksTo(RecordLink.Class, new FormKey(_base.ModKey, 0xABC)).Matches(_modlist.Context(guard), _modlist).ShouldBe(true);
        new LinksTo(RecordLink.Class, town.FormKey).Matches(_modlist.Context(guard), _modlist).ShouldBe(false);
        On(new LinksTo(RecordLink.Class, town.FormKey)).ShouldBe(false);
    }

    [Fact]
    public void RulesThatAreEqualHashAlikeAndOnesOfTheSameSizeThatDifferDoNot()
    {
        Rule Make(string type, string name) => new(new AllOf([new RecordTypeIs(type), new AnyOf([new FormIs(_cuirass.FormKey), Unknown])]), [new SetName(name), new SetField(RecordField.Weight, 1)]);

        Make("Armor", "Plate").ShouldBe(Make("Armor", "Plate"));
        Make("Armor", "Plate").GetHashCode().ShouldBe(Make("Armor", "Plate").GetHashCode());
        new[] { Make("Armor", "Plate"), Make("Weapon", "Plate"), Make("Armor", "Mail") }.Select(r => r.GetHashCode()).Distinct().Count().ShouldBe(3);
        new[] { Make("Armor", "Plate").Filter, Make("Weapon", "Plate").Filter }.Select(f => f.GetHashCode()).Distinct().Count().ShouldBe(2);
    }

    [Fact]
    public void ARuleForAnEditChangesOnlyItsRecord()
    {
        var edit = new Edit(_cuirass.FormKey, new AddKeyword(new KeywordForm(_clothing.FormKey)));
        var other = _base.Armors.AddNew("IronCuirass");
        var rule = Rule.For(edit);

        rule.Changes.ShouldBe([edit.Change]);
        rule.Filter.Matches(Cuirass, _modlist).ShouldBe(true);
        rule.Filter.Matches(_modlist.Context(other), _modlist).ShouldBe(false);
        new AllOf([new FormIs(_cuirass.FormKey), Unknown]).Matches(Cuirass, _modlist).ShouldBeNull();
    }

    [Fact]
    public void RulesAndFiltersCompareByContent()
    {
        Rule Make() => new(
            new AllOf([new RecordTypeIs("Armor"), new AnyOf([new HasKeyword(new RuntimeKeyword("A")), new Negated(new FormIs(_cuirass.FormKey))])]),
            [new AddKeyword(new RuntimeKeyword("B")), new SetName("X")],
            new RuleSource("SKSE/x.ini", 3));

        Make().ShouldBe(Make());
        Make().GetHashCode().ShouldBe(Make().GetHashCode());
        (Make() with { Source = new RuleSource("SKSE/x.ini", 4) }).ShouldNotBe(Make());
        (Make() with { Changes = [new SetName("X")] }).ShouldNotBe(Make());
    }

    // how many of a hundred tries each filter matches
    private static int Matched(RecordMatch first, RecordMatch second, EffectiveContext record)
    {
        var matched = 0;
        for (var i = 0; i < 100; i++)
        {
            matched += (first(record) == true ? 1 : 0) + (second(record) == true ? 1 : 0);
        }
        return matched;
    }
}
