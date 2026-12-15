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
        // its own lone tag is no default, since choosing it is also how its packs are reached
        var packs = Branch(session.Layout, "Apparel", "Clothing Packs");
        packs.Default.ShouldBeNull();
        var parts = packs.Content.ShouldBeOfType<TraitSection>().Children;
        parts[0].ShouldBeOfType<TraitSelect>().Traits.ShouldBe(["Vtaw6Bikini"]);
        var pack = parts[1].ShouldBeOfType<TraitChoice>().Branches.ShouldHaveSingleItem();
        (pack.Name, pack.Default).ShouldBe(("My Pack", "PackHoodie"));
    }

    [Fact]
    public void ATagInNoTaggroupShowsUnderTheFirstGroupOfTheTreeTakingIt()
    {
        var modlist = Modlist();
        modlist.Files[AddonFolder + "Parts.xml"] = Tags("""<tag keyword="SGT1" icon="ha_sight_1" /><tag keyword="Unheard" icon="Mine.Odd" />""");

        var session = BuiltPatchers.Open("fis", modlist);

        Placed(modlist).ShouldBe([("Pistol", "Pistols"), ("Rifle", "Valuables & Collectibles"), ("SGT1", "Weapon Parts"), ("Unheard", "FIS")]);
        Branch(session.Layout, "Mods").Content.ShouldBeOfType<TraitSelect>().Traits.ShouldBe(["SGT1"]);
        Branch(session.Layout, "Other").Content.ShouldBeOfType<TraitSelect>().Traits.ShouldBe(["Unheard"]);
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

    // the branch at a path of names from the tab choice down, through choices a lone branch was folded out of
    private static TraitBranch Branch(TraitNode layout, params string[] path)
    {
        var branch = layout.ShouldBeOfType<TraitChoice>().Branches.Single(b => b.Name == path[0]);
        foreach (var name in path.Skip(1))
        {
            branch = branch.Content.ShouldBeOfType<TraitChoice>().Branches.Single(b => b.Name == name);
        }
        return branch;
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
