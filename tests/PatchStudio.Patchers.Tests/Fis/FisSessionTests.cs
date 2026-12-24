// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Layout;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisSessionTests
{
    private const string Main = """
        <?xml version="1.0"?>
        <TagConfiguration>
          <config tagWrapper="SQUARE_BRACKET" />
          <uses>
            <tagCategories path="ItemSorter/FIS/FIS Categories.xml" translation="ItemSorter/FIS/Translation/FISCategories_${LANGUAGE_CODE}.txt" />
          </uses>
          <colors>
            <color name="steel" hex="8090a0" />
            <color name="fire" rgb="255,128,0" />
          </colors>
          <tags iconLibraryFile="FallUI_IconLib.swf">
            <tag keyword="PowerArmor" icon="M8r.PA" colorname="steel" />
            <tag keyword="T45" icon="M8r.T45" colorname="steel,unknown" />
            <tag keyword="PowerLegL" icon="M8r.LegL" colorname="steel,fire" subicon="M8r.Fire" />
            <tag keyword="Pistol" icon="M8r.Pistol" />
            <tag keyword="Melee" icon="M8r.Melee" />
            <tag keyword="Food" icon="M8r.Food" />
            <tag keyword="Stew" icon="M8r.Stew" />
            <tag keyword="Quest" icon="M8r.Quest" />
            <tag keyword="Odd" icon="M8r.Odd" />
            <tag keyword="Armor" icon="M8r.Armor" />
            <tag keyword="FullArmor" icon="M8r.FullArmor" />
            <tag keyword="VaultSuit" icon="M8r.VaultSuit" />
            <tag keyword="SetLeather" icon="M8r.SetLeather" />
            <tag keyword="LegL" icon="M8r.LegL" />
            <tag keyword="ProtectionSuit" icon="M8r.Suit" />
          </tags>
        </TagConfiguration>
        """;

    private const string Categories = """
        <?xml version="1.0" ?>
        <TagCategories>
          <taggroups>
            <taggroup id="pistols" name="«${Pistols}»" tags="Pistol" />
            <taggroup id="melee_generic" name="«Melee»" tags="Melee" />
            <taggroup id="guns" name="«Guns»" taggroups="pistols,melee_generic" />
            <taggroup id="powerarmors" name="«Power Armor»" tags="PowerArmor,T45,PowerLegL" />
            <taggroup id="armors" name="«Armor»" tags="Armor,FullArmor,VaultSuit,SetLeather,LegL,ProtectionSuit" />
            <taggroup id="foods" name="«Food»" tags="Food,Stew" />
          </taggroups>
          <container>
            <tab id="con_weapons" src="WEAPONS" icontag="Pistol" name="$Weapons" taggroups="guns" />
            <tab id="con_apparel" src="APPAREL" name="«Apparel»" taggroups="powerarmors,armors" />
            <tab id="con_aid" src="AID" name="«Aid»" taggroups="foods" />
          </container>
        </TagCategories>
        """;

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Gear.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void BothSlotsAreWrittenTogetherInOrder()
    {
        var leg = Leg("[PowerArmor] [Pistol] Leg");
        var (modlist, session) = Open();

        var edits = session.Expand(modlist.Context(leg), [Trait(session, "T45#2"), Trait(session, "PowerLegL")]).ToList();

        edits.Select(e => e.Edit).ShouldBe(
        [
            new Edit(leg.FormKey, new SetName("Leg")),
            new Edit(leg.FormKey, new AddNameTag(NameTagPosition.Prefix, "[PowerLegL]")),
            new Edit(leg.FormKey, new AddNameTag(NameTagPosition.Prefix, "[T45]")),
        ]);
        edits.Select(e => e.Trait.Info.Name).ShouldBe(["PowerLegL", "PowerLegL", "T45#2"]);
    }

    [Fact]
    public void ANamedItemTakesBothSlotsThroughItsNamingRuleInPlaceOfAnotherTagsKeyword()
    {
        var rule = _mod.InstanceNamingRules.AddNew("dn_PowerArmor");
        var old = _mod.Keywords.AddNew("FIS_Tag_PowerArmor");
        var leg = Leg("[Pistol] Leg");
        leg.InstanceNaming.SetTo(rule);
        leg.Keywords = [old.ToLink()];
        var (modlist, session) = Open();

        var edits = session.Expand(modlist.Context(leg), [Trait(session, "T45#2"), Trait(session, "PowerLegL")]).ToList();

        edits.Select(e => e.Edit).ShouldBe(
        [
            new Edit(leg.FormKey, new SetName("Leg")),
            new Edit(leg.FormKey, new RemoveKeyword(new KeywordForm(old.FormKey))),
            new Edit(leg.FormKey, new AddKeyword(new RuntimeKeyword("FIS_Tag_PowerLegL"))),
            new Edit(rule.FormKey, new AddNamingRuleEntry(0, "[PowerLegL]", [new RuntimeKeyword("FIS_Tag_PowerLegL")])),
            new Edit(leg.FormKey, new AddKeyword(new RuntimeKeyword("FIS_Tag2_T45"))),
            new Edit(rule.FormKey, new AddNamingRuleEntry(1, "[T45]", [new RuntimeKeyword("FIS_Tag2_T45")])),
        ]);
        edits.Select(e => e.Trait.Info.Name).ShouldBe(["PowerLegL", "PowerLegL", "PowerLegL", "PowerLegL", "T45#2", "T45#2"]);
    }

    [Fact]
    public void ANamedItemShowsTheTagItsSlotKeywordGivesElseTheOneItsNamingRuleGives()
    {
        var rule = _mod.InstanceNamingRules.AddNew("dn_PowerArmor");
        var leftLeg = _mod.Keywords.AddNew("ma_LeftLeg");
        var tagged = _mod.Keywords.AddNew("FIS_Tag_T45");
        rule.RuleSets.Add(new InstanceNamingRuleSet { Names = [new InstanceNamingRule { Name = "[PowerLegL]", Keywords = [leftLeg.ToLink()] }, new InstanceNamingRule { Name = "[PowerArmor]" }] });
        rule.RuleSets.Add(new InstanceNamingRuleSet { Names = [new InstanceNamingRule { Name = "Rusty" }] });
        var byRule = Named(rule, leftLeg);
        var fallback = Named(rule);
        var byKeyword = Named(rule, leftLeg, tagged);
        var (modlist, session) = Open();

        Trait(session, "PowerLegL").IsPresent(modlist.Context(byRule)).ShouldBeTrue();
        Trait(session, "PowerArmor").IsPresent(modlist.Context(fallback)).ShouldBeTrue();
        Trait(session, "PowerLegL").IsPresent(modlist.Context(fallback)).ShouldBeFalse();
        Trait(session, "T45").IsPresent(modlist.Context(byKeyword)).ShouldBeTrue();
        Trait(session, "PowerLegL").IsPresent(modlist.Context(byKeyword)).ShouldBeFalse();

        // a record changed in place after its name was read is read again
        var changing = new EffectiveContext(modlist.Context(fallback), modlist);
        (Trait(session, "PowerArmor").IsPresent(changing), Trait(session, "PowerLegL").IsPresent(changing)).ShouldBe((true, false));
        changing.Apply(new AddKeyword(new KeywordForm(leftLeg.FormKey)));
        (Trait(session, "PowerArmor").IsPresent(changing), Trait(session, "PowerLegL").IsPresent(changing)).ShouldBe((false, true));
    }

    [Fact]
    public void ATagPickedOnANamedItemIsTheOnlyOneOfItsSlotPresentAndGivesWayToTheNextPicked()
    {
        var rule = _mod.InstanceNamingRules.AddNew("dn_PowerArmor");
        rule.RuleSets.Add(new InstanceNamingRuleSet { Names = [new InstanceNamingRule { Name = "[PowerArmor]" }] });
        var leg = Named(rule);
        var (modlist, session) = Open();
        var edited = new EffectiveContext(modlist.Context(leg), modlist);
        void Pick(string tag)
        {
            foreach (var edit in session.Expand(edited, [Trait(session, tag)]).Where(e => e.Edit.Target == leg.FormKey).ToList())
            {
                edited.Apply(edit.Edit.Change);
            }
        }

        Pick("PowerLegL");
        (Trait(session, "PowerLegL").IsPresent(edited), Trait(session, "PowerArmor").IsPresent(edited)).ShouldBe((true, false));

        Pick("T45");
        edited.KeywordRefs.ShouldBe([new RuntimeKeyword("FIS_Tag_T45")]);
        (Trait(session, "T45").IsPresent(edited), Trait(session, "PowerLegL").IsPresent(edited)).ShouldBe((true, false));
    }

    [Fact]
    public void ASlotLeftUnappliedKeepsTheNamesTagUnlessTheFirstReplacesBoth()
    {
        var leg = Leg("[PowerLegL] [PowerArmor] Leg");
        var (modlist, session) = Open();
        var context = modlist.Context(leg);

        Name(session.Expand(context, [Trait(session, "T45#2")]), "Leg").ShouldBe("[PowerLegL] [T45] Leg");
        Name(session.Expand(context, [Trait(session, "Pistol")]), "Leg").ShouldBe("[Pistol] Leg");
        var badged = modlist.Context(Leg("[PowerLegL] [T45] Leg"));
        Trait(session, "PowerLegL").IsPresent(badged).ShouldBeTrue();
        Trait(session, "T45#2").IsPresent(badged).ShouldBeTrue();
        Trait(session, "T45").IsPresent(badged).ShouldBeFalse();
    }

    [Fact]
    public void OnlyPairedTagsHaveASecondSlot()
    {
        var (_, session) = Open();

        session.Traits.Select(t => t.Info.Name).ShouldBe(["PowerArmor", "T45", "PowerLegL", "Pistol", "Melee", "Food", "Stew", "Quest", "Odd", "Armor", "FullArmor", "VaultSuit", "SetLeather", "LegL", "ProtectionSuit", "T45#2", "PowerLegL#2", "SetLeather#2", "LegL#2"]);
        session.Traits.Select(t => t.Info.ExclusiveGroup).Distinct().ShouldBe(["first", "second"]);
    }

    [Fact]
    public void LaysTagsOutAsATabAndATagInSections()
    {
        var (_, session) = Open();

        var root = session.Layout.ShouldBeOfType<TraitChoice>();

        root.Name.ShouldBe("Tab");
        root.Branches.Select(b => b.Name).ShouldBe(["Weapons", "Apparel", "Aid", "Other", "All"]);
        root.Branches[0].Icon.ShouldNotBeNull().Class.ShouldBe("m_M8r.Pistol");
        var weapons = root.Branches[0].Content.ShouldBeOfType<TraitSelect>();
        weapons.Name.ShouldBe("Tag");
        Sections(weapons).ShouldBe(["Melee: Melee", "Pistols: Pistol"]);
        Sections(root.Branches[2].Content.ShouldBeOfType<TraitSelect>()).ShouldBe(["Food: Food,Stew"]);
        Sections(root.Branches[3].Content.ShouldBeOfType<TraitSelect>()).ShouldBe(["Quests & Factions: Quest", "Unlisted: Odd"]);
        Sections(root.Branches[4].Content.ShouldBeOfType<TraitSelect>()).ShouldBe(
        [
            "Melee (Weapons): Melee", "Pistols (Weapons): Pistol", "Armor (Apparel): Armor,FullArmor,VaultSuit,ProtectionSuit", "Armor: Sets (Apparel): SetLeather",
            "Armor: Parts (Apparel): LegL", "Power Armor (Apparel): PowerArmor", "Power Armor: Type (Apparel): T45", "Power Armor: Parts (Apparel): PowerLegL",
            "Food (Aid): Food,Stew", "Quests & Factions (Other): Quest", "Unlisted (Other): Odd",
        ]);
    }

    [Fact]
    public void ApparelOffersASecondTagFromTheArmorLists()
    {
        var (_, session) = Open();

        var pair = session.Layout.ShouldBeOfType<TraitChoice>().Branches.Single(b => b.Name == "Apparel").Content.ShouldBeOfType<TraitPair>();

        Sections(pair.First).ShouldBe(
        [
            "Armor: Armor,FullArmor,VaultSuit,ProtectionSuit", "Armor: Sets: SetLeather", "Armor: Parts: LegL",
            "Power Armor: PowerArmor", "Power Armor: Type: T45", "Power Armor: Parts: PowerLegL",
        ]);
        pair.Second.Name.ShouldBe("Second tag");
        Sections(pair.Second).ShouldBe(["Armor: Sets: SetLeather#2", "Armor: Parts: LegL#2", "Power Armor: Type: T45#2", "Power Armor: Parts: PowerLegL#2"]);
        pair.Options.ShouldBe([new("SetLeather", "SetLeather#2"), new("LegL", "LegL#2"), new("T45", "T45#2"), new("PowerLegL", "PowerLegL#2")]);
    }

    [Fact]
    public void GuessPicksTheTabForTheRecordType()
    {
        var (modlist, session) = Open();
        var gun = _mod.Weapons.AddNew("Gun");
        var ammo = _mod.Ammunitions.AddNew("Ammo");

        var guess = session.Layout.ShouldBeOfType<TraitChoice>().Sidecar.ShouldNotBeNull();

        guess.Pick(modlist.Context(gun)).ShouldBe("Weapons");
        guess.Pick(modlist.Context(Leg("Leg"))).ShouldBe("Apparel");
        guess.Pick(modlist.Context(ammo)).ShouldBeNull();
    }

    [Fact]
    public void IconsTakeTheirColoursAsFallUiDoes()
    {
        var (_, session) = Open();

        var t45 = Trait(session, "T45").Info.Icon.ShouldNotBeNull();
        var leg = Trait(session, "PowerLegL").Info.Icon.ShouldNotBeNull();

        (t45.Path, t45.Class, t45.Badge).ShouldBe(("Interface/FallUI_IconLib.swf", "m_M8r.T45", null));
        t45.Layers.ShouldBe([0x8090a0, 0x8090a0]);
        leg.Badge.ShouldNotBeNull().Class.ShouldBe("m_M8r.Fire");
        leg.Badge.Layers.ShouldBe([0xFF8000]);
        Trait(session, "Pistol").Info.Icon.ShouldNotBeNull().Layers.ShouldBeNull();
    }

    private static IEnumerable<string> Sections(TraitSelect select) => select.Sections.Select(s => $"{s.Name}: {string.Join(",", s.Traits)}");

    private static string? Name(IEnumerable<TraitEdit> edits, string name)
    {
        var list = edits.Select(e => e.Edit).ToList();
        return NameTags.Compose(
            list.Select(e => e.Change).OfType<SetName>().LastOrDefault()?.Name ?? name,
            list.Select(e => e.Change).OfType<AddNameTag>().Where(t => t.Position == NameTagPosition.Prefix).Select(t => t.Text),
            []);
    }

    private static ITrait Trait(IPatcherSession session, string name) => session.Traits.Single(t => t.Info.Name == name);

    private Armor Leg(string name)
    {
        var leg = _mod.Armors.AddNew("Leg" + _mod.Armors.Count);
        leg.Name = name;
        return leg;
    }

    private Armor Named(InstanceNamingRules rule, params Keyword[] keywords)
    {
        var leg = Leg("Leg");
        leg.InstanceNaming.SetTo(rule);
        leg.Keywords = [.. keywords.Select(k => k.ToLink())];
        return leg;
    }

    private (TestModlist Modlist, IPatcherSession Session) Open()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] = Main;
        modlist.Files["Interface/ItemSorter/FIS/FIS Categories.xml"] = Categories;
        modlist.Files["Interface/ItemSorter/FIS/Translation/FISCategories_en.txt"] = "$Pistols\tPistols\r\n";
        modlist.Files["Interface/Translations/Fallout4_en.txt"] = "$Weapons\tWeapons\r\n";
        return (modlist, BuiltPatchers.Open("fis", modlist));
    }
}
