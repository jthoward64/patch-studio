// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisLoadTests
{
    private const string MainPath = "Interface/ItemSorter/FIS (FallUI Item Sorter).xml";

    private const string Main = """
        <?xml version="1.0"?>
        <TagConfiguration>
          <uses>
            <tagCategories path="ItemSorter/FIS/FIS Categories.xml" />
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
        <TagCategories>
          <taggroups>
            <taggroup id="pistols" name="«Pistols»" tags="Pistol" />
            <taggroup id="rifles" name="«Rifles»" tags="Rifle" />
          </taggroups>
        </TagCategories>
        """;

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Guns.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void AMainFileThatIsNotXmlSaysSoRatherThanThatFisIsMissing()
    {
        var modlist = Modlist();
        modlist.Files[MainPath] = "<TagConfiguration>\n  <tags>\n</TagConfiguration>\n";

        var opening = BuiltPatchers.Get("fis").Open(modlist, new FakeLogger());

        opening.Session.ShouldBeNull();
        opening.Reason.ShouldBe($"Cannot read {MainPath}: it is malformed at line 3, column 3");
    }

    [Fact]
    public void AnAddonThatIsNotXmlIsLeftOutAndLogged()
    {
        var modlist = Modlist();
        modlist.Files["Interface/ItemSorter/FIS/TagConfiguration.Addons/Broken.xml"] = """<TagConfiguration><tags><tag keyword="Lost" icon="L" /></TagConfiguration>""";
        modlist.Files["Interface/ItemSorter/FIS/TagConfiguration.Addons/Fine.xml"] = """<TagConfiguration><tags iconLibraryFile="Mine.swf"><tag keyword="Kept" icon="K" /></tags></TagConfiguration>""";
        var log = new FakeLogger();

        var session = BuiltPatchers.Get("fis").Open(modlist, log).Session.ShouldNotBeNull();

        session.Traits.Select(t => t.Info.Name).ShouldBe(["Pistol", "Rifle", "Kept"]);
        log.Lines.ShouldHaveSingleItem().ShouldContain("Interface/ItemSorter/FIS/TagConfiguration.Addons/Broken.xml", Case.Sensitive);
    }

    [Fact]
    public void AnMcmTagPatternThatDoesNotParseFindsNoTagAndIsLogged()
    {
        var rifle = Weapon("[Rifle] Hunting Rifle");
        var modlist = Modlist();
        modlist.Files["MCM/Config/FallUI/settings.ini"] = "[Itemlist]\niItemTagDetectMode=1\nsItemTagDetectRegExp=^[(.+\n";
        var log = new FakeLogger();

        var session = BuiltPatchers.Get("fis").Open(modlist, log).Session.ShouldNotBeNull();

        session.Traits.Single(t => t.Info.Name == "Rifle").IsPresent(modlist.Context(rifle)).ShouldBeFalse();
        log.Lines.ShouldHaveSingleItem().ShouldContain("^[(.+", Case.Sensitive);
    }

    [Fact]
    public void AnMcmTagPatternThatRunsAwayIsDroppedForEveryNameAndLogged()
    {
        var runaway = Weapon(new string('a', 64) + "!");
        var rifle = Weapon("aRifle Hunting Rifle");
        var modlist = Modlist();
        modlist.Files["MCM/Config/FallUI/settings.ini"] = "[Itemlist]\niItemTagDetectMode=1\nsItemTagDetectRegExp=^(a|aa|Rifle)+( |$)\n";
        var log = new FakeLogger();
        var traits = BuiltPatchers.Get("fis").Open(modlist, log).Session.ShouldNotBeNull().Traits;
        var tagged = traits.Single(t => t.Info.Name == "Rifle");

        tagged.IsPresent(modlist.Context(runaway)).ShouldBeFalse();
        tagged.IsPresent(modlist.Context(rifle)).ShouldBeFalse();
        log.Lines.ShouldHaveSingleItem().ShouldContain("^(a|aa|Rifle)+( |$)", Case.Sensitive);
    }

    [Theory]
    [InlineData("99999999999")]
    [InlineData("١")]
    public void AWhenNumberAnIntCannotHoldOrThatIsNotAsciiDigitsDoesNotHold(string number)
    {
        var modlist = Modlist();
        modlist.Files["Interface/ItemSorter/FIS/Categories.Addons/Edit.xml"] = $"""
            <TagCategories>
              <taggroups>
                <taggroup id="rifles" name="«Hidden»" when="mcmini:FIS:Container:bShown=={number}" />
              </taggroups>
            </TagCategories>
            """;
        modlist.Files["MCM/Config/FIS/settings.ini"] = "[Container]\nbShown = 1\n";

        BuiltPatchers.Open("fis", modlist).Traits.Select(t => (t.Info.Name, t.Info.Category)).ShouldBe([("Pistol", "Pistols"), ("Rifle", "Rifles")]);
    }

    private Weapon Weapon(string name)
    {
        var weapon = _mod.Weapons.AddNew("Gun" + _mod.Weapons.Count);
        weapon.Name = name;
        return weapon;
    }

    private TestModlist Modlist()
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Files[MainPath] = Main;
        modlist.Files["Interface/ItemSorter/FIS/FIS Categories.xml"] = Categories;
        return modlist;
    }
}
