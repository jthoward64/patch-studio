// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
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

        Placed(modlist).ShouldBe([("Pistol", "Pistols"), ("Rifle", "Precious & Collectibles"), ("MyPistol", "Pistols")]);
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
    public void CategoryAddonsEditTaggroupsTheirConditionsAllow()
    {
        var modlist = Modlist();
        modlist.Files["Interface/ItemSorter/FIS/Categories.Addons/Edit.xml"] = """
            <TagCategories>
              <taggroups>
                <taggroup id="pistols" remove-tags="Pistol" />
                <taggroup id="valuables" add-tags="Pistol" />
                <taggroup id="valuables" name="«Hidden»" when="mcmini:FIS:Container:bShown==1" />
              </taggroups>
            </TagCategories>
            """;
        modlist.Files["MCM/Config/FIS/settings.ini"] = "[Container]\nbShown = 0\n";

        Placed(modlist).ShouldBe([("Pistol", "Precious & Collectibles"), ("Rifle", "Precious & Collectibles")]);
    }

    [Fact]
    public void ThePlayersMcmSettingOverridesTheShippedOne()
    {
        var modlist = HiddenUnlessShown();
        modlist.Files["MCM/Settings/FIS.ini"] = "[Container]\nbShown=1\n";

        Placed(modlist).ShouldBe([("Pistol", "Pistols"), ("Rifle", "Hidden")]);
    }

    [Fact]
    public void AKeyThePlayerNeverSetKeepsItsShippedValue()
    {
        var modlist = HiddenUnlessShown();
        modlist.Files["MCM/Settings/FIS.ini"] = "[Container]\nbOther=1\n";

        Placed(modlist).ShouldBe([("Pistol", "Pistols"), ("Rifle", "Precious & Collectibles")]);
    }

    private static TestModlist HiddenUnlessShown()
    {
        var modlist = Modlist();
        modlist.Files["Interface/ItemSorter/FIS/Categories.Addons/Edit.xml"] = """
            <TagCategories>
              <taggroups>
                <taggroup id="valuables" name="«Hidden»" when="mcmini:FIS:Container:bShown==1" />
              </taggroups>
            </TagCategories>
            """;
        modlist.Files["MCM/Config/FIS/settings.ini"] = "[Container]\nbShown = 0\n";
        return modlist;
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
