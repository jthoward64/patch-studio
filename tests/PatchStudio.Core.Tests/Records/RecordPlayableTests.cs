// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Records;
using Shouldly;
using Fo4 = Mutagen.Bethesda.Fallout4;
using Sky = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordPlayableTests
{
    [Fact]
    public void ASkyrimRecordIsNotPlayableWhenItsHeaderOrItsOwnDataSaysSo()
    {
        var mod = new Sky.SkyrimMod(ModKey.FromFileName("Items.esp"), Sky.SkyrimRelease.SkyrimSE);
        List<(string What, IMajorRecordGetter Record, bool? Playable)> cases = [];
        void Case(string what, IMajorRecordGetter record, bool? playable) => cases.Add((what, record, playable));

        Case("plain armor", mod.Armors.AddNew(), true);
        var headerArmor = mod.Armors.AddNew();
        headerArmor.MajorFlags |= Sky.Armor.MajorFlag.NonPlayable;
        Case("armor flagged in its header", headerArmor, false);
        var bodyArmor = mod.Armors.AddNew();
        bodyArmor.BodyTemplate = new Sky.BodyTemplate { Flags = Sky.BodyTemplate.Flag.NonPlayable };
        Case("armor flagged in its body template", bodyArmor, false);

        var weapon = mod.Weapons.AddNew();
        weapon.Data = new Sky.WeaponData();
        Case("plain weapon", weapon, true);
        var headerWeapon = mod.Weapons.AddNew();
        headerWeapon.MajorFlags |= Sky.Weapon.MajorFlag.NonPlayable;
        Case("weapon flagged in its header", headerWeapon, false);
        var dataWeapon = mod.Weapons.AddNew();
        dataWeapon.Data = new Sky.WeaponData { Flags = Sky.WeaponData.Flag.NonPlayable };
        Case("weapon flagged in its data", dataWeapon, false);

        Case("plain ammo", mod.Ammunitions.AddNew(), true);
        var headerAmmo = mod.Ammunitions.AddNew();
        headerAmmo.MajorFlags |= Sky.Ammunition.MajorFlag.NonPlayable;
        Case("ammo flagged in its header", headerAmmo, false);
        var dataAmmo = mod.Ammunitions.AddNew();
        dataAmmo.Flags |= Sky.Ammunition.Flag.NonPlayable;
        Case("ammo flagged in its data", dataAmmo, false);

        Case("plain key", mod.Keys.AddNew(), true);
        var key = mod.Keys.AddNew();
        key.MajorFlags |= Sky.Key.MajorFlag.NonPlayable;
        Case("key flagged in its header", key, false);
        Case("plain misc item", mod.MiscItems.AddNew(), true);
        var misc = mod.MiscItems.AddNew();
        misc.MajorFlags |= Sky.MiscItem.MajorFlag.NonPlayable;
        Case("misc item flagged in its header", misc, false);

        Case("eyes without Playable", mod.Eyes.AddNew(), false);
        var eyes = mod.Eyes.AddNew();
        eyes.Flags = Sky.Eyes.Flag.Playable;
        Case("eyes flagged Playable", eyes, true);
        var hiddenEyes = mod.Eyes.AddNew();
        hiddenEyes.Flags = Sky.Eyes.Flag.Playable;
        hiddenEyes.MajorFlags |= Sky.Eyes.MajorFlag.NonPlayable;
        Case("eyes flagged Playable with a non-playable header", hiddenEyes, false);

        var part = mod.HeadParts.AddNew();
        part.Flags = Sky.HeadPart.Flag.Playable;
        Case("head part flagged Playable", part, true);
        var hiddenPart = mod.HeadParts.AddNew();
        hiddenPart.Flags = Sky.HeadPart.Flag.Playable;
        hiddenPart.MajorFlags |= Sky.HeadPart.MajorFlag.NonPlayable;
        Case("head part flagged Playable with a non-playable header", hiddenPart, false);

        var perk = mod.Perks.AddNew();
        perk.Playable = true;
        Case("perk marked Playable", perk, true);
        var hiddenPerk = mod.Perks.AddNew();
        hiddenPerk.Playable = true;
        hiddenPerk.MajorFlags |= Sky.Perk.MajorFlag.NonPlayable;
        Case("perk marked Playable with a non-playable header", hiddenPerk, false);
        Case("perk without Playable", mod.Perks.AddNew(), false);

        var race = mod.Races.AddNew();
        race.Flags = Sky.Race.Flag.Playable;
        Case("race flagged Playable", race, true);
        Case("race without Playable", mod.Races.AddNew(), false);

        var color = mod.Colors.AddNew();
        color.Playable = true;
        Case("color marked Playable", color, true);
        Case("color without Playable", mod.Colors.AddNew(), false);

        Case("an NPC, which has no such flag", mod.Npcs.AddNew(), null);

        cases.Where(c => RecordPlayable.Of(c.Record) != c.Playable).Select(c => $"{c.What}: {RecordPlayable.Of(c.Record)}").ShouldBeEmpty();
    }

    [Fact]
    public void AFallout4RecordIsNotPlayableWhenItsHeaderOrItsOwnDataSaysSo()
    {
        var mod = new Fo4.Fallout4Mod(ModKey.FromFileName("Items.esp"), Fo4.Fallout4Release.Fallout4);
        List<(string What, IMajorRecordGetter Record, bool? Playable)> cases = [];
        void Case(string what, IMajorRecordGetter record, bool? playable) => cases.Add((what, record, playable));

        Case("plain armor", mod.Armors.AddNew(), true);
        var armor = mod.Armors.AddNew();
        armor.MajorFlags |= Fo4.Armor.MajorFlag.NonPlayable;
        Case("armor flagged in its header", armor, false);

        Case("plain weapon", mod.Weapons.AddNew(), true);
        var weapon = mod.Weapons.AddNew();
        weapon.MajorFlags |= Fo4.Weapon.MajorFlag.NonPlayable;
        Case("weapon flagged in its header", weapon, false);

        Case("plain ammo", mod.Ammunitions.AddNew(), true);
        var headerAmmo = mod.Ammunitions.AddNew();
        headerAmmo.MajorFlags |= Fo4.Ammunition.MajorFlag.NonPlayable;
        Case("ammo flagged in its header", headerAmmo, false);
        var dataAmmo = mod.Ammunitions.AddNew();
        dataAmmo.Flags |= Fo4.Ammunition.Flag.NonPlayable;
        Case("ammo flagged in its data", dataAmmo, false);

        var part = mod.HeadParts.AddNew();
        part.Flags = Fo4.HeadPart.Flag.Playable;
        Case("head part flagged Playable", part, true);
        var hiddenPart = mod.HeadParts.AddNew();
        hiddenPart.Flags = Fo4.HeadPart.Flag.Playable;
        hiddenPart.MajorFlags |= Fo4.HeadPart.MajorFlag.NonPlayable;
        Case("head part flagged Playable with a non-playable header", hiddenPart, false);
        Case("head part without Playable", mod.HeadParts.AddNew(), false);

        var color = mod.Colors.AddNew();
        color.Flags = Fo4.ColorRecord.Flag.Playable;
        Case("color flagged Playable", color, true);
        var hiddenColor = mod.Colors.AddNew();
        hiddenColor.Flags = Fo4.ColorRecord.Flag.Playable;
        hiddenColor.MajorFlags |= Fo4.ColorRecord.MajorFlag.NonPlayable;
        Case("color flagged Playable with a non-playable header", hiddenColor, false);

        var perk = mod.Perks.AddNew();
        perk.Playable = true;
        Case("perk marked Playable", perk, true);
        var hiddenPerk = mod.Perks.AddNew();
        hiddenPerk.Playable = true;
        hiddenPerk.MajorFlags |= Fo4.Perk.MajorFlag.NonPlayable;
        Case("perk marked Playable with a non-playable header", hiddenPerk, false);

        var race = mod.Races.AddNew();
        race.Flags = Fo4.Race.Flag.Playable;
        Case("race flagged Playable", race, true);
        Case("race without Playable", mod.Races.AddNew(), false);

        Case("an NPC, which has no such flag", mod.Npcs.AddNew(), null);

        cases.Where(c => RecordPlayable.Of(c.Record) != c.Playable).Select(c => $"{c.What}: {RecordPlayable.Of(c.Record)}").ShouldBeEmpty();
    }

    [Theory]
    [InlineData(GameRelease.SkyrimSE, new[] { "Ammunition", "Armor", "ColorRecord", "Eyes", "HeadPart", "Key", "MiscItem", "Perk", "Race", "Weapon" })]
    [InlineData(GameRelease.Fallout4, new[] { "Ammunition", "Armor", "ColorRecord", "HeadPart", "Perk", "Race", "Weapon" })]
    public void EveryTypeFlaggedPlayableOrNotAndNoOtherIsOffered(GameRelease release, string[] names) =>
        RecordKinds.For(release).Where(k => k.Playable).Select(k => k.Name).Order(StringComparer.Ordinal).ShouldBe(names);
}
