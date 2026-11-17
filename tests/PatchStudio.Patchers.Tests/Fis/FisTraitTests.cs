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

        var traits = Patchers.Open("fis", modlist).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category)).ShouldBe([("Pistol", "[Pistol]", "Pistols"), ("Rifle", "[Rifle]", "FIS")]);
        var context = modlist.Context(rifle);
        traits[1].IsPresent(context).ShouldBeTrue();
        traits[0].IsPresent(context).ShouldBeFalse();
        traits[0].Expand(context).ShouldBe(
        [
            new SetName(rifle.FormKey, "Hunting Rifle"),
            new AddNameTag(rifle.FormKey, NameTagPosition.Prefix, "[Pistol]"),
        ]);
    }

    [Fact]
    public void OpensOnlyForSquareBracketTags() =>
        Patchers.Get("fis").Open(Modlist(Config.Replace("SQUARE_BRACKET", "BRACKETS_PIPE", StringComparison.Ordinal))).ShouldBeNull();

    private TestModlist Modlist(string config)
    {
        var modlist = new TestModlist(GameRelease.Fallout4, _mod);
        modlist.Files["Interface/ItemSorter/FIS (FallUI Item Sorter).xml"] = config;
        modlist.Files["Interface/ItemSorter/FIS/FIS Categories.xml"] = Categories;
        modlist.Files["Interface/ItemSorter/FIS/Translation/FISCategories_en.txt"] = "$All\tAll\r\n$Pistols\tPistols\r\n";
        return modlist;
    }
}
