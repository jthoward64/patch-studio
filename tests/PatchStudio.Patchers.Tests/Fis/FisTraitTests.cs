// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Fis;

public sealed class FisTraitTests
{
    private const string Config = """
        <?xml version="1.0"?>
        <TagConfiguration>
          <config author="m8r98a4f2" title="FIS (FallUI Item Sorter)" tagWrapper="SQUARE_BRACKET" subtitleMarker="PIPE" />
          <uses>
            <tagCategories path="ItemSorter/FIS/FIS Categories.xml" translation="ItemSorter/FIS/Translation/FISCategories_${LANGUAGE_CODE}.txt" />
            <tagConfigurationAddons directory="ItemSorter/FIS/TagConfiguration.Addons/" />
            <tagCategoriesAddons directory="ItemSorter/FIS/Categories.Addons/" />
          </uses>
          <tags iconLibraryFile="FallUI_IconLib.swf">
            <tag keyword="Pistol" icon="M8r.Wpn.Pistol" colorname="WeaponRanged" />
            <tag keyword="Rifle" icon="M8r.Wpn.Rifle" colorname="WeaponRanged" />
          </tags>
        </TagConfiguration>
        """;

    private const string Categories = """
        <?xml version="1.0" ?>
        <TagCategories>
          <taggroups>
            <taggroup id="all" icontag="Pack" name="«${All}»" />
            <taggroup id="pistols" icontag="Ranged" name="«${Pistols}»" tags="Pistol,10mm" />
          </taggroups>
        </TagCategories>
        """;

    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Guns.esp"), Fallout4Release.Fallout4);

    [Fact]
    public void TagsBecomeTraitsThatReplaceTheFisTagANameStartsWith()
    {
        var rifle = _mod.Weapons.AddNew("Rifle");
        rifle.Name = "[Rifle] Hunting Rifle";
        var modlist = Modlist(Config);

        var traits = BuiltPatchers.Open("fis", modlist).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category, t.Info.Group)).ShouldBe([("Pistol", "[Pistol]", "Pistols", "FIS"), ("Rifle", "[Rifle]", "FIS", "FIS")]);
        var context = modlist.Context(rifle);
        traits[1].IsPresent(context).ShouldBeTrue();
        traits[0].IsPresent(context).ShouldBeFalse();
        traits[0].Expand(context).ShouldBe(
        [
            new Edit(rifle.FormKey, new SetName("Hunting Rifle")),
            new Edit(rifle.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Pistol]")),
        ]);
    }

    [Fact]
    public void ReadsTagsInTheBracketsTheWrapperAllowsAndWritesSquareOnes()
    {
        var rifle = _mod.Weapons.AddNew("Rifle");
        rifle.Name = "(Rifle) Hunting Rifle";
        var square = Modlist(Config);
        var any = Modlist(Config.Replace("SQUARE_BRACKET", "BRACKETS", StringComparison.Ordinal));

        BuiltPatchers.Open("fis", square).Traits[1].IsPresent(square.Context(rifle)).ShouldBeFalse();
        var traits = BuiltPatchers.Open("fis", any).Traits;
        traits[1].IsPresent(any.Context(rifle)).ShouldBeTrue();
        traits[0].Expand(any.Context(rifle)).ShouldBe(
        [
            new Edit(rifle.FormKey, new SetName("Hunting Rifle")),
            new Edit(rifle.FormKey, new AddNameTag(NameTagPosition.Prefix, "[Pistol]")),
        ]);
    }

    private TestModlist Modlist(string config)
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] = config;
        modlist.Files["Interface/ItemSorter/FIS/FIS Categories.xml"] = Categories;
        modlist.Files["Interface/ItemSorter/FIS/Translation/FISCategories_en.txt"] = "$All\tAll\r\n$Pistols\tPistols\r\n";
        return modlist;
    }
}
