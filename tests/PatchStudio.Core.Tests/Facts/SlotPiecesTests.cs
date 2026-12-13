// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Facts;
using Shouldly;
using Fo4 = Mutagen.Bethesda.Fallout4;
using Sky = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Facts;

public sealed class SlotPiecesTests
{
    [Theory]
    [InlineData(Fo4.BipedObjectFlag.Body | Fo4.BipedObjectFlag.LeftHand, "armorBody")]
    [InlineData(Fo4.BipedObjectFlag.TorsoUnderArmor | Fo4.BipedObjectFlag.LeftLegUnderArmor, "armorBody")]
    [InlineData(Fo4.BipedObjectFlag.TorsoArmor, "armorBody")]
    [InlineData(Fo4.BipedObjectFlag.HairTop | Fo4.BipedObjectFlag.Headband, "helmet")]
    [InlineData(Fo4.BipedObjectFlag.LeftArmArmor, "armorHands")]
    [InlineData(Fo4.BipedObjectFlag.RightLegArmor, "armorFeet")]
    [InlineData(Fo4.BipedObjectFlag.Ring, "ring")]
    [InlineData(Fo4.BipedObjectFlag.Eyes, null)]
    public void AFallout4ArmorsSlotsSayItsPiece(Fo4.BipedObjectFlag flags, string? piece) =>
        SlotPieces.Of(GameCategory.Fallout4, BipedSlotFlags.Slots((uint)flags)).ShouldBe(piece);

    [Theory]
    [InlineData(Sky.BipedObjectFlag.Body | Sky.BipedObjectFlag.Hands, "armorBody")]
    [InlineData(Sky.BipedObjectFlag.Hair, "helmet")]
    [InlineData(Sky.BipedObjectFlag.Feet, "armorFeet")]
    [InlineData(Sky.BipedObjectFlag.Amulet, "necklace")]
    [InlineData(Sky.BipedObjectFlag.Tail, null)]
    public void ASkyrimArmorsSlotsSayItsPiece(Sky.BipedObjectFlag flags, string? piece) =>
        SlotPieces.Of(GameCategory.Skyrim, BipedSlotFlags.Slots((uint)flags)).ShouldBe(piece);
}
