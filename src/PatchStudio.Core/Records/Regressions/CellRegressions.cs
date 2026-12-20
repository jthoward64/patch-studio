// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract.Edits;
using F = Mutagen.Bethesda.Fallout4;
using S = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Records.Regressions;

/// <summary>The cell fields a winning override should not put back, after PJM's previs checker (FO4Check_PreVisbines.pas V4.9i, lines 941-1010).</summary>
internal static class CellRegressions
{
    private const uint PartialForm = 0x4000;

    public static RegressionKind Skyrim(GameRelease release)
    {
        static bool Interior(IMajorRecordGetter cell) => ((S.ICellGetter)cell).Flags.HasFlag(S.Cell.Flag.IsInteriorCell);
        return new("Cell", typeof(S.Cell), typeof(S.ICellGetter), _ => false,
        [
            .. Shared(Interior),
            .. Flags(release, Interior, [RecordFlagKind.NoLodWater, RecordFlagKind.PublicArea, RecordFlagKind.HandChanged],
                [RecordFlagKind.ShowSky, RecordFlagKind.UseSkyLighting, RecordFlagKind.HasWater, RecordFlagKind.CantTravelFromHere]),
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

    private static IEnumerable<RegressionField> Shared(Func<IMajorRecordGetter, bool> interior) =>
    [
        new(new CopiedField("EditorID"), KeepsBlank: false),
        new(new CopiedField("Location"), KeepsBlank: true),
        new(new CopiedField("Music"), KeepsBlank: true),
        new(new CopiedField("AcousticSpace"), KeepsBlank: true),
        new(new CopiedField("ImageSpace"), KeepsBlank: true),
        new(new CopiedField("Water"), KeepsBlank: true),
        new(new CopiedField("WaterHeight"), KeepsBlank: true),
        new(new CopiedField("EncounterZone"), KeepsBlank: true),
        new(new CopiedField("Lighting"), KeepsBlank: false, interior),
        new(new CopiedField("LightingTemplate"), KeepsBlank: true, interior),
        new(new CopiedField("SkyAndWeatherFromRegion"), KeepsBlank: true, interior),
        new(new CopiedField("MaxHeightData"), KeepsBlank: false, c => !interior(c)),
        new UnionField(new CopiedField("Regions"), c => !interior(c)),
    ];

    private static IEnumerable<RegressionField> Flags(GameRelease release, Func<IMajorRecordGetter, bool> interior, RecordFlagKind[] any, RecordFlagKind[] inside) =>
    [
        .. any.Select(k => new RegressionField(new CopiedFlag(k.ToString(), true, k, release), KeepsBlank: false)),
        .. inside.Select(k => new RegressionField(new CopiedFlag(k.ToString(), true, k, release), KeepsBlank: false, interior)),
    ];
}
