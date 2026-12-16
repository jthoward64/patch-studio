// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisComplexSorterTests
{
    private const string PackFile = "Complex Sorter/Plugins/Pack.ini";
    private const string Header = "[Plugin]\nid = pack\nactiveDefault = true\nuseTagSet = FIS\n";
    private const string TagSet = "[TagSet.FIS]\nbra=[Bra]\nfirst=[TagA]\nmod=[TagB]\nmodfile=[TagC]\nmain=[TagD]\nring=[Ring]\nhelm=[Hat]\nhelm-armor=[Helm]\nclothes=[Clothes]\nhit=[Hit]\nradio=[Radio]\nrecruit=[Recruit]\n";

    private static readonly string[] Defined = ["Bra", "TagA", "TagB", "TagC", "TagD", "Ring", "Hat", "Helm", "Clothes", "Hit", "Radio", "Recruit"];

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void APackRuleSuggestsItsTagWithItsIdentSectionAndLineAndTakingItWritesTheTag()
    {
        var bra = Armor("Gear_Bra", [36]);
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.ARMO]\nEDID equals Gear_Bra = bra\n" + TagSet;
        var session = BuiltPatchers.Open("fis", modlist);

        var suggestion = session.Recipes.Single().Suggest(modlist.Context(bra), RecipeAsk.Shown(modlist)).ShouldHaveSingleItem();

        suggestion.ShouldBe(new Suggestion("fis:Bra", "Complex Sorter rule bra in [Rules.ARMO]", Rule: new RuleSource(PackFile, 6)));
        session.Traits.Single(t => t.Info.Name == "Bra").Expand(modlist.Context(bra)).ShouldBe(
        [
            new Edit(bra.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Bra]")),
        ]);
    }

    [Fact]
    public void PackRulesTagRadioMessagesAndBeaconsAsTheyTagItems()
    {
        var station = _mod.Messages.AddNew("Gear_RadioStation");
        station.Name = "Gear Radio";
        var note = _mod.Messages.AddNew("Gear_Note");
        note.Name = "A Note";
        var beacon = _mod.Activators.AddNew("Gear_Beacon");
        beacon.Name = "Recruitment Beacon";
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.MESG]\nEDID contains Radio = radio\n[Rules.ACTI]\nEDID contains Beacon = recruit\n" + TagSet;
        var session = BuiltPatchers.Open("fis", modlist);
        var recipe = session.Recipes.Single();

        recipe.RecordTypes.ShouldContain("Message");
        recipe.RecordTypes.ShouldContain("Activator");
        session.Traits.Single(t => t.Info.Name == "Radio").AppliesTo(modlist.Context(station)).ShouldBeTrue();
        recipe.Suggest(modlist.Context(station), RecipeAsk.Shown(modlist)).ShouldBe([new Suggestion("fis:Radio", "Complex Sorter rule radio in [Rules.MESG]", Rule: new RuleSource(PackFile, 6))]);
        recipe.Suggest(modlist.Context(beacon), RecipeAsk.Shown(modlist)).ShouldBe([new Suggestion("fis:Recruit", "Complex Sorter rule recruit in [Rules.ACTI]", Rule: new RuleSource(PackFile, 8))]);
        recipe.Suggest(modlist.Context(note), RecipeAsk.Shown(modlist)).ShouldBeEmpty();
        session.Traits.Single(t => t.Info.Name == "Radio").Expand(modlist.Context(station)).ShouldBe(
        [
            new Edit(station.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Radio]")),
        ]);
    }

    [Theory]
    [InlineData(true, true, true, "TagA")]
    [InlineData(false, true, true, "TagB")]
    [InlineData(false, false, true, "TagC")]
    [InlineData(false, false, false, "TagD")]
    public void RulesRunBeforeAllThenThePluginsModRulesThenTheModsOwnFileThenMain(bool beforeAll, bool pluginMod, bool modFile, string tag)
    {
        var item = Armor("Gear_Item", [36]);
        var modlist = Modlist();
        modlist.Files[PackFile] = Header
            + "[Rules.ARMO]\nEDID equals Gear_Item = main\n"
            + (beforeAll ? "[Rules.ARMO.beforeAll]\nEDID equals Gear_Item = first\n" : "")
            + (pluginMod ? "[Mod.Gear.esp.Rules.ARMO]\nEDID equals Gear_Item = mod\n" : "")
            + TagSet;
        if (modFile)
        {
            modlist.Files["Complex Sorter/Rules (Mods)/Gear.ini"] = "[ARMO]\nEDID equals Gear_Item = modfile\n";
        }

        Tag(modlist, item).ShouldBe(tag);
    }

    [Fact]
    public void AnAfterMatchRuleChangesTheTagFoundAndGivesItsLineAndAPrefilterIgnoreLeavesThePackOut()
    {
        var ring = Armor("Gear_Ring", [51]);
        var hidden = Armor("Gear_Hidden", [51]);
        var modlist = Modlist();
        modlist.Files[PackFile] = Header
            + "[Rules.ARMO.prefilter]\nEDID beginsWith Gear_Hidden = IGNORE\n* = KEEP\n"
            + "[Rules.ARMO]\n* = main\n"
            + "[Rules.ARMO.afterMatch]\nSPECIAL:TagIdent equals main, BP hasFlag \"51 - Ring\" = ring\n"
            + TagSet;
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        recipe.Suggest(modlist.Context(ring), RecipeAsk.Shown(modlist)).ShouldBe([new Suggestion("fis:Ring", "Complex Sorter rule ring in [Rules.ARMO.afterMatch]", Rule: new RuleSource(PackFile, 11))]);
        recipe.Suggest(modlist.Context(hidden), RecipeAsk.Shown(modlist)).ShouldBe([new Suggestion("fis:Ring", "Takes slots 51")]);
    }

    [Theory]
    [InlineData("activeDefault = false", false)]
    [InlineData("activeDefault = true\nrequiredPlugins = cpp_itemSorterTags", true)]
    [InlineData("activeDefault = true\nrequiredPlugins = other_plugin", false)]
    [InlineData("activeDefault = true\nrequiredPlugins = other_plugin, cpp_itemSorterTags", true)]
    [InlineData("activeDefault = true\nrequiredDataFiles = Interface\\Missing.swf", false)]
    [InlineData("activeDefault = true\nrequiredDataFiles = Interface\\Present.swf + NOT:Interface\\Missing.swf", true)]
    [InlineData("activeDefault = true\nrequiredFiles = Missing.esp", false)]
    [InlineData("activeDefault = true\nrequiredFiles = Gear.esp", true)]
    public void APluginRunsWhenOnByDefaultAndItsRequirementsAreMet(string settings, bool runs)
    {
        var item = Armor("Gear_Item", [36]);
        var modlist = Modlist();
        modlist.Files["Interface/Present.swf"] = "";
        modlist.Files[PackFile] = $"[Plugin]\nid = pack\nuseTagSet = FIS\n{settings}\n[Rules.ARMO]\n* = hit\n{TagSet}";

        Tag(modlist, item).ShouldBe(runs ? "Hit" : "Clothes");
    }

    [Fact]
    public void ArmorTakesAnIdentsArmorVariantClothesItsOwnAndAnUnknownIdentItsFallback()
    {
        var helmet = Armor("Gear_Helmet", [30], rating: 10, "ObjectTypeArmor");
        var hat = Armor("Gear_Hat", [30]);
        var odd = Armor("Gear_Odd", [30]);
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.ARMO]\nEDID equals Gear_Odd = rare\n* = helm\n" + TagSet + "[TagSet.Fallbacks]\nrare=gone\ngone=ring\n";

        (Tag(modlist, helmet), Tag(modlist, hat), Tag(modlist, odd)).ShouldBe(("Helm", "Hat", "Ring"));
    }

    [Fact]
    public void ARuleTestingWhatIsNotReadIsLeftOutWholeAndCounted()
    {
        var item = Armor("Gear_Item", [36]);
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.ARMO]\n"
            + "\"DNAM - Data\\Animation Type\" equals Grenade = ring\n"
            + "\"ACBS\\Flags\" hasFlag Essential = ring\n"
            + "EDID hasFlag Gear_Item = ring\n"
            + "SPECIAL:GetVar:x equals 1 = ring\n"
            + "TagIdent equals Device = ring\n"
            + "$bSetting, EDID equals Gear_Item = ring\n"
            + "EDID equals Gear_Item = SPECIAL:PregReplace:FULL:a:b\n"
            + "* = hit\n" + TagSet;
        var log = new FakeLogger();

        var recipe = BuiltPatchers.Get("fis").Open(modlist, log).Session.ShouldNotBeNull().Recipes.Single();

        recipe.Suggest(modlist.Context(item), RecipeAsk.Shown(modlist)).Single().Trait.ShouldBe("fis:Hit");
        log.Lines.ShouldHaveSingleItem().ShouldContain("Left out 6 Complex Sorter rules", Case.Sensitive);
    }

    [Fact]
    public void ALaterPluginFileOverridesAnEarlierOneAndChoosesTheTagSet()
    {
        var item = Armor("Gear_Item", [36]);
        var modlist = Modlist();
        modlist.Files["Complex Sorter/Plugins/A.ini"] = "[Plugin]\nid = a\nactiveDefault = true\nuseTagSet = FIS\n[Rules.ARMO]\n* = first\n" + TagSet;
        modlist.Files["Complex Sorter/Plugins/B.ini"] = "[Plugin]\nid = b\nactiveDefault = true\nuseTagSet = Mine\n[Rules.ARMO]\n* = second\n[TagSet.Mine]\nsecond=[TagD]\n";

        Tag(modlist, item).ShouldBe("TagD");
    }

    [Theory]
    [InlineData("EDID equals gear_item", true)]
    [InlineData("EDID beginsWith gear_", false)]
    [InlineData("EDID beginsWith Gear_", true)]
    [InlineData("EDID endsWith _Item", true)]
    [InlineData("FULL contains \"black lace\"", true)]
    [InlineData("KEYWORDS contains Kw_A|Kw_B", true)]
    [InlineData("KEYWORDS contains Kw_C", false)]
    [InlineData("BP hasFlag \"35 - R Hand|51 - Ring\"", true)]
    [InlineData("BP hasOnlyFlags \"34 - L Hand|35 - R Hand|30 - Hair Top\"", true)]
    [InlineData("BP hasOnlyFlags \"34 - L Hand\"", false)]
    [InlineData("BP:flagsCount numEquals 3", true)]
    [InlineData("BPNotFace:flagsCount numEquals 2", true)]
    [InlineData("BP:flagsCount greaterThan 3", false)]
    [InlineData("not SPECIAL:IsArmor", true)]
    [InlineData("\"Record Header\\Record Flags\\Non-Playable\" equals 1", false)]
    [InlineData("SPECIAL:MasterESP equals Gear", true)]
    [InlineData("EDID equals Gear_Item, not KEYWORDS contains Kw_B", false)]
    public void ConditionsTestAsComplexSorterTestsThem(string condition, bool holds)
    {
        var item = Armor("Gear_Item", [30, 34, 35], rating: 0, "Kw_B");
        item.Name = "Black Lace Gloves";
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + $"[Rules.ARMO]\n{condition} = hit\n* = clothes\n" + TagSet;

        Tag(modlist, item).ShouldBe(holds ? "Hit" : "Clothes");
    }

    [Fact]
    public void WeaponRulesReadTheAnimationTypeAndTheNamingRulesEditorId()
    {
        var rule = _mod.InstanceNamingRules.AddNew("dn_Test");
        var grenade = _mod.Weapons.AddNew("Gear_Grenade");
        grenade.Name = "Grenade";
        grenade.AnimationType = Weapon.AnimationTypes.Grenade;
        var gun = _mod.Weapons.AddNew("Gear_Gun");
        gun.Name = "Gun";
        gun.InstanceNaming.SetTo(rule);
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.WEAP]\n\"DNAM - Data\\Animation Type\" equals Grenade = ring\nINRD:link:EDID equals dn_Test = hit\n" + TagSet;
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();

        recipe.Suggest(modlist.Context(grenade), RecipeAsk.Shown(modlist)).Single().Trait.ShouldBe("fis:Ring");
        recipe.Suggest(modlist.Context(gun), RecipeAsk.Shown(modlist)).Single().Trait.ShouldBe("fis:Hit");
    }

    [Fact]
    public void ANamingRuleTakesThePacksEntriesAfterHandPickedOnesWithModRulesAndExtensionsFirst()
    {
        var rule = _mod.InstanceNamingRules.AddNew("dn_CommonGun");
        var grip = _mod.Keywords.AddNew("dn_HasGrip_Rifle");
        var laser = _mod.Keywords.AddNew("ma_LaserGun");
        var modlist = Modlist();
        modlist.Files[PackFile] = Header
            + "[INNR.dn_CommonGun.extend]\nma_LaserGun=first\n"
            + "[INNR.dn_CommonGun.replace]\ndn_HasGrip_Rifle,ma_LaserGun=hit\nma_Missing=ring\nMODIFICATION_INSTRUCTIONS = check:1 neworder:0\n*=clothes\n"
            + "[INNR.dn_Other.replace]\nUSE_SECTION=dn_CommonGun\n"
            + TagSet;
        modlist.Files["Complex Sorter/Rules (Mods)/Gear.ini"] = "[INNR_RULES:dn_CommonGun]\nma_LaserGun=mod\n";
        var log = new FakeLogger();
        var session = BuiltPatchers.Get("fis").Open(modlist, log).Session.ShouldNotBeNull();
        var trait = session.Traits.Single(t => t.Info.Name == "configuration");
        var context = modlist.Context(rule);

        trait.AppliesTo(context).ShouldBeTrue();
        DeclaredTypes.ShouldCover(trait, modlist, _mod);
        var layout = session.Layout.ShouldBeOfType<PatchStudio.Contract.Layout.TraitSection>();
        layout.Children[0].ShouldBeOfType<PatchStudio.Contract.Layout.TraitChoice>();
        var checkboxes = layout.Children[1].ShouldBeOfType<PatchStudio.Contract.Layout.TraitCheckboxes>();
        (checkboxes.Name, checkboxes.Traits.Single()).ShouldBe(("Naming rule", "configuration"));
        trait.Expand(context).Select(e => e.Change).ShouldBe(
        [
            new AddNamingRuleEntry(0, "[TagA]", [new KeywordForm(laser.FormKey)], Order: 1),
            new AddNamingRuleEntry(0, "[TagB]", [new KeywordForm(laser.FormKey)], Order: 1),
            new AddNamingRuleEntry(0, "[Hit]", [new KeywordForm(grip.FormKey), new KeywordForm(laser.FormKey)], Order: 1),
            new AddNamingRuleEntry(0, "[Clothes]", [], Order: 1),
        ]);
        session.Recipes.Single().Suggest(context, RecipeAsk.Shown(modlist)).ShouldBe([new Suggestion("fis:configuration", "Complex Sorter rules for dn_CommonGun")]);
        var configured = EffectiveContext.Of(context, trait.Expand(context), modlist);
        trait.IsPresent(configured).ShouldBeTrue();
        session.Recipes.Single().Suggest(configured, RecipeAsk.Shown(modlist)).ShouldBeEmpty();
        log.Lines.ShouldHaveSingleItem().ShouldContain("Left out 1 Complex Sorter rules", Case.Sensitive);
    }

    [Fact]
    public void ARuleSectionUsedByAnotherAndARuleAlreadyHoldingItsEntriesAreTakenAsTheyAre()
    {
        var other = _mod.InstanceNamingRules.AddNew("dn_Other");
        var held = _mod.InstanceNamingRules.AddNew("dn_Held");
        held.RuleSets.Add(new InstanceNamingRuleSet { Names = [new InstanceNamingRule { Name = "[Picked]" }, new InstanceNamingRule { Name = "[Clothes]" }] });
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[INNR.dn_Shared.replace]\n*=clothes\n[INNR.dn_Other.replace]\nUSE_SECTION=dn_Shared\n[INNR.dn_Held.replace]\n*=clothes\n" + TagSet;
        var session = BuiltPatchers.Open("fis", modlist);
        var trait = session.Traits.Single(t => t.Info.Name == "configuration");

        trait.Expand(modlist.Context(other)).Select(e => e.Change).ShouldBe([new AddNamingRuleEntry(0, "[Clothes]", [], Order: 1)]);
        trait.IsPresent(modlist.Context(held)).ShouldBeTrue();
        trait.IsPresent(modlist.Context(other)).ShouldBeFalse();
        session.Recipes.Single().Suggest(modlist.Context(held), RecipeAsk.Shown(modlist)).ShouldBeEmpty();
    }

    [Fact]
    public void AModsOwnNamingRuleTakesTheGunOrMeleeSectionByTheWeaponsItNames()
    {
        var gunRule = _mod.InstanceNamingRules.AddNew("Mod_dn_Gun");
        var bladeRule = _mod.InstanceNamingRules.AddNew("Mod_dn_Blade");
        var unused = _mod.InstanceNamingRules.AddNew("Mod_dn_Unused");
        var gun = _mod.Weapons.AddNew("Mod_Gun");
        gun.AnimationType = Weapon.AnimationTypes.Gun;
        gun.InstanceNaming.SetTo(gunRule);
        var blade = _mod.Weapons.AddNew("Mod_Blade");
        blade.AnimationType = Weapon.AnimationTypes.OneHandSword;
        blade.InstanceNaming.SetTo(bladeRule);
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[INNR._custom_INNR_guns.replace]\n*=hit\n[INNR._custom_INNR_melee.replace]\n*=ring\n" + TagSet;
        var trait = BuiltPatchers.Open("fis", modlist).Traits.Single(t => t.Info.Name == "configuration");

        trait.Expand(modlist.Context(gunRule)).Select(e => e.Change).ShouldBe([new AddNamingRuleEntry(0, "[Hit]", [], Order: 1)]);
        trait.Expand(modlist.Context(bladeRule)).Select(e => e.Change).ShouldBe([new AddNamingRuleEntry(0, "[Ring]", [], Order: 1)]);
        trait.AppliesTo(modlist.Context(unused)).ShouldBeFalse();
    }

    [Fact]
    public void ARunTagsWithTheTagSetPickedAndLeavesPatchStudiosOwnRulesOutWhenTurnedOff()
    {
        var bra = Armor("Gear_Bra", [36]);
        var ring = Armor("Gear_Ring", [51]);
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.ARMO]\nEDID equals Gear_Bra = bra\n" + TagSet + "[TagSet.Other]\nbra=[Ring]\n";
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();
        var tagSet = recipe.Settings.OfType<ChoiceSetting>().ShouldHaveSingleItem();
        var own = recipe.Settings.OfType<ToggleSetting>().Single(s => s.Id == "own-rules");

        tagSet.Choices.Select(c => (c.Id, c.Label)).ShouldBe([("", "As set in Complex Sorter (FIS2)"), ("FIS1", "FIS1"), ("FIS2", "FIS2"), ("Other", "Other")]);
        (tagSet.Default, own.Default).ShouldBe(("", true));
        Suggested(bra, new() { ["tag-set"] = "Other" }).ShouldBe(["fis:Ring"]);
        Suggested(bra, []).ShouldBe(["fis:Bra"]);
        Suggested(ring, []).ShouldBe(["fis:Ring"]);
        Suggested(ring, new() { ["own-rules"] = false }).ShouldBeEmpty();
        Suggested(bra, new() { ["own-rules"] = false }).ShouldBe(["fis:Bra"]);

        List<string> Suggested(Armor armor, Dictionary<string, object> settings) =>
            [.. recipe.Suggest(modlist.Context(armor), RecipeAsks.Run(modlist) with { Settings = settings }).Select(s => s.Trait)];
    }

    [Fact]
    public void ATaggedItemIsRetaggedOnlyWhenTheRunReplacesItsTagAndNotWithTheTagItShows()
    {
        var bra = Armor("Gear_Bra", [36]);
        bra.Name = "[Hat] Gear";
        var hat = Armor("Gear_Hat", [36]);
        hat.Name = "[Bra] Gear";
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.ARMO]\n* = bra\n" + TagSet;
        var recipe = BuiltPatchers.Open("fis", modlist).Recipes.Single();
        var replacing = RecipeAsks.Run(modlist) with { Replacing = new HashSet<string> { "fis:Hat", "fis:Bra" } };

        recipe.Suggest(modlist.Context(bra), RecipeAsks.Run(modlist)).ShouldBeEmpty();
        recipe.Suggest(modlist.Context(bra), replacing).Select(s => s.Trait).ShouldBe(["fis:Bra"]);
        recipe.Suggest(modlist.Context(hat), replacing).ShouldBeEmpty();
    }

    [Theory]
    [InlineData(GroupChoice.Replace, "Bra")]
    [InlineData(GroupChoice.Skip, null)]
    [InlineData(GroupChoice.Merge, null)]
    public void AnItemSortingRunRetagsATaggedItemOnlyWhenItsFisGroupIsReplaced(GroupChoice choice, string? tag)
    {
        var item = Armor("Gear_Item", [36]);
        item.Name = "[Hat] Gear";
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.ARMO]\n* = bra\n" + TagSet;
        var sessions = PatcherSessions.Open([BuiltPatchers.Get("fis")], modlist);
        var context = modlist.Context(item);
        var sorting = RecipeRunType.Of(sessions).Single(t => t.Id == RecipeType.ItemSorting);
        var ask = sorting.Ask(sessions, sorting.Recipes, new Dictionary<string, GroupChoice> { ["FIS"] = choice }, null, new Dictionary<string, object>());

        var run = RecipeRuns.Run(sessions, GestureReplay.Replay([], sessions, _ => context), [context], modlist, _ => [], ask, TestContext.Current.CancellationToken);

        RecipeRuns.Actions([run]).OfType<ApplyTrait>().Select(a => a.Trait).ShouldBe(tag is null ? [] : [$"fis:{tag}"]);
    }

    private static string? Tag(TestModlist modlist, Armor item) =>
        BuiltPatchers.Open("fis", modlist).Recipes.Single().Suggest(modlist.Context(item), RecipeAsk.Shown(modlist)).SingleOrDefault()?.Trait["fis:".Length..];

    private Armor Armor(string editorId, int[] slots, int rating = 0, params string[] keywords)
    {
        var armor = _mod.Armors.AddNew(editorId);
        armor.Name = "Gear";
        armor.ArmorRating = (ushort)rating;
        armor.BipedBodyTemplate = new BipedBodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of(slots) };
        armor.Keywords = [.. keywords.Select(k => (_mod.Keywords.FirstOrDefault(x => x.EditorID == k) ?? _mod.Keywords.AddNew(k)).ToLink())];
        return armor;
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] =
            $"""<TagConfiguration><tags iconLibraryFile="Lib.swf">{string.Concat(Defined.Select(t => $"""<tag keyword="{t}" icon="I.{t}" />"""))}</tags></TagConfiguration>""";
        return modlist;
    }
}
