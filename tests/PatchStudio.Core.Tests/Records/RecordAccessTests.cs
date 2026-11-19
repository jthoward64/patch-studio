// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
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
        { GameRelease.SkyrimSE, 47, 20 },
        { GameRelease.Fallout4, 42, 21 },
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
        set.Where(s => s.Type != "Cell").ShouldBe([("PlacedNpc", RecordFlagKind.InitiallyDisabled), ("PlacedObject", RecordFlagKind.InitiallyDisabled)], ignoreOrder: true);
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
            .ShouldBe([("Worldspace", RecordLink.ParentWorldspace)]);

        reader.Get(keyword, RecordField.Weight).ShouldBeNull();
        reader.HasLink(keyword, RecordLink.Location).ShouldBeFalse();
        mutator.CanSet(keyword, RecordField.Weight).ShouldBeFalse();
        Should.Throw<NotSupportedException>(() => mutator.Set(keyword, RecordField.Weight, 1));
        _ = (fields, links);
    }

    [Fact]
    public void ASkyrimNpcsLevelIsReadButNotSetAndNoneWhenItFollowsThePlayers()
    {
        var (reader, mutator) = (RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE));
        var npc = new Mutagen.Bethesda.Skyrim.Npc(new FormKey(Plugin, 0x800), Mutagen.Bethesda.Skyrim.SkyrimRelease.SkyrimSE);

        npc.Configuration.Level = new Mutagen.Bethesda.Skyrim.NpcLevel { Level = 12 };
        reader.Get(npc, RecordField.Level).ShouldBe(12);
        mutator.CanSet(npc, RecordField.Level).ShouldBeFalse();
        npc.Configuration.Level = new Mutagen.Bethesda.Skyrim.PcLevelMult { LevelMult = 1 };
        reader.Get(npc, RecordField.Level).ShouldBeNull();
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
