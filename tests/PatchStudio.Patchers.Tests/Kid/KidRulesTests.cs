// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kid;

/// <summary>KID's reading, matching and ordering as docs/rule-syntax/kid.md maps them from its source.</summary>
public sealed class KidRulesTests
{
    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);
    private readonly Keyword _heavy;
    private readonly Keyword _fire;
    private readonly Keyword _frost;
    private readonly Armor _helmet;
    private readonly TestModlist _modlist;

    public KidRulesTests()
    {
        _heavy = _master.Keywords.AddNew("ArmorHeavy");
        _fire = _master.Keywords.AddNew("MagicDamageFire");
        _frost = _master.Keywords.AddNew("MagicDamageFrost");
        _helmet = _master.Armors.AddNew("IronHelmet");
        _helmet.Name = "Iron Helmet";
        _helmet.Keywords = [_heavy.ToLink()];
        _helmet.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Hair };
        _modlist = new TestModlist(GameRelease.SkyrimSE, _master);
    }

    private IRuntimeLayer Layer() => BuiltPatchers.Open("kid", _modlist).RuntimeLayers.ShouldHaveSingleItem();

    private IReadOnlyList<string> Added() =>
        [.. Layer().ExpandDeclared(_modlist.Context(_helmet)).Select(e => ((AddKeyword)e.Change).Keyword switch
        {
            KeywordForm form => _modlist.KeywordEditorId(form.FormKey)!,
            RuntimeKeyword runtime => runtime.EditorId,
            _ => "",
        })];

    [Fact]
    public void AnInstalledFileIsReadOnceWhileItStaysAsItIsAndAgainOnceItChangesAndAFileNotInstalledEachTime()
    {
        _modlist.Installs = true;
        _modlist.Files["a_KID.ini"] = "Keyword = MagicDamageFire|Armor";
        // the layers read, as a session holds its frameworks while it opens them again
        List<IRuntimeLayer> held = [];
        Contract.Rules.Rule Read()
        {
            held.Add(Layer());
            return held[^1].Rules.ShouldHaveSingleItem();
        }
        var first = Read();

        Read().ShouldBeSameAs(first);
        _modlist.Files["a_KID.ini"] = "Keyword = MagicDamageFrost|Armor";
        var changed = Read();
        changed.ShouldNotBeSameAs(first);
        changed.Changes.ShouldBe([new AddKeyword(new KeywordForm(_frost.FormKey))]);
        _modlist.Installs = false;
        Read().ShouldNotBeSameAs(Read());
        Added().ShouldBe(["MagicDamageFrost"]);
        held.Count.ShouldBe(5);
    }

    [Fact]
    public void AFilterWithLettersOutsideAsciiFindsTheName()
    {
        _helmet.Name = "Железный шлем";
        _modlist.Files["a_KID.ini"] = "Keyword = PS_Part|Armor|*шлем\nKeyword = PS_Whole|Armor|Железный шлем\nKeyword = PS_Other|Armor|*меч";

        Added().ShouldBe(["PS_Part", "PS_Whole"], ignoreOrder: true);
    }

    [Fact]
    public void FilesNeedKidInTheirNameInCapitalsALowercaseIniExtensionAndMustBeLoose()
    {
        _modlist.Files["a_kid.ini"] = "Keyword = PS_Lower|Armor";
        _modlist.Files["b_KID_v2.ini"] = "Keyword = PS_Versioned|Armor";
        _modlist.Files["c_KID.ini"] = "Keyword = PS_Archived|Armor";
        _modlist.Archived.Add("c_KID.ini");
        _modlist.Files["d_KID.INI"] = "Keyword = PS_Shouting|Armor";

        Added().ShouldBe(["PS_Versioned"]);
    }

    [Fact]
    public void OnlyKeysOutsideNamedSectionsCountAndTheGroupKeyIsExact()
    {
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_Top|Armor
            [Extra]
            Keyword = PS_Section|Armor
            []
            exclusivegroup = PS_NotAGroup|Armor
            """;

        Added().ShouldBe(["PS_Top", "PS_NotAGroup"], ignoreOrder: true);
    }

    [Fact]
    public void FieldsAndTraitTokensAreNotTrimmed()
    {
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_Spaced|Armor |NONE
            Keyword = PS_LooseTrait|Armor|NONE| LIGHT
            Keyword = PS_NoneInList|Armor|NONE,*helmet
            """;

        Added().ShouldBe(["PS_LooseTrait", "PS_NoneInList"], ignoreOrder: true);
    }

    [Fact]
    public void AnExclusionNamingNothingLoadedSkipsTheLineAndDropsAnAndGroup()
    {
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_OnlyMissing|Armor|-0x800~Missing.esp
            Keyword = PS_Group|Armor|ArmorHeavy+-0x800~Missing.esp,ArmorHeavy+*iron
            Keyword = PS_OnlyGroup|Armor|ArmorHeavy+-0x800~Missing.esp
            """;

        var layer = Layer();

        layer.ExpandDeclared(_modlist.Context(_helmet)).Select(e => ((RuntimeKeyword)((AddKeyword)e.Change).Keyword).EditorId).ShouldBe(["PS_Group"]);
        layer.Problems.Select(p => p.Text).ShouldContain(p => p.Contains("A_KID.ini:1", StringComparison.Ordinal) && p.Contains("A_KID.ini:3", StringComparison.Ordinal));
    }

    [Fact]
    public void AFormIdPastThirtyTwoBitsSkipsTheLineAsStoulThrowsOutOfRange()
    {
        _modlist.Files["A_KID.ini"] = $"""
            Keyword = PS_Huge|Armor|0x1{_helmet.FormKey.ID:X8}~Skyrim.esm
            Keyword = PS_Plain|Armor|0x{_helmet.FormKey.ID:X8}~Skyrim.esm
            """;

        Added().ShouldBe(["PS_Plain"]);
    }

    [Fact]
    public void AnAndGroupIsFoundThroughAMemberItDoesNotNegateEvenOneAnEarlierLineAdds()
    {
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_Late|Armor|-ArmorClothing+PS_Early
            Keyword = PS_Early|Armor|*helmet
            Keyword = PS_Never|Armor|-ArmorHeavy+PS_Early
            """;

        Added().ShouldBe(["PS_Early", "PS_Late"], ignoreOrder: true);
    }

    [Fact]
    public void APluginEntryMatchesTheLoadOrderInAnyCaseAndOneNotLoadedSkipsTheLine()
    {
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_Defined|Armor|SKYRIM.esm
            Keyword = PS_Missing|Armor|Missing.esp
            """;

        Added().ShouldBe(["PS_Defined"]);
    }

    [Fact]
    public void PartialStringsFindKeywordEditorIdsInAnyCase()
    {
        _modlist.Files["A_KID.ini"] = "Keyword = PS_Heavy|Armor|*ARMORheavy";

        Added().ShouldBe(["PS_Heavy"]);
    }

    // the first editor ID in ordinal order holding the string is the one waited for: ps_zlast at the very end of them all
    [Fact]
    public void APartialStringWaitsForTheFirstKeywordHoldingItThoughALaterLineCreatesIt()
    {
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_Waits|Armor|*zlast
            Keyword = PS_ZLast|Armor|ArmorHeavy
            """;

        Added().ShouldBe(["PS_ZLast", "PS_Waits"]);
    }

    [Fact]
    public void TheLastTraitOfAKindWinsAndOneNumberIsExact()
    {
        _helmet.ArmorRating = 20;
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_LastType|Armor|NONE|LIGHT,HEAVY
            Keyword = PS_LastSlot|Armor|NONE|30,31
            Keyword = PS_FirstSlot|Armor|NONE|31,30
            Keyword = PS_Exact|Armor|NONE|AR(20)
            Keyword = PS_NotExact|Armor|NONE|AR(10)
            """;

        Added().ShouldBe(["PS_LastType", "PS_LastSlot", "PS_Exact"], ignoreOrder: true);
    }

    [Fact]
    public void ExclusiveGroupsMergeByNameAndDropRemovedKeywords()
    {
        _modlist.Files["A_KID.ini"] = """
            ExclusiveGroup = Tiers|PS_A,PS_B
            ExclusiveGroup = Tiers|PS_C,-PS_B
            Keyword = PS_A|Armor
            Keyword = PS_B|Armor
            Keyword = PS_C|Armor
            """;

        Added().ShouldBe(["PS_A", "PS_B"], ignoreOrder: true);
    }

    [Fact]
    public void AKeywordFilterAlsoMatchesTheCostliestEffectOfAnEnchantment()
    {
        var burn = _master.MagicEffects.AddNew("Burn");
        burn.BaseCost = 2;
        burn.Keywords = [_fire.ToLink()];
        var chill = _master.MagicEffects.AddNew("Chill");
        chill.BaseCost = 1;
        chill.Keywords = [_frost.ToLink()];
        var enchantment = _master.ObjectEffects.AddNew("Fiery");
        enchantment.Effects.Add(new Effect { BaseEffect = chill.ToNullableLink(), Data = new EffectData { Magnitude = 10, Duration = 0 } });
        enchantment.Effects.Add(new Effect { BaseEffect = burn.ToNullableLink(), Data = new EffectData { Magnitude = 10, Duration = 0 } });
        _helmet.ObjectEffect.SetTo(enchantment);
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_Fire|Armor|MagicDamageFire
            Keyword = PS_Frost|Armor|MagicDamageFrost
            Keyword = PS_NotFire|Armor|-MagicDamageFire
            """;

        _modlist.Context(_helmet).EffectKeywords.ShouldBe([_fire.FormKey]);
        var layer = Layer();

        Added().ShouldBe(["PS_Fire"]);
        layer.Problems.ShouldBeEmpty();
    }

    [Fact]
    public void KeywordsWithFewerDependenciesGoFirstSoOneWinsTheGroupOverAnEarlierLine()
    {
        // KID's order is C, A, then B, which depends on C; line order would let B take the group first
        _modlist.Files["A_KID.ini"] = """
            ExclusiveGroup = Pick|PS_A,PS_B
            Keyword = PS_C|Armor
            Keyword = PS_B|Armor|PS_C
            Keyword = PS_A|Armor
            """;

        Added().ShouldBe(["PS_C", "PS_A"], ignoreOrder: true);
    }

    [Fact]
    public void AKeywordFilteredOnCountsForTheOrderThoughNoLineGivesItOut()
    {
        _modlist.Files["A_KID.ini"] = """
            ExclusiveGroup = Pick|PS_A,PS_B
            Keyword = PS_A|Armor|ArmorHeavy
            Keyword = PS_B|Armor
            """;

        Added().ShouldBe(["PS_B"]);
    }

    [Fact]
    public void AFilterOnWhatAKeywordAlreadyComesAfterDoesNotCountForTheOrder()
    {
        // PS_A comes after PS_C through PS_D, so naming PS_C too leaves it one dependency, as PS_B has
        _modlist.Files["A_KID.ini"] = """
            ExclusiveGroup = Pick|PS_A,PS_B
            Keyword = PS_C|Armor
            Keyword = PS_D|Armor|PS_C
            Keyword = PS_A|Armor|PS_D,PS_C
            Keyword = PS_B|Armor|ArmorHeavy
            """;

        Added().ShouldBe(["PS_C", "PS_D", "PS_A"], ignoreOrder: true);
    }

    [Fact]
    public void AFilterEntryOfOnlyAPlusAlwaysHolds()
    {
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_A|Armor|+
            Keyword = PS_B|Armor|NoSuchKeyword_A+ArmorHeavy,+
            Keyword = PS_C|Armor|+,-ArmorHeavy
            """;

        Added().ShouldBe(["PS_A", "PS_B"], ignoreOrder: true);
    }

    [Fact]
    public void AFractionInARangeIsTheFloatTheRecordHolds()
    {
        _helmet.Weight = 0.1f;
        _modlist.Files["A_KID.ini"] = "Keyword = MagicDamageFire|Armor|NONE|W(0.1)\nKeyword = MagicDamageFrost|Armor|NONE|W(0.2)";

        Added().ShouldBe(["MagicDamageFire"]);
    }

    [Fact]
    public void AnExclusiveGroupWithAnIdThatCannotBeReadIsSkippedWhole()
    {
        _modlist.Files["A_KID.ini"] = """
            ExclusiveGroup = Pick|PS_A,PS_B,zz~Skyrim.esm
            ExclusiveGroup = Other|PS_C,PS_D,-zz~Skyrim.esm
            ExclusiveGroup = Kept|PS_E,PS_F,0x800~Missing.esp
            Keyword = PS_A|Armor
            Keyword = PS_B|Armor
            Keyword = PS_C|Armor
            Keyword = PS_D|Armor
            Keyword = PS_E|Armor
            Keyword = PS_F|Armor
            """;

        Added().ShouldBe(["PS_A", "PS_B", "PS_C", "PS_D", "PS_E"], ignoreOrder: true);
        Layer().Problems.ShouldHaveSingleItem().Text.ShouldStartWith("value cannot be parsed by KID");
    }

    [Fact]
    public void AnActorValueOrArchetypeNameIsListedWhereKidComparesTheRecordsEffect()
    {
        _helmet.Name = "Destruction";
        var ward = _master.Spells.AddNew("Ward");
        ward.Name = "Ward";
        _modlist.Files["A_KID.ini"] = """
            Keyword = PS_Armor|Armor|Destruction
            Keyword = PS_Skill|Spell|Destruction
            Keyword = PS_Archetype|Spell|Cloak
            Keyword = PS_OtherCase|Spell|cloak
            """;
        var layer = Layer();

        Added().ShouldBe(["PS_Armor"]);
        layer.ExpandDeclared(_modlist.Context(ward)).ShouldBeEmpty();
        layer.Problems.Count.ShouldBe(2);
        layer.Problems.ShouldContain(p => p.Text.Contains("(actorValue)", StringComparison.Ordinal) && p.Text.Contains("A_KID.ini:2", StringComparison.Ordinal));
        layer.Problems.ShouldContain(p => p.Text.Contains("(archetype)", StringComparison.Ordinal) && p.Text.Contains("A_KID.ini:3", StringComparison.Ordinal));
    }
}
