// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisComplexSorterTests
{
    private const string PackFile = "Complex Sorter/Plugins/Pack.ini";
    private const string Header = "[Plugin]\nid = pack\nactiveDefault = true\nuseTagSet = FIS\n";
    private const string TagSet = "[TagSet.FIS]\nbra=[Bra]\nfirst=[TagA]\nmod=[TagB]\nmodfile=[TagC]\nmain=[TagD]\nring=[Ring]\nhelm=[Hat]\nhelm-armor=[Helm]\nclothes=[Clothes]\nhit=[Hit]\n";

    private static readonly string[] Defined = ["Bra", "TagA", "TagB", "TagC", "TagD", "Ring", "Hat", "Helm", "Clothes", "Hit"];

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void APackRuleSuggestsItsTagAndTakingItWritesTheTag()
    {
        var bra = Armor("Gear_Bra", [36]);
        var modlist = Modlist();
        modlist.Files[PackFile] = Header + "[Rules.ARMO]\nEDID equals Gear_Bra = bra\n" + TagSet;
        var session = BuiltPatchers.Open("fis", modlist);

        var suggestion = session.Recipes.Single().Suggest(modlist.Context(bra), RecipeAsk.Shown).ShouldHaveSingleItem();

        suggestion.ShouldBe(new Suggestion("fis:Bra", "Complex Sorter rule in Complex Sorter/Plugins/Pack.ini"));
        session.Traits.Single(t => t.Info.Name == "Bra").Expand(modlist.Context(bra)).ShouldBe(
        [
            new Edit(bra.FormKey, new SetName("Gear")),
            new Edit(bra.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Bra]")),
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
    public void AnAfterMatchRuleChangesTheTagFoundAndAPrefilterIgnoreLeavesThePackOut()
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

        recipe.Suggest(modlist.Context(ring), RecipeAsk.Shown).ShouldBe([new Suggestion("fis:Ring", "Complex Sorter rule in Complex Sorter/Plugins/Pack.ini")]);
        recipe.Suggest(modlist.Context(hidden), RecipeAsk.Shown).ShouldBe([new Suggestion("fis:Ring", "Takes slots 51")]);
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
        modlist.Files[PackFile] = Header + "[Rules.ARMO]\nRNAM contains SuperMutantRace = ring\n$bSetting, EDID equals Gear_Item = ring\nEDID equals Gear_Item = SPECIAL:FindCustomTag:x\n* = hit\n" + TagSet;
        var log = new FakeLogger();

        var recipe = BuiltPatchers.Get("fis").Open(modlist, log).Session.ShouldNotBeNull().Recipes.Single();

        recipe.Suggest(modlist.Context(item), RecipeAsk.Shown).Single().Trait.ShouldBe("fis:Hit");
        log.Lines.ShouldHaveSingleItem().ShouldContain("Left out 3 Complex Sorter rules", Case.Sensitive);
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

        recipe.Suggest(modlist.Context(grenade), RecipeAsk.Shown).Single().Trait.ShouldBe("fis:Ring");
        recipe.Suggest(modlist.Context(gun), RecipeAsk.Shown).Single().Trait.ShouldBe("fis:Hit");
    }

    private static string? Tag(TestModlist modlist, Armor item) =>
        BuiltPatchers.Open("fis", modlist).Recipes.Single().Suggest(modlist.Context(item), RecipeAsk.Shown).SingleOrDefault()?.Trait["fis:".Length..];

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
