// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Health;

/// <summary>The words for a field the host checks for regressions, by Mutagen's name for it; the name itself for one without.</summary>
internal static class FieldLabels
{
    public static string Of(string field) => field switch
    {
        "EditorID" => Strings.FieldEditorId,
        "Location" => Strings.FieldLocation,
        "Music" => Strings.FieldMusic,
        "AcousticSpace" => Strings.FieldAcousticSpace,
        "ImageSpace" => Strings.FieldImageSpace,
        "Water" => Strings.FieldWater,
        "WaterHeight" => Strings.FieldWaterHeight,
        "EncounterZone" => Strings.FieldEncounterZone,
        "Lighting" => Strings.FieldLighting,
        "LightingTemplate" => Strings.FieldLightingTemplate,
        "SkyAndWeatherFromRegion" => Strings.FieldSkyRegion,
        "MaxHeightData" => Strings.FieldMaxHeight,
        "Regions" => Strings.FieldRegions,
        "GodRays" => Strings.FieldGodRays,
        "ExteriorLod" => Strings.FieldExteriorLod,
        "WaterEnvironmentMap" => Strings.FieldWaterEnvironmentMap,
        "NoLodWater" => Strings.FieldNoLodWater,
        "PublicArea" => Strings.FieldPublicArea,
        "HandChanged" => Strings.FieldHandChanged,
        "ShowSky" => Strings.FieldShowSky,
        "UseSkyLighting" => Strings.FieldUseSkyLighting,
        "HasWater" => Strings.FieldHasWater,
        "CantTravelFromHere" => Strings.FieldCantTravelFromHere,
        "PlayerFollowersCannotTravelHere" => Strings.FieldFollowersCannotTravelHere,
        "DistantLodOnly" => Strings.FieldDistantLodOnly,
        "SunlightShadows" => Strings.FieldSunlightShadows,
        _ => field,
    };
}
