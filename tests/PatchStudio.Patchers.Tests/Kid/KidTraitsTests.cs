// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kid;

/// <summary>KID's trait filters, as a rule's fourth field gives them, against an armor and a weapon of known make.</summary>
public sealed class KidTraitsTests
{
    [Theory]
    [InlineData("HEAVY", true)]
    [InlineData("LIGHT", false)]
    [InlineData("CLOTHING", false)]
    [InlineData("E", true)]
    [InlineData("-E", false)]
    [InlineData("T", false)]
    [InlineData("-T", true)]
    [InlineData("AR(30/50)", true)]
    [InlineData("AR(10)", false)]
    [InlineData("AR(50)", false)]
    [InlineData("W(10/20)", true)]
    [InlineData("W(16)", false)]
    [InlineData("32", true)]
    [InlineData("30", false)]
    [InlineData("HEAVY,32,AR(30/50)", true)]
    [InlineData("HEAVY,30", false)]
    public void ArmorTraitsMatchAsKidReadsThem(string traits, bool matches) =>
        Matches("Armor", traits, Armor()).ShouldBe(matches);

    [Theory]
    [InlineData("OneHandSword", true)]
    [InlineData("Bow", false)]
    [InlineData("D(5/10)", true)]
    [InlineData("D(9)", false)]
    [InlineData("W(9/11)", true)]
    [InlineData("-E", true)]
    [InlineData("E", false)]
    [InlineData("-T", true)]
    [InlineData("OneHandSword,D(5/10),-E", true)]
    public void WeaponTraitsMatchAsKidReadsThem(string traits, bool matches) =>
        Matches("Weapon", traits, Weapon()).ShouldBe(matches);

    [Fact]
    public void UnknownTraitTokensAreIgnored()
    {
        var mod = Mod();
        var armor = Armor(mod);
        var modlist = new TestModlist(GameRelease.SkyrimSE, mod);
        modlist.Files["A_KID.ini"] = "Keyword = PS_Tested|Armor|NONE|HEAVY,SHINY|100";

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.Expand(modlist.Context(armor)).ShouldHaveSingleItem();
        layer.Problems.ShouldBeEmpty();
    }

    [Theory]
    [InlineData("4294967296", true)]
    [InlineData("4294967295", false)]
    public void AnArmorLineWithASlotThatFitsNo32BitsIsSkippedAndOnePastTheSlotsIsLeftUndecided(string slot, bool skipped)
    {
        var mod = Mod();
        var helmet = mod.Armors.AddNew("Helmet");
        var modlist = new TestModlist(GameRelease.SkyrimSE, mod);
        modlist.Files["A_KID.ini"] = $"Keyword = PS_Tested|Armor|NONE|{slot}";

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.Expand(modlist.Context(helmet)).ShouldBeEmpty();
        layer.Problems.ShouldHaveSingleItem().Text.StartsWith("value cannot be parsed by KID", StringComparison.Ordinal).ShouldBe(skipped);
    }

    [Theory]
    [InlineData("S,")]
    [InlineData("99999999999")]
    public void ABookLineWithASkillThatIsNoNumberIsSkipped(string traits)
    {
        var mod = Mod();
        var spell = mod.Spells.AddNew("Flames");
        var tome = mod.Books.AddNew("Tome");
        tome.Teaches = new BookSpell { Spell = spell.ToNullableLink() };
        var novel = mod.Books.AddNew("Novel");
        var modlist = new TestModlist(GameRelease.SkyrimSE, mod);
        modlist.Files["A_KID.ini"] = $"Keyword = PS_Tested|Book|NONE|{traits}";

        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();

        layer.Expand(modlist.Context(tome)).ShouldBeEmpty();
        layer.Expand(modlist.Context(novel)).ShouldBeEmpty();
        layer.Problems.ShouldHaveSingleItem().Text.ShouldStartWith("value cannot be parsed by KID");
    }

    private static bool Matches(string type, string traits, (SkyrimMod Mod, SkyrimMajorRecord Record) target)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, target.Mod);
        modlist.Files["A_KID.ini"] = $"Keyword = PS_Tested|{type}|NONE|{traits}|100";
        var layer = BuiltPatchers.Open("kid", modlist).RuntimeLayers.ShouldHaveSingleItem();
        layer.Problems.ShouldBeEmpty();
        return layer.Expand(modlist.Context(target.Record)).Select(e => e.Edit).Contains(new Edit(target.Record.FormKey, new AddKeyword(new RuntimeKeyword("PS_Tested"))));
    }

    private static SkyrimMod Mod() => new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    // heavy body armor, enchanted, not made from a template, rated 40 and weighing 15
    private static (SkyrimMod, SkyrimMajorRecord) Armor()
    {
        var mod = Mod();
        return (mod, Armor(mod));
    }

    private static Armor Armor(SkyrimMod mod)
    {
        var armor = mod.Armors.AddNew("Cuirass");
        armor.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        armor.ArmorRating = 40;
        armor.Weight = 15;
        armor.ObjectEffect.SetTo(mod.ObjectEffects.AddNew("Enchantment"));
        return armor;
    }

    // a one-handed sword, not enchanted, dealing 8 and weighing 10
    private static (SkyrimMod, SkyrimMajorRecord) Weapon()
    {
        var mod = Mod();
        var sword = mod.Weapons.AddNew("Sword");
        sword.Data = new WeaponData { AnimationType = WeaponAnimationType.OneHandSword };
        sword.BasicStats = new WeaponBasicStats { Damage = 8, Weight = 10 };
        return (mod, sword);
    }
}
