// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using F = Mutagen.Bethesda.Fallout4;
using S = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>The cell fields a winning override should not put back, after PJM's previs checker (FO4Check_PreVisbines.pas V4.9i, lines 941-1010); on Skyrim,
/// each with the tag of Wrye Bash's cell group holding it (6b34d6b <c>game/skyrim/__init__.py</c> <c>cellRecAttrs</c>), which Fallout 4 has none of.</summary>
internal static class CellRegressions
{
    private const uint PartialForm = 0x4000;

    public static RegressionKind Skyrim(GameRelease release)
    {
        static bool Interior(IMajorRecordGetter cell) => ((S.ICellGetter)cell).Flags.HasFlag(S.Cell.Flag.IsInteriorCell);
        return new("Cell", typeof(S.Cell), typeof(S.ICellGetter), _ => false,
        [
            .. Shared(Interior).Select(f => f with { Tag = SkyrimTag(f.Field.Name) }),
            .. Flags(release, Interior, [RecordFlagKind.NoLodWater, RecordFlagKind.PublicArea, RecordFlagKind.HandChanged],
                [RecordFlagKind.ShowSky, RecordFlagKind.UseSkyLighting, RecordFlagKind.HasWater, RecordFlagKind.CantTravelFromHere]).Select(f => f with { Tag = SkyrimTag(f.Field.Name) }),
        ]);
    }

    public static RegressionKind Fallout4(GameRelease release)
    {
        static bool Interior(IMajorRecordGetter cell) => ((F.ICellGetter)cell).Flags.HasFlag(F.Cell.Flag.IsInteriorCell);
        return new("Cell", typeof(F.Cell), typeof(F.ICellGetter), c => (c.MajorRecordFlagsRaw & PartialForm) != 0,
        [
            .. Shared(Interior),
            new(new CopiedField("GodRays"), KeepsBlank: true, Interior),
            new(new CopiedField("ExteriorLod"), KeepsBlank: false, Interior),
            new(new CopiedField("WaterEnvironmentMap"), KeepsBlank: false, Interior),
            .. Flags(release, Interior, [RecordFlagKind.NoLodWater, RecordFlagKind.PlayerFollowersCannotTravelHere, RecordFlagKind.PublicArea, RecordFlagKind.HandChanged],
                [RecordFlagKind.ShowSky, RecordFlagKind.UseSkyLighting, RecordFlagKind.DistantLodOnly, RecordFlagKind.HasWater, RecordFlagKind.SunlightShadows, RecordFlagKind.CantTravelFromHere]),
        ]);
    }

    private static string? SkyrimTag(string field) => field switch
    {
        "AcousticSpace" => "C.Acoustic",
        "SkyAndWeatherFromRegion" or "ShowSky" => "C.Climate",
        "EncounterZone" => "C.Encounter",
        "ImageSpace" => "C.ImageSpace",
        "Lighting" or "LightingTemplate" => "C.Light",
        "Location" => "C.Location",
        "CantTravelFromHere" or "NoLodWater" or "HandChanged" => "C.MiscFlags",
        "Music" => "C.Music",
        "PublicArea" => "C.Owner",
        "Regions" => "C.Regions",
        "UseSkyLighting" => "C.SkyLighting",
        "Water" or "WaterHeight" or "HasWater" => "C.Water",
        _ => null,
    };

    private static IEnumerable<RegressionField> Shared(Func<IMajorRecordGetter, bool> interior) =>
    [
        new(new CopiedField("EditorID"), KeepsBlank: false),
        new(new CopiedField("Location"), KeepsBlank: true) { Edit = RecordLink.Location },
        new(new CopiedField("Music"), KeepsBlank: true) { Edit = RecordLink.Music },
        new(new CopiedField("AcousticSpace"), KeepsBlank: true) { Edit = RecordLink.AcousticSpace },
        new(new CopiedField("ImageSpace"), KeepsBlank: true) { Edit = RecordLink.ImageSpace },
        new(new CopiedField("Water"), KeepsBlank: true),
        new(new CopiedField("WaterHeight"), KeepsBlank: true) { Edit = RecordField.WaterHeight },
        new(new CopiedField("EncounterZone"), KeepsBlank: true) { Edit = RecordLink.EncounterZone },
        new(new CopiedField("Lighting"), KeepsBlank: false, interior),
        new(new CopiedField("LightingTemplate"), KeepsBlank: true, interior) { Edit = RecordLink.LightingTemplate },
        new(new CopiedField("SkyAndWeatherFromRegion"), KeepsBlank: true, interior) { Edit = RecordLink.SkyRegion },
        new(new CopiedField("MaxHeightData"), KeepsBlank: false, c => !interior(c)),
        new UnionField(new CopiedField("Regions"), c => !interior(c)) { Edit = RecordList.Regions },
    ];

    private static IEnumerable<RegressionField> Flags(GameRelease release, Func<IMajorRecordGetter, bool> interior, RecordFlagKind[] any, RecordFlagKind[] inside) =>
    [
        .. any.Select(k => new RegressionField(new CopiedFlag(k.ToString(), true, k, release), KeepsBlank: false) { Edit = k }),
        .. inside.Select(k => new RegressionField(new CopiedFlag(k.ToString(), true, k, release), KeepsBlank: false, interior) { Edit = k }),
    ];
}
