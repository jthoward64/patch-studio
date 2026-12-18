// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordAccessTests
{
    private static readonly ModKey Plugin = ModKey.FromFileName("Base.esm");

    public static TheoryData<GameRelease, int, int> Games => new()
    {
        { GameRelease.SkyrimSE, 87, 24 },
        { GameRelease.Fallout4, 54, 33 },
    };

    [Theory]
    [MemberData(nameof(Games))]
    public void EveryFieldARecordTypeCanSetReadsBackWhatWasSet(GameRelease release, int settable, int links)
    {
        var (reader, mutator) = (RecordReaders.For(release), RecordMutators.For(release));
        var set = 0;
        foreach (var record in EveryRecord(release))
        {
            foreach (var field in Enum.GetValues<RecordField>().Where(f => mutator.CanSet(record, f)))
            {
                mutator.Set(record, field, 3);
                reader.Get(record, field).ShouldBe(3, $"{field} on {record.GetType().Name}");
                set++;
            }
        }
        set.ShouldBe(settable);
        _ = links;
    }

    [Theory]
    [MemberData(nameof(Games))]
    public void EveryLinkARecordTypeCanSetReadsBackWhatWasSetAndEmptiesAgain(GameRelease release, int fields, int settable)
    {
        var (reader, mutator) = (RecordReaders.For(release), RecordMutators.For(release));
        var target = new FormKey(Plugin, 0x900);
        var set = 0;
        foreach (var record in EveryRecord(release))
        {
            foreach (var link in Enum.GetValues<RecordLink>().Where(l => mutator.CanSetLink(record, l)))
            {
                reader.HasLink(record, link).ShouldBeTrue();
                mutator.SetLink(record, link, target);
                reader.Link(record, link).ShouldBe(target, $"{link} on {record.GetType().Name}");
                mutator.SetLink(record, link, null);
                reader.Link(record, link).ShouldBeNull($"{link} on {record.GetType().Name}");
                set++;
            }
        }
        set.ShouldBe(settable);
        _ = fields;
    }

    [Theory]
    [MemberData(nameof(Games))]
    public void EveryFlagARecordTypeCanSetTurnsOnAndOffAgain(GameRelease release, int fields, int links)
    {
        var (reader, mutator) = (RecordReaders.For(release), RecordMutators.For(release));
        var set = new List<(string Type, RecordFlagKind Flag)>();
        foreach (var record in EveryRecord(release))
        {
            foreach (var flag in Enum.GetValues<RecordFlagKind>().Where(f => mutator.CanSetFlag(record, f)))
            {
                mutator.SetFlag(record, flag, true);
                reader.Flag(record, flag).ShouldBe(true, $"{flag} on {record.GetType().Name}");
                mutator.SetFlag(record, flag, false);
                reader.Flag(record, flag).ShouldBe(false, $"{flag} on {record.GetType().Name}");
                set.Add((record.GetType().Name, flag));
            }
        }
        var skyrim = release == GameRelease.SkyrimSE;
        string[] leveled = skyrim ? ["LeveledItem", "LeveledNpc", "LeveledSpell"] : ["LeveledItem", "LeveledNpc"];
        RecordFlagKind[] leveledFlags = [RecordFlagKind.CalculateFromAllLevels, RecordFlagKind.CalculateForEachItem, RecordFlagKind.UseAll, .. skyrim ? [RecordFlagKind.SpecialLoot] : Array.Empty<RecordFlagKind>()];
        RecordFlagKind[] npcFlags =
        [
            RecordFlagKind.AutoCalcStats, RecordFlagKind.PcLevelMult, RecordFlagKind.Essential, RecordFlagKind.Protected, RecordFlagKind.IsCharGenFacePreset,
            RecordFlagKind.Respawn, RecordFlagKind.Unique, RecordFlagKind.DoesntAffectStealthMeter, RecordFlagKind.Summonable, RecordFlagKind.DoesNotBleed,
            RecordFlagKind.BleedoutOverride, RecordFlagKind.OppositeGenderAnims, RecordFlagKind.SimpleActor, RecordFlagKind.IsGhost, RecordFlagKind.Invulnerable,
            RecordFlagKind.Female, RecordFlagKind.TemplateTraits,
            .. skyrim ? [RecordFlagKind.UseTemplate, RecordFlagKind.LoopedScript, RecordFlagKind.LoopedAudio] : Array.Empty<RecordFlagKind>(),
        ];
        RecordFlagKind[] effectFlags =
        [
            RecordFlagKind.Hostile, RecordFlagKind.Recover, RecordFlagKind.Detrimental, RecordFlagKind.SnapToNavmesh, RecordFlagKind.NoHitEvent,
            RecordFlagKind.DispelWithKeywords, RecordFlagKind.NoDuration, RecordFlagKind.NoMagnitude, RecordFlagKind.NoArea, RecordFlagKind.FXPersist,
            RecordFlagKind.GoryVisuals, RecordFlagKind.HideInUI, RecordFlagKind.NoRecast, RecordFlagKind.PowerAffectsMagnitude, RecordFlagKind.PowerAffectsDuration,
            RecordFlagKind.Painless, RecordFlagKind.NoHitEffect, RecordFlagKind.NoDeathDispel,
        ];
        set.Where(s => s.Type != "Cell").ShouldBe(
            [
                ("PlacedNpc", RecordFlagKind.InitiallyDisabled), ("PlacedObject", RecordFlagKind.InitiallyDisabled), .. leveled.SelectMany(t => leveledFlags.Select(f => (t, f))),
                .. npcFlags.Select(f => ("Npc", f)), .. effectFlags.Select(f => ("MagicEffect", f)),
            ],
            ignoreOrder: true);
        set.Count(s => s.Type == "Cell").ShouldBeGreaterThan(5);
        set.ShouldNotContain(("Cell", RecordFlagKind.InitiallyDisabled));
        var keyword = EveryRecord(release).Single(r => r.GetType().Name == "Keyword");
        reader.Flag(keyword, RecordFlagKind.InitiallyDisabled).ShouldBeNull();
        Should.Throw<NotSupportedException>(() => mutator.SetFlag(keyword, RecordFlagKind.InitiallyDisabled, true));
        _ = (fields, links);
    }

    [Theory]
    [MemberData(nameof(Games))]
    public void WhatIsOnlyReadIsRefusedAndATypeWithoutAMemberHasNone(GameRelease release, int fields, int links)
    {
        var (reader, mutator) = (RecordReaders.For(release), RecordMutators.For(release));
        var records = EveryRecord(release).ToList();
        var worldspace = records.Single(r => r.GetType().Name == "Worldspace");
        var keyword = records.Single(r => r.GetType().Name == "Keyword");

        reader.HasLink(worldspace, RecordLink.ParentWorldspace).ShouldBeTrue();
        mutator.CanSetLink(worldspace, RecordLink.ParentWorldspace).ShouldBeFalse();
        Should.Throw<NotSupportedException>(() => mutator.SetLink(worldspace, RecordLink.ParentWorldspace, null));
        records.SelectMany(r => Enum.GetValues<RecordLink>().Where(l => reader.HasLink(r, l) && !mutator.CanSetLink(r, l)).Select(l => (r.GetType().Name, l)))
            .ShouldBe([("Armor", RecordLink.Race), ("Worldspace", RecordLink.ParentWorldspace)], ignoreOrder: true);

        reader.Get(keyword, RecordField.Weight).ShouldBeNull();
        reader.HasLink(keyword, RecordLink.Location).ShouldBeFalse();
        mutator.CanSet(keyword, RecordField.Weight).ShouldBeFalse();
        Should.Throw<NotSupportedException>(() => mutator.Set(keyword, RecordField.Weight, 1));
        _ = (fields, links);
    }

    [Fact]
    public void SettingANpcsLevelFixesItInPlaceOfOneFollowingThePlayersAndItIsWrittenSo()
    {
        using var tree = new TempTree();
        var skyrim = new Mutagen.Bethesda.Skyrim.SkyrimMod(Plugin, Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE);
        var bandit = skyrim.Npcs.AddNew("Bandit");
        bandit.Configuration.Level = new Mutagen.Bethesda.Skyrim.PcLevelMult { LevelMult = 1 };
        var fallout = new Mutagen.Bethesda.Fallout4.Fallout4Mod(Plugin, Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        var raider = fallout.Npcs.AddNew("Raider");
        raider.Level = new Mutagen.Bethesda.Fallout4.PcLevelMult { LevelMult = 1 };
        var (skyrimReader, skyrimMutator) = (RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE));
        var (falloutReader, falloutMutator) = (RecordReaders.For(GameRelease.Fallout4), RecordMutators.For(GameRelease.Fallout4));
        skyrimReader.Get(bandit, RecordField.Level).ShouldBeNull();
        falloutReader.Get(raider, RecordField.Level).ShouldBeNull();

        tree.Dir("Skyrim");
        tree.Dir("Fallout4");
        skyrimMutator.Set(bandit, RecordField.Level, 12.5);
        falloutMutator.Set(raider, RecordField.Level, 30);
        Mutagen.Bethesda.Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary(skyrim, tree.Path("Skyrim/Base.esm"));
        Mutagen.Bethesda.Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(fallout, tree.Path("Fallout4/Base.esm"));

        using var skyrimRead = Mutagen.Bethesda.Skyrim.SkyrimMod.CreateFromBinaryOverlay(tree.Path("Skyrim/Base.esm"), Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE);
        skyrimReader.Get(skyrimRead.Npcs.Single(), RecordField.Level).ShouldBe(13);
        using var falloutRead = Mutagen.Bethesda.Fallout4.Fallout4Mod.CreateFromBinaryOverlay(tree.Path("Fallout4/Base.esm"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        falloutReader.Get(falloutRead.Npcs.Single(), RecordField.Level).ShouldBe(30);
    }

    [Theory]
    [InlineData(GameRelease.SkyrimSE)]
    [InlineData(GameRelease.Fallout4)]
    public void AnArmorAddonsOtherRacesAreReadAndChangedAndItsOwnRaceIsNotAmongThem(GameRelease release)
    {
        var (reader, mutator) = (RecordReaders.For(release), RecordMutators.For(release));
        var (own, kept, added) = (new FormKey(Plugin, 0x900), new FormKey(Plugin, 0x901), new FormKey(Plugin, 0x902));
        IMajorRecord addon = release == GameRelease.SkyrimSE
            ? new Mutagen.Bethesda.Skyrim.ArmorAddon(new FormKey(Plugin, 0x800), Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE)
            {
                Race = new FormLinkNullable<Mutagen.Bethesda.Skyrim.IRaceGetter>(own),
                AdditionalRaces = [new FormLink<Mutagen.Bethesda.Skyrim.IRaceGetter>(kept)],
            }
            : new Mutagen.Bethesda.Fallout4.ArmorAddon(new FormKey(Plugin, 0x800), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4)
            {
                Race = new FormLinkNullable<Mutagen.Bethesda.Fallout4.IRaceGetter>(own),
                AdditionalRaces = [new FormLink<Mutagen.Bethesda.Fallout4.IRaceGetter>(kept)],
            };

        mutator.HasEntries(addon, RecordList.Races).ShouldBeTrue();
        reader.Entries(addon, RecordList.Races).ShouldBe([kept]);
        mutator.ChangeEntries(addon, RecordList.Races, [(added, 0)], [kept]);

        reader.Entries(addon, RecordList.Races).ShouldBe([added]);
        mutator.HasEntries(addon, RecordList.Perks).ShouldBeFalse();
    }

    [Theory]
    [InlineData(GameRelease.SkyrimSE)]
    [InlineData(GameRelease.Fallout4)]
    public void TurningOffTheTemplateTraitsFlagIsWhatGivesATemplatedNpcItsOwnFace(GameRelease release)
    {
        var (reader, mutator, game) = (RecordReaders.For(release), RecordMutators.For(release), PatchStudio.Core.Games.KnownGames.For(release));
        var template = new FormKey(Plugin, 0x900);
        IMajorRecord npc = release == GameRelease.SkyrimSE
            ? new Mutagen.Bethesda.Skyrim.Npc(new FormKey(Plugin, 0x800), Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE)
            {
                Template = new FormLinkNullable<Mutagen.Bethesda.Skyrim.INpcSpawnGetter>(template),
                Configuration = new Mutagen.Bethesda.Skyrim.NpcConfiguration { TemplateFlags = Mutagen.Bethesda.Skyrim.NpcConfiguration.TemplateFlag.Traits | Mutagen.Bethesda.Skyrim.NpcConfiguration.TemplateFlag.Stats },
            }
            : new Mutagen.Bethesda.Fallout4.Npc(new FormKey(Plugin, 0x800), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4)
            {
                DefaultTemplate = new FormLinkNullable<Mutagen.Bethesda.Fallout4.INpcSpawnGetter>(template),
                UseTemplateActors = Mutagen.Bethesda.Fallout4.Npc.TemplateActorType.Traits | Mutagen.Bethesda.Fallout4.Npc.TemplateActorType.Stats,
            };

        reader.Flag(npc, RecordFlagKind.TemplateTraits).ShouldBe(true);
        game.NpcAppearance.FaceTemplate(npc).ShouldBe(template);
        mutator.SetFlag(npc, RecordFlagKind.TemplateTraits, false);

        game.NpcAppearance.FaceTemplate(npc).ShouldBeNull();
        reader.Flag(npc, RecordFlagKind.TemplateTraits).ShouldBe(false);
        mutator.SetFlag(npc, RecordFlagKind.TemplateTraits, true);
        game.NpcAppearance.FaceTemplate(npc).ShouldBe(template);
    }

    [Fact]
    public void FollowingThePlayersLevelReadsTheOneNumberTheGameKeepsAsThousandthsAndBackAndItIsWrittenSo()
    {
        using var tree = new TempTree();
        var skyrim = new Mutagen.Bethesda.Skyrim.SkyrimMod(Plugin, Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE);
        var (guard, follower) = (skyrim.Npcs.AddNew("Guard"), skyrim.Npcs.AddNew("Follower"));
        guard.Configuration.Level = new Mutagen.Bethesda.Skyrim.NpcLevel { Level = 1500 };
        follower.Configuration.Level = new Mutagen.Bethesda.Skyrim.PcLevelMult { LevelMult = 0.25f };
        var fallout = new Mutagen.Bethesda.Fallout4.Fallout4Mod(Plugin, Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        var raider = fallout.Npcs.AddNew("Raider");
        raider.Level = new Mutagen.Bethesda.Fallout4.NpcLevel { Level = 2000 };
        var (skyrimReader, skyrimMutator) = (RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE));
        var (falloutReader, falloutMutator) = (RecordReaders.For(GameRelease.Fallout4), RecordMutators.For(GameRelease.Fallout4));

        skyrimMutator.SetFlag(guard, RecordFlagKind.PcLevelMult, true);
        skyrimMutator.SetFlag(follower, RecordFlagKind.PcLevelMult, false);
        falloutMutator.SetFlag(raider, RecordFlagKind.PcLevelMult, true);
        skyrimMutator.SetFlag(follower, RecordFlagKind.Essential, true);
        skyrimMutator.Set(follower, RecordField.CalcLevelMax, 40);
        falloutMutator.Set(raider, RecordField.XpValueOffset, -5);
        tree.Dir("Skyrim");
        tree.Dir("Fallout4");
        Mutagen.Bethesda.Skyrim.SkyrimModBinaryTranslationMixIn.WriteToBinary(skyrim, tree.Path("Skyrim/Base.esm"));
        Mutagen.Bethesda.Fallout4.Fallout4ModBinaryTranslationMixIn.WriteToBinary(fallout, tree.Path("Fallout4/Base.esm"));

        using var skyrimRead = Mutagen.Bethesda.Skyrim.SkyrimMod.CreateFromBinaryOverlay(tree.Path("Skyrim/Base.esm"), Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE);
        var (readGuard, readFollower) = (skyrimRead.Npcs.Single(n => n.EditorID == "Guard"), skyrimRead.Npcs.Single(n => n.EditorID == "Follower"));
        skyrimReader.Flag(readGuard, RecordFlagKind.PcLevelMult).ShouldBe(true);
        skyrimReader.Get(readGuard, RecordField.LevelMult).ShouldBe(1.5f);
        skyrimReader.Get(readGuard, RecordField.Level).ShouldBeNull();
        skyrimReader.Get(readFollower, RecordField.Level).ShouldBe(250);
        skyrimReader.Get(readFollower, RecordField.LevelMult).ShouldBeNull();
        skyrimReader.Flag(readFollower, RecordFlagKind.Essential).ShouldBe(true);
        skyrimReader.Flag(readFollower, RecordFlagKind.Protected).ShouldBe(false);
        skyrimReader.Get(readFollower, RecordField.CalcLevelMax).ShouldBe(40);
        using var falloutRead = Mutagen.Bethesda.Fallout4.Fallout4Mod.CreateFromBinaryOverlay(tree.Path("Fallout4/Base.esm"), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        falloutReader.Get(falloutRead.Npcs.Single(), RecordField.LevelMult).ShouldBe(2);
        falloutReader.Get(falloutRead.Npcs.Single(), RecordField.XpValueOffset).ShouldBe(-5);
    }

    [Fact]
    public void AWholeNumberFieldIsRoundedHalvesAwayFromZeroAndHeldToItsTypesRange()
    {
        var (reader, mutator) = (RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE));
        var weapon = new Mutagen.Bethesda.Skyrim.Weapon(new FormKey(Plugin, 0x800), Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE);
        var global = new Mutagen.Bethesda.Skyrim.GlobalShort(new FormKey(Plugin, 0x801), Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE);

        foreach (var (value, stored) in new[] { (12.5, 13.0), (12.4, 12), (-3, 0), (5e9, uint.MaxValue), (double.NaN, 0) })
        {
            mutator.Set(weapon, RecordField.Value, value);
            weapon.BasicStats!.Value.ShouldBe((uint)stored, $"{value}");
            reader.Stored(weapon, RecordField.Value, value).ShouldBe(stored, $"{value}");
        }
        mutator.Set(weapon, RecordField.Damage, 70000);
        weapon.BasicStats!.Damage.ShouldBe(ushort.MaxValue);
        mutator.Set(global, RecordField.GlobalValue, -2.5);
        global.Data.ShouldBe((short)-3);
        mutator.Set(global, RecordField.GlobalValue, -40000);
        global.Data.ShouldBe(short.MinValue);
        mutator.Set(weapon, RecordField.Speed, 1.25);
        weapon.Data!.Speed.ShouldBe(1.25f);
        reader.Stored(weapon, RecordField.Speed, 0.1).ShouldBe((float)0.1);
        reader.Stored(weapon, RecordField.Level, 0.5).ShouldBe(0.5);
    }

    [Fact]
    public void AFallout4SignedValueKeepsItsSignAndANegativeUnsignedOneIsZero()
    {
        var mutator = RecordMutators.For(GameRelease.Fallout4);
        var armor = new Mutagen.Bethesda.Fallout4.Armor(new FormKey(Plugin, 0x800), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        var weapon = new Mutagen.Bethesda.Fallout4.Weapon(new FormKey(Plugin, 0x801), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);

        mutator.Set(armor, RecordField.Value, -3.5);
        armor.Value.ShouldBe(-4);
        mutator.Set(armor, RecordField.ArmorRating, 7.5);
        armor.ArmorRating.ShouldBe((ushort)8);
        mutator.Set(weapon, RecordField.Value, -1);
        weapon.Value.ShouldBe(0u);
    }

    [Fact]
    public void ASkyrimReferenceWithoutAPlacementIsAtTheOriginAndKeepsNoneWhenOnlyItsScaleIsSet()
    {
        var (reader, mutator) = (RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE));
        var placed = new Mutagen.Bethesda.Skyrim.PlacedObject(new FormKey(Plugin, 0x800), Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE);

        reader.Get(placed, RecordField.PositionY).ShouldBe(0);
        reader.Get(placed, RecordField.Scale).ShouldBe(1);
        mutator.Set(placed, RecordField.Scale, 2);
        placed.Placement.ShouldBeNull();
        reader.Get(placed, RecordField.Scale).ShouldBe(2);

        mutator.Set(placed, RecordField.PositionY, 5);
        mutator.Set(placed, RecordField.RotationZ, 0.5);
        placed.Placement!.Position.ShouldBe(new Noggog.P3Float(0, 5, 0));
        placed.Placement.Rotation.ShouldBe(new Noggog.P3Float(0, 0, 0.5f));
    }

    // one of every concrete record type the game has
    private static IEnumerable<IMajorRecord> EveryRecord(GameRelease release)
    {
        var (anchor, gameRelease) = release.ToCategory() == GameCategory.Skyrim
            ? (typeof(Mutagen.Bethesda.Skyrim.Armor), (object)Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE)
            : (typeof(Mutagen.Bethesda.Fallout4.Armor), Mutagen.Bethesda.Fallout4.Fallout4Release.Fallout4);
        uint id = 0x800;
        foreach (var type in anchor.Assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false, IsPublic: true } && typeof(IMajorRecord).IsAssignableFrom(t)))
        {
            if (type.GetConstructor([typeof(FormKey), gameRelease.GetType()]) is { } make)
            {
                yield return (IMajorRecord)make.Invoke([new FormKey(Plugin, id++), gameRelease]);
            }
        }
    }
}
