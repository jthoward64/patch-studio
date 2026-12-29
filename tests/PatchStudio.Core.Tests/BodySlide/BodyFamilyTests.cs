// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.BodySlide;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.BodySlide;

/// <summary>The body an outfit is made for, told from its project.</summary>
public sealed class BodyFamilyTests
{
    [Theory]
    // the sliders' family wins over a name of another's
    [InlineData(GameCategory.Skyrim, "UNP Low", "Nocturnal_Collar_3BA", BodyType.Unp)]
    [InlineData(GameCategory.Skyrim, "UNP Low", "Dress BHUNP", BodyType.Bhunp)]
    [InlineData(GameCategory.Skyrim, "VanillaSSELo", "[CBBE 3BA] Dress", BodyType.ThreeBA)]
    [InlineData(GameCategory.Skyrim, "VanillaSSELo", "CBBE Dress (3BBB)", BodyType.ThreeBA)]
    [InlineData(GameCategory.Skyrim, "VanillaSSELo", "CBBE Dress", BodyType.Cbbe)]
    [InlineData(GameCategory.Skyrim, "VanillaSSELo", "Dress", BodyType.Cbbe)]
    [InlineData(GameCategory.Skyrim, "VanillaSSELo;LabiaTightUp", "Dress", BodyType.ThreeBA)]
    [InlineData(GameCategory.Skyrim, "VanillaSSELo;LabiaTightUp", "CBBE Dress", BodyType.Cbbe)]
    [InlineData(GameCategory.Skyrim, "Weight 0 to 1", "Shirt", BodyType.Himbo)]
    [InlineData(GameCategory.Skyrim, "", "himbo_shirt", BodyType.Himbo)]
    [InlineData(GameCategory.Skyrim, "", "Sunpriest Robes", null)]
    [InlineData(GameCategory.Skyrim, "", "CBBE and HIMBO Boots", null)]
    [InlineData(GameCategory.Skyrim, "", "Hat;CBBE.osp;HIMBO", BodyType.Cbbe)]
    [InlineData(GameCategory.Skyrim, "Arms", "Fusion Girl Hat", null)]
    [InlineData(GameCategory.Fallout4, "VanillaFo4", "Vault Suit", BodyType.Cbbe)]
    [InlineData(GameCategory.Fallout4, "VanillaFo4", "Vault Suit TWB", BodyType.Twb)]
    [InlineData(GameCategory.Fallout4, "SeveNBase Bombshell", "Vault Suit", BodyType.FusionGirl)]
    [InlineData(GameCategory.Fallout4, "", "FG_Vault Suit", BodyType.FusionGirl)]
    [InlineData(GameCategory.Fallout4, "BTARYAYDA", "Vault Suit", BodyType.BodyTalk)]
    [InlineData(GameCategory.Fallout4, "VanillaSSELo", "Vault Suit", null)]
    public void ItIsToldByItsSlidersThenByWhatNamesIt(GameCategory game, string sliders, string names, BodyType? body) =>
        BodyFamily.BodyOf(game, sliders.Split(';').ToHashSet(), names.Split(';')).ShouldBe(body);

    [Fact]
    public void ItsNameThenItsFileThenItsShapesThenItsGroupsNameIt()
    {
        using var mods = new BodySlideMods();
        static string Set(string name, string shape = "S") => BodySlideMods.Set(name, name).Replace(">S</Shape>", $">{shape}</Shape>", StringComparison.Ordinal);
        mods.Sets("Mod", "3BA/HIMBO.osp", Set("CBBE A", "UNP") + Set("B", "UNP"));
        mods.Sets("Mod", "plain.osp", Set("C", "UNP") + Set("D") + Set("E") + Set("F").Replace("</SliderSet>", """<Slider name="Weight 0 to 1"/></SliderSet>""", StringComparison.Ordinal));
        mods.Group("Mod", "3BA", "CBBE A", "B", "C", "D");
        mods.Group("Mod", "CBBE", "D");

        mods.Read().Outfits.ToDictionary(o => o.Id.Name, o => o.Body).ShouldBe(
            new Dictionary<string, BodyType?> { ["CBBE A"] = BodyType.Cbbe, ["B"] = BodyType.Himbo, ["C"] = BodyType.Unp, ["D"] = BodyType.ThreeBA, ["E"] = null, ["F"] = BodyType.Himbo },
            ignoreOrder: true);
    }
}
