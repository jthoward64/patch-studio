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
    public void ObjectTemplatesNamedLikeTheItemTakeItsTagsAndOthersKeepTheirNames()
    {
        var unique = _mod.Weapons.AddNew("Unique");
        unique.Name = "[Rifle] Kellogg's Pistol";
        unique.ObjectTemplates =
        [
            new ObjectTemplate<Weapon.Property> { Name = "Kellogg's Pistol" },
            new ObjectTemplate<Weapon.Property> { Name = "[Rifle] Kellogg's Pistol" },
            new ObjectTemplate<Weapon.Property> { Name = "Default" },
        ];
        var modlist = Modlist(Config);

        var edits = BuiltPatchers.Open("fis", modlist).Traits.Single(t => t.Info.Name == "Pistol").Expand(modlist.Context(unique)).ToList();

        edits.Select(e => e.Change).OfType<RenameObjectTemplates>().ShouldBe(
        [
            new RenameObjectTemplates("Kellogg's Pistol", "[Pistol] Kellogg's Pistol"),
            new RenameObjectTemplates("[Rifle] Kellogg's Pistol", "[Pistol] Kellogg's Pistol"),
        ]);
    }

    [Fact]
    public void TagsBecomeTraitsThatReplaceTheFisTagANameStartsWith()
    {
        var rifle = _mod.Weapons.AddNew("Rifle");
        rifle.Name = "[Rifle] Hunting Rifle";
        var modlist = Modlist(Config);

        var traits = BuiltPatchers.Open("fis", modlist).Traits;

        traits.Select(t => (t.Info.Name, t.Info.DisplayName, t.Info.Category, t.Info.Group)).ShouldBe([("Pistol", "[Pistol]", "Pistols", "FIS"), ("Rifle", "[Rifle]", "FIS", "FIS")]);
        DeclaredTypes.ShouldCover(traits[0], modlist, _mod);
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
