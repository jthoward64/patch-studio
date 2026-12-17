// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;
using PatchStudio.Patchers.Kit;
using BodyPart = PatchStudio.Contract.MeshShape.BodyPart;

namespace PatchStudio.Patchers.Vanilla;

/// <summary>Which Skyrim armors Survival Mode should count as warm or cold, going by the ones the game itself marks.</summary>
internal static partial class Warmth
{
    public const string Warm = "Survival_ArmorWarm";
    public const string Cold = "Survival_ArmorCold";

    private const BipedObjectFlag Worn = BipedObjectFlag.Body | BipedObjectFlag.Hands | BipedObjectFlag.Feet | BipedObjectFlag.Head | BipedObjectFlag.Hair;

    // the share of the arms covered under which a body armor is cold
    private const double BareArms = 0.2;

    // under this share of the body covered an armor is no clothing, such as an effect
    private const double SomeCloth = 0.01;

    private static readonly string[] WarmMaterials =
    [
        "ArmorMaterialBearStormcloak", "ArmorMaterialDaedric", "ArmorMaterialDragonplate", "ArmorMaterialDragonscale", "ArmorMaterialGlass",
        "ArmorMaterialOrcish", "DLC2ArmorMaterialNordicHeavy", "DLC2ArmorMaterialStalhrimHeavy", "DLC2ArmorMaterialStalhrimLight",
    ];

    private static readonly RecordTest BodyArmorNotWarm = new(Strings.ReasonBodyArmor, r =>
        r.Name is { Length: > 0 } && Slots(r).HasFlag(BipedObjectFlag.Body) && r.Record is IArmorGetter armor && !armor.MajorFlags.HasFlag(Armor.MajorFlag.NonPlayable) && WarmBy(r) is null);

    private static readonly CoverageMeanShare Arms = new(Strings.RegionArms,
    [
        new(Strings.RegionArms, BodyChecks.Skin(new SkinArea(BodyPart.UpperArm))),
        new(Strings.RegionArms, BodyChecks.Skin(new SkinArea(BodyPart.Forearm))),
    ]);

    /// <summary>A body armor leaving the arms bare is cold.</summary>
    public static IReadOnlyList<MeshShapeRule> ColdRules { get; } =
        [.. new[] { MaleFemaleGender.Female, MaleFemaleGender.Male }.Select(sex => new MeshShapeRule(Cold, sex, [Terms.Under(Arms, BareArms), Terms.Covered(Regions.Body, BodyChecks.Body, SomeCloth)], BodyArmorNotWarm))];

    /// <summary>Why an armor is warm, by its material or a hood; null when neither says so.</summary>
    public static string? WarmBy(IRecordContext record)
    {
        var slots = Slots(record);
        if ((slots & Worn) == 0)
        {
            return null;
        }
        if (WarmMaterials.FirstOrDefault(record.HasKeyword) is { } material)
        {
            return Strings.FormatReasonWarmMaterial(DisplayNames.FromEditorId(material[(material.IndexOf("Material", StringComparison.Ordinal) + "Material".Length)..]));
        }
        return slots.HasFlag(BipedObjectFlag.Body) && (record.HasKeyword("Survival_BodyAndHead") || (record.Name is { } name && Hooded().IsMatch(name))) ? Strings.ReasonHooded : null;
    }

    private static BipedObjectFlag Slots(IRecordContext record) => (BipedObjectFlag)BipedSlotFlags.Of(record.BipedSlots ?? new HashSet<int>());

    [GeneratedRegex(@"\bhooded\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Hooded();
}
