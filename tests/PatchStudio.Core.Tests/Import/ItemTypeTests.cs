// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Import;
using PatchStudio.Core.Records;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;

namespace PatchStudio.Core.Tests.Import;

public sealed class ItemTypeTests
{
    [Fact]
    public void Fallout4WeaponsHaveATypeAndItsArmorsNone()
    {
        var mod = new Fallout4.Fallout4Mod(ModKey.FromFileName("Base.esm"), Fallout4.Fallout4Release.Fallout4);
        var rifle = mod.Weapons.AddNew("Rifle");
        rifle.AnimationType = Fallout4.Weapon.AnimationTypes.Gun;
        var reader = RecordReaders.For(GameRelease.Fallout4);

        reader.Type(rifle).ShouldBe("Gun");
        reader.Type(mod.Armors.AddNew("Vest")).ShouldBeNull();
    }

    [Theory]
    [InlineData(GameRelease.SkyrimSE, new[] { "Armor", "Weapon" })]
    [InlineData(GameRelease.Fallout4, new[] { "Weapon" })]
    public void OnlyArmorsAndWeaponsWithATypeFieldAreTyped(GameRelease release, string[] typed) =>
        RecordKinds.For(release).Where(k => k.Typed).Select(k => k.Name).ShouldBe(typed, ignoreOrder: true);
}
