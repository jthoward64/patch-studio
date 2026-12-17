// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Fallout4;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Hhs;

/// <summary>Shoes HHS lifts to a height they are not shaped for, and the heel height Trait it suggests for them.</summary>
public sealed class HeelShapeRecipeTests
{
    private readonly Fallout4Mod _mod = new(ModKey.FromFileName("Shoes.esp"), Fallout4Release.Fallout4);

    [Theory]
    [InlineData(0.4f, 5.0, 0.0)]
    [InlineData(1.9f, 4.5, 0.0)]
    [InlineData(6.04f, 3.0, 6.0)]
    [InlineData(6.04f, 5.0, null)]
    [InlineData(1.9f, 3.5, null)]
    [InlineData(0.4f, null, null)]
    public void AShoeIsSuggestedTheHeightOfItsShapeWhereHhsLiftsItMoreThanTwoUnitsOff(float shape, double? lifted, double? suggested)
    {
        var (shoes, modlist) = Shoes(shape);
        if (lifted is { } height)
        {
            modlist.Files["Meshes/Shoes/Her.txt"] = FormattableString.Invariant($"Height={height}");
        }

        var found = Suggest(modlist, shoes, height: lifted);

        found.Select(s => s.Value).ShouldBe(suggested is { } value ? [TraitValue.Of(value)] : []);
        found.ShouldAllBe(s => s.Trait == "hhs:HeelHeight" && s.Sex == MaleFemaleGender.Female);
    }

    [Fact]
    public void NothingIsSuggestedWhereNoTextCouldSetTheHeightOrOnlyTheMansMeshIsLifted()
    {
        var (shoes, modlist) = Shoes(0.4f);
        modlist.MeshFloats[("Meshes/Shoes/Her.nif", "HHS")] = 5;
        Suggest(modlist, shoes, 5).ShouldBeEmpty();

        modlist.MeshFloats.Clear();
        modlist.Files["F4SE/Plugins/HHS/Her.txt"] = "Height=5";
        Suggest(modlist, shoes, 5).ShouldBeEmpty();

        modlist.Files.Remove("F4SE/Plugins/HHS/Her.txt");
        modlist.Files["Meshes/Shoes/His.txt"] = "Height=5";
        Suggest(modlist, shoes, 5).ShouldBeEmpty();
    }

    [Fact]
    public void TheTraitHoldsAndSetsTheHeightOfArmorsWithMeshes()
    {
        var (shoes, modlist) = Shoes(0.4f);
        var bare = _mod.Armors.AddNew("Bare");
        var trait = BuiltPatchers.Open("hhs", modlist).Traits.ShouldHaveSingleItem().ShouldBeAssignableTo<IValueTrait>()!;
        var (plain, lifted) = (Lifted(modlist, shoes, null), Lifted(modlist, shoes, 5));

        (trait.AppliesTo(plain), trait.AppliesTo(modlist.Context(bare))).ShouldBe((true, false));
        (trait.Held(plain), trait.Held(lifted)).ShouldBe((null, TraitValue.Of(5)));
        var five = trait.SetTo(TraitValue.Of(5))!;
        (five.IsPresent(plain), five.IsPresent(lifted)).ShouldBe((false, true));
        five.Expand(plain).ShouldBe([new Edit(shoes.FormKey, new SetField(RecordField.HeelHeight, 5))]);
        (trait.SetTo(TraitValue.Of("high")), trait.SetTo(TraitValue.Of(double.NaN))).ShouldBe((null, null));
    }

    private static List<Suggestion> Suggest(TestModlist modlist, Armor shoes, double? height)
    {
        var recipe = BuiltPatchers.Open("hhs", modlist).Recipes.ShouldHaveSingleItem();
        var record = Lifted(modlist, shoes, height);
        recipe.Suggest(record, RecipeAsk.Shown(modlist)).ShouldBeEmpty();
        return [.. recipe.Suggest(record, RecipeAsk.Shown(modlist) with { Running = true })];
    }

    // the armor with the height HHS gives it
    private static EffectiveContext Lifted(TestModlist modlist, Armor shoes, double? height) =>
        EffectiveContext.Of(modlist.Context(shoes), height is { } h ? [new Edit(shoes.FormKey, new SetField(RecordField.HeelHeight, h))] : [], modlist);

    // shoes whose heels on women stand that high over their toes
    private (Armor Shoes, TestModlist Modlist) Shoes(float shape)
    {
        var addon = new ArmorAddon(_mod) { EditorID = "ShoesAA", WorldModel = new GenderedItem<Model?>(new Model { File = "Shoes\\His.nif" }, new Model { File = "Shoes\\Her.nif" }) };
        _mod.ArmorAddons.Add(addon);
        var shoes = _mod.Armors.AddNew("Shoes");
        shoes.Armatures.Add(new ArmorAddonModel { ArmorAddon = addon.ToNullableLink() });
        var soles = new[] { BodyChecks.LeftUnderFoot, BodyChecks.RightUnderFoot }.SelectMany(foot => foot.Select((check, i) => (check, Height: i == 0 ? shape : 0)));
        var modlist = new TestModlist(GameRelease.Fallout4, _mod)
        {
            MeshShape = new FakeMeshShape { Soles = soles.ToDictionary(s => s.check, s => s.Height), [BodyChecks.Body] = 1 },
        };
        modlist.Binary["F4SE/Plugins/HHS.dll"] = [];
        return (shoes, modlist);
    }
}
