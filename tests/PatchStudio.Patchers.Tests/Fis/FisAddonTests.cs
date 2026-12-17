// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Layout;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisAddonTests
{
    private const string Main = """
        <?xml version="1.0"?>
        <TagConfiguration>
          <config tagWrapper="SQUARE_BRACKET" subtitleMarker="PIPE" />
          <uses>
            <tagCategories path="ItemSorter/FIS/FIS Categories.xml" translation="ItemSorter/FIS/Translation/FISCategories_${LANGUAGE_CODE}.txt" />
            <tagConfigurationAddons directory="ItemSorter/FIS/TagConfiguration.Addons/" />
            <tagCategoriesAddons directory="ItemSorter/FIS/Categories.Addons/" />
          </uses>
          <tags iconLibraryFile="FallUI_IconLib.swf">
            <tag keyword="Pistol" icon="M8r.Wpn.Pistol" />
            <tag keyword="Rifle" icon="M8r.Wpn.Rifle" />
          </tags>
        </TagConfiguration>
        """;

    private const string Categories = """
        <?xml version="1.0" ?>
        <TagCategories>
          <taggroups>
            <taggroup id="pistols" name="«${Pistols}»" tags="Pistol" />
            <taggroup id="valuables" name="«${Precious} &amp; ${Collectibles}»" tags="Rifle" />
          </taggroups>
        </TagCategories>
        """;

    private const string AddonFolder = "Interface/ItemSorter/FIS/TagConfiguration.Addons/";

    [Fact]
    public void AddonTagsJoinTheTaggroupTheyName()
    {
        var modlist = Modlist();
        modlist.Files[AddonFolder + "Mine.xml"] = Tags("""<tag keyword="MyPistol" icon="Mine.Pistol" addto-taggroup="pistols" />""");

        Placed(modlist).ShouldBe([("Pistol", "Pistols"), ("Rifle", "Valuables & Collectibles"), ("MyPistol", "Pistols")]);
    }

    [Fact]
    public void ANewTagNeedsAnIcon()
    {
        var modlist = Modlist();
        modlist.Files[AddonFolder + "Mine.xml"] = Tags("""<tag keyword="NoIcon" addto-taggroup="pistols" /><tag keyword="Pistol" colorname="red" />""");

        Placed(modlist).Select(c => c.Tag).ShouldBe(["Pistol", "Rifle"]);
    }

    [Fact]
    public void AddonsAreReadLooseFromTheFolderItselfInNameOrder()
    {
        var modlist = Modlist();
        modlist.Files[AddonFolder + "b.xml"] = Tags("""<tag keyword="Second" icon="B" category="pistols" />""");
        modlist.Files[AddonFolder + "A.xml"] = Tags("""<tag keyword="First" icon="A" />""");
        modlist.Files[AddonFolder + "Archived.xml"] = Tags("""<tag keyword="Archived" icon="C" />""");
        modlist.Files[AddonFolder + "Deeper/Nested.xml"] = Tags("""<tag keyword="Nested" icon="D" />""");
        modlist.Archived.Add(AddonFolder + "Archived.xml");

        Placed(modlist).Select(c => c.Tag).ShouldBe(["Pistol", "Rifle", "First", "Second"]);
    }

    [Fact]
    public void AnAddonsConfigChangesTheWrapperForEveryFile()
    {
        var mod = new Fallout4Mod(ModKey.FromFileName("Guns.esp"), Fallout4Release.Fallout4);
        var rifle = mod.Weapons.AddNew("Rifle");
        rifle.Name = "|Rifle| Hunting Rifle";
        var modlist = Modlist(mod);
        modlist.Files[AddonFolder + "Pipes.xml"] = """<TagConfiguration><config tagWrapper="BRACKETS_PIPE" /></TagConfiguration>""";

        BuiltPatchers.Open("fis", modlist).Traits.Single(t => t.Info.Name == "Rifle").IsPresent(modlist.Context(rifle)).ShouldBeTrue();
    }

    [Fact]
    public void CategoryAddonsEditTaggroupsButNoDefinitionUnderAConditionWhateverTheMcmSays()
    {
        var modlist = Modlist();
        modlist.Files["Interface/ItemSorter/FIS/Categories.Addons/Edit.xml"] = """
            <TagCategories>
              <taggroups>
                <taggroup id="pistols" remove-tags="Pistol" />
                <taggroup id="valuables" add-tags="Pistol" />
                <taggroup id="valuables" remove-tags="Rifle" when="mcmini:FIS:Pipboy:bShown==1" />
              </taggroups>
            </TagCategories>
            """;
        modlist.Files["MCM/Settings/FIS.ini"] = "[Pipboy]\nbShown=1\n";

        Placed(modlist).ShouldBe([("Pistol", "Valuables & Collectibles"), ("Rifle", "Valuables & Collectibles")]);
    }

    [Fact]
    public void AnAddonsTaggroupTheTreeDoesNotNameShowsUnderTheTabOfTheCategoryATabListingItShows()
    {
        var modlist = Modlist();
        modlist.Files[AddonFolder + "Pack.xml"] = Tags("""<tag keyword="PackHoodie" icon="Pack.Hoodie" addto-taggroup="MyPack" /><tag keyword="PackHat" icon="Pack.Hat" /><tag keyword="Vtaw6Bikini" icon="Pack.Bikini" />""");
        modlist.Files["Interface/ItemSorter/FIS/Categories.Addons/Pack.xml"] = """
            <TagCategories>
              <taggroups>
                <taggroup id="MyPack" name="«My Pack»" />
                <taggroup id="clothes" name="«Clothes»" tags="PackHat" />
              </taggroups>
              <container>
                <tab id="con_apparel" src="APPAREL" />
                <tab id="con_apparel" when="mcmini:FIS:Container:bPack==1" add-taggroups="MyPack" />
              </container>
            </TagCategories>
            """;

        var session = BuiltPatchers.Open("fis", modlist);

        session.Traits.Single(t => t.Info.Name == "PackHoodie").Info.Category.ShouldBe("My Pack");
        Sections(session.Layout, "Apparel").ShouldBe([("Clothing", "PackHat"), ("Clothing Packs", "Vtaw6Bikini"), ("Clothing Packs: My Pack", "PackHoodie")]);
    }

    [Fact]
    public void ATagInNoTaggroupShowsUnderTheFirstGroupOfTheTreeTakingIt()
    {
        var modlist = Modlist();
        modlist.Files[AddonFolder + "Parts.xml"] = Tags("""<tag keyword="SGT1" icon="ha_sight_1" /><tag keyword="Unheard" icon="Mine.Odd" />""");

        var session = BuiltPatchers.Open("fis", modlist);

        Placed(modlist).ShouldBe([("Pistol", "Pistols"), ("Rifle", "Valuables & Collectibles"), ("SGT1", "Weapon Parts"), ("Unheard", "FIS")]);
        Sections(session.Layout, "Mods").ShouldBe([("Weapon Parts", "SGT1")]);
        Sections(session.Layout, "Other").ShouldBe([("Unlisted", "Unheard")]);
    }

    [Fact]
    public void ATagShowsInEveryGroupItFitsAndKeepsTheOneFisFilesItInAsItsCategory()
    {
        var modlist = Modlist();
        modlist.Files["Interface/ItemSorter/FIS/FIS Categories.xml"] = """
            <TagCategories>
              <taggroups>
                <taggroup id="heavies" name="«Heavy»" tags="Fire" />
                <taggroup id="energy" name="«Energy»" tags="LaserRifle" />
                <taggroup id="armors" name="«Armor»" tags="Helm,Robot" />
                <taggroup id="headwear" name="«Headwear»" tags="Helm" />
                <taggroup id="gearsets" name="«Gear Sets»" tags="Brotherhood" />
                <taggroup id="ammo_energy" name="«Energy»" tags="AmmoEnergy" />
              </taggroups>
            </TagCategories>
            """;
        modlist.Files[AddonFolder + "Mine.xml"] = Tags(string.Concat(
            "Fire LaserRifle Helm Robot RobotArmL Brotherhood AmmoEnergy Enclave".Split(' ').Select(t => $"""<tag keyword="{t}" icon="Mine.{t}" />""")));

        var session = BuiltPatchers.Open("fis", modlist);

        Sections(session.Layout, "Weapons").ShouldBe([("Rifles", "LaserRifle"), ("Heavy Guns", "Fire"), ("Energy", "LaserRifle")]);
        Sections(session.Layout, "Apparel").ShouldBe([("Armor", "Robot"), ("Armor: Parts", "Helm"), ("Headwear", "Helm"), ("Gear Sets", "Brotherhood,Enclave")]);
        Sections(session.Layout, "Ammo").ShouldBe([("Energy", "AmmoEnergy,Fire")]);
        Sections(session.Layout, "Mods").ShouldBe([("Robot Parts", "RobotArmL")]);
        Sections(session.Layout, "Other").ShouldBe([("Quests & Factions", "Enclave,Robot,Brotherhood"), ("Symbols", "Fire"), ("Unlisted", "Pistol,Rifle")]);
        Placed(modlist).Where(p => p.Tag is "Fire" or "LaserRifle" or "Brotherhood" or "Enclave")
            .ShouldBe([("Fire", "Heavy Guns"), ("LaserRifle", "Energy"), ("Brotherhood", "Gear Sets"), ("Enclave", "Quests & Factions")]);
    }

    [Fact]
    public void ThePlayersMcmSettingOverridesTheShippedOne()
    {
        var (modlist, rifle) = TaggedInAngles();
        modlist.Files["MCM/Config/FallUI/settings.ini"] = "[Itemlist]\niItemTagDetectMode=1\nsItemTagDetectRegExp=^\\{(.+?)\\} ?\n";
        Shows(modlist, rifle).ShouldBeFalse();

        modlist.Files["MCM/Settings/FallUI.ini"] = "[Itemlist]\nsItemTagDetectRegExp=^<(.+?)> ?\n";

        Shows(modlist, rifle).ShouldBeTrue();
    }

    [Fact]
    public void AKeyThePlayerNeverSetKeepsItsShippedValue()
    {
        var (modlist, rifle) = TaggedInAngles();
        modlist.Files["MCM/Config/FallUI/settings.ini"] = "[Itemlist]\niItemTagDetectMode=1\nsItemTagDetectRegExp=^<(.+?)> ?\n";
        modlist.Files["MCM/Settings/FallUI.ini"] = "[Itemlist]\nbOther=1\n";

        Shows(modlist, rifle).ShouldBeTrue();
    }

    private static (TestModlist Modlist, Weapon Rifle) TaggedInAngles()
    {
        var mod = new Fallout4Mod(ModKey.FromFileName("Guns.esp"), Fallout4Release.Fallout4);
        var rifle = mod.Weapons.AddNew("Rifle");
        rifle.Name = "<Rifle> Hunting Rifle";
        return (Modlist(mod), rifle);
    }

    private static bool Shows(TestModlist modlist, Weapon rifle) =>
        BuiltPatchers.Open("fis", modlist).Traits.Single(t => t.Info.Name == "Rifle").IsPresent(modlist.Context(rifle));

    // a tab's sections, each its name and tags
    private static IEnumerable<(string? Name, string Tags)> Sections(TraitNode layout, string tab)
    {
        var content = layout.ShouldBeOfType<TraitChoice>().Branches.Single(b => b.Name == tab).Content;
        var select = content is TraitPair pair ? pair.First : content.ShouldBeOfType<TraitSelect>();
        return select.Sections.Select(s => (s.Name, string.Join(",", s.Traits)));
    }

    private static List<(string Tag, string? Category)> Placed(TestModlist modlist) =>
        [.. BuiltPatchers.Open("fis", modlist).Traits.Select(t => (t.Info.Name, t.Info.Category))];

    private static string Tags(string tags) => $"""<TagConfiguration><tags iconLibraryFile="Mine.swf">{tags}</tags></TagConfiguration>""";

    private static TestModlist Modlist(Fallout4Mod? mod = null)
    {
        var modlist = new TestModlist(GameRelease.Fallout4, mod ?? new Fallout4Mod(ModKey.FromFileName("Guns.esp"), Fallout4Release.Fallout4));
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] = Main;
        modlist.Files["Interface/ItemSorter/FIS/FIS Categories.xml"] = Categories;
        modlist.Files["Interface/ItemSorter/FIS/Translation/FISCategories_en.txt"] = "$Pistols\tPistols\r\n$Precious\tPrecious\r\n$Collectibles\tCollectibles\r\n";
        return modlist;
    }
}
