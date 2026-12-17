// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Patchers.Kit;
using Shouldly;
using BodyPart = PatchStudio.Contract.MeshShape.BodyPart;

namespace PatchStudio.Patchers.Tests.Vanilla;

public sealed class WarmthTests
{
    private const string Warm = "vanilla:Survival_ArmorWarm", Cold = "vanilla:Survival_ArmorCold";

    private static readonly MeshShapeCheck UpperArms = BodyChecks.Skin(new SkinArea(BodyPart.UpperArm)), Forearms = BodyChecks.Skin(new SkinArea(BodyPart.Forearm));

    private readonly SkyrimMod _master = new(ModKey.FromFileName("Skyrim.esm"), SkyrimRelease.SkyrimSE);

    public WarmthTests()
    {
        foreach (var id in new[] { "Survival_ArmorWarm", "Survival_ArmorCold", "Survival_BodyAndHead", "ArmorMaterialDaedric", "ArmorMaterialIron", "DLC2ArmorMaterialStalhrimLight" })
        {
            _master.Keywords.AddNew(id);
        }
    }

    [Theory]
    [InlineData("Cuirass", BipedObjectFlag.Body, "ArmorMaterialDaedric", "Daedric is a warm material")]
    [InlineData("Gloves", BipedObjectFlag.Hands, "DLC2ArmorMaterialStalhrimLight", "Stalhrim Light is a warm material")]
    [InlineData("Shield", BipedObjectFlag.Shield, "ArmorMaterialDaedric", null)]
    [InlineData("Cuirass", BipedObjectFlag.Body, "ArmorMaterialIron", null)]
    [InlineData("Hooded Robes", BipedObjectFlag.Body, null, "Hooded")]
    [InlineData("Robes", BipedObjectFlag.Body, "Survival_BodyAndHead", "Hooded")]
    [InlineData("Hooded Mask", BipedObjectFlag.Head, null, null)]
    public void SuggestsWarmFromAWarmMaterialOrAHoodOnABodyPiece(string name, BipedObjectFlag slot, string? keyword, string? reason) =>
        Suggested("suggest", Armor(name, slot, keyword), null, RecipeAsks.Shown()).Where(s => s.Trait == Warm).Select(s => s.Reason).ShouldBe(reason is null ? [] : [reason]);

    [Theory]
    [InlineData(0.1, 0.1, 0.4, true)]
    [InlineData(0.3, 0.05, 0.4, true)]
    [InlineData(0.3, 0.2, 0.4, false)]
    [InlineData(0, 0, 0, false)]
    public void SuggestsColdForEachSexWhoseArmsABodyArmorLeavesBareUnlessItCoversNothing(double upper, double fore, double body, bool cold)
    {
        var shape = new FakeMeshShape { [UpperArms] = upper, [Forearms] = fore, [BodyChecks.Body] = body };

        var found = Suggested("mesh-shape", Armor("Cuirass", BipedObjectFlag.Body), shape, RecipeAsks.Run());

        found.Select(s => (s.Trait, s.Sex)).ShouldBe(cold ? [(Cold, MaleFemaleGender.Female), (Cold, MaleFemaleGender.Male)] : [], ignoreOrder: true);
    }

    [Fact]
    public void DoesNotSuggestColdForWhatIsWarmUnnamedUnplayableOrNotABodyArmorNorWithoutARun()
    {
        var shape = new FakeMeshShape { [BodyChecks.Body] = 0.4 };
        var unplayable = Armor("Skin", BipedObjectFlag.Body);
        var unnamed = Armor("Underwear", BipedObjectFlag.Body);
        unnamed.Name = null;
        unplayable.MajorFlags |= Mutagen.Bethesda.Skyrim.Armor.MajorFlag.NonPlayable;

        Suggested("mesh-shape", Armor("Daedric Bikini", BipedObjectFlag.Body, "ArmorMaterialDaedric"), shape, RecipeAsks.Run()).ShouldBeEmpty();
        Suggested("mesh-shape", unnamed, shape, RecipeAsks.Run()).ShouldBeEmpty();
        Suggested("mesh-shape", unplayable, shape, RecipeAsks.Run()).ShouldBeEmpty();
        Suggested("mesh-shape", Armor("Boots", BipedObjectFlag.Feet), shape, RecipeAsks.Run()).ShouldBeEmpty();
        Suggested("mesh-shape", Armor("Cuirass", BipedObjectFlag.Body), shape, RecipeAsks.Shown()).ShouldBeEmpty();
    }

    private Armor Armor(string name, BipedObjectFlag slot, string? keyword = null)
    {
        var armor = _master.Armors.AddNew(name.Replace(" ", "", StringComparison.Ordinal));
        armor.Name = name;
        armor.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.LightArmor, FirstPersonFlags = slot };
        armor.Keywords = keyword is null ? [] : [_master.Keywords.Single(k => k.EditorID == keyword).ToLink()];
        return armor;
    }

    private List<Suggestion> Suggested(string recipe, Armor armor, FakeMeshShape? shape, RecipeAsk ask)
    {
        var modlist = new TestModlist(GameRelease.SkyrimSE, _master) { MeshShape = shape };
        return [.. BuiltPatchers.Open("vanilla", modlist).Recipes.Single(r => r.Info.Name == recipe).Suggest(modlist.Context(armor), ask)];
    }
}
