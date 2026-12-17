// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.MeshShape;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// What a learned model reads of an armor, each by a name that stays put: statistics of the cloth over the skin round the
/// body, at its landmarks and hanging below the pelvis, the body slots it fills, the garment words of its
/// names, and the game. No keywords: a mod may put the game's own on every armor.
/// </summary>
public static partial class MeshShapeFeatures
{
    private static readonly SkinFacing[] Facings = [SkinFacing.Front, SkinFacing.Back, SkinFacing.Out, SkinFacing.In];
    private static readonly (float From, float To)[] Thirds = [(0, 0.34f), (0.33f, 0.67f), (0.66f, 1)];
    private static readonly BodyPart[] Central = [BodyPart.Neck, BodyPart.Chest, BodyPart.Belly, BodyPart.Pelvis, BodyPart.Groin];
    private static readonly ClothStatistic[] Hems = [ClothStatistic.Visible, ClothStatistic.Swinging, ClothStatistic.Hanging];

    private static readonly IReadOnlyList<(string Name, SkinArea Area)> Areas =
    [
        .. from part in Enum.GetValues<BodyPart>()
           from facing in Facings
           from side in Central.Contains(part) ? [BodySide.Left, BodySide.Right, BodySide.Middle] : new[] { BodySide.Left, BodySide.Right }
           from third in Thirds
           select (string.Create(CultureInfo.InvariantCulture, $"{part}.{facing}.{side}.{third.From:0.##}"), new SkinArea(part, facing, side, third.From, third.To)),
        .. from part in Enum.GetValues<BodyPart>()
           from facing in new[] { SkinFacing.Up, SkinFacing.Down }
           select ($"{part}.{facing}", new SkinArea(part, facing)),
        .. from side in new[] { BodySide.Left, BodySide.Right }
           from landmark in Landmarks(side)
           select ($"{landmark.Name}.{side}", landmark.Area),
        ("Navel", new SkinArea(BodyPart.Belly, SkinFacing.Front, BodySide.Middle, 0.3f, 0.7f)),
        ("Cleavage", new SkinArea(BodyPart.Chest, SkinFacing.Front, BodySide.Middle, 0.5f, 1)),
        ("Crotch", new SkinArea(BodyPart.Groin, SkinFacing.Any, BodySide.Middle)),
        ("ButtCrease", new SkinArea(BodyPart.Butt, SkinFacing.Back | SkinFacing.In | SkinFacing.Down, BodySide.Middle, 0.5f, 1)),
        ("Waist", new SkinArea(BodyPart.Pelvis, SkinFacing.Front | SkinFacing.Back | SkinFacing.Out, From: 0, To: 0.3f)),
    ];

    private static IEnumerable<(string Name, SkinArea Area)> Landmarks(BodySide side) =>
    [
        ("Nipple", new SkinArea(BodyPart.Breast, SkinFacing.Front, side, Tip: 0.15f)),
        ("Areola", new SkinArea(BodyPart.Breast, SkinFacing.Front, side, Tip: 0.35f)),
        ("UnderBreast", new SkinArea(BodyPart.Breast, SkinFacing.Down, side)),
        ("InnerBreast", new SkinArea(BodyPart.Breast, SkinFacing.In, side)),
        ("ThighTop", new SkinArea(BodyPart.Thigh, SkinFacing.Any, side, 0, 0.15f)),
    ];

    /// <summary>Each cloth reading by its name.</summary>
    public static IReadOnlyList<(string Name, MeshShapeMeasure Measure)> Raw { get; } =
    [
        .. from area in Areas
           let check = BodyChecks.Skin(area.Area)
           from statistic in Enum.GetValues<ClothStatistic>()
           select ($"{area.Name}.{statistic}", (MeshShapeMeasure)new CoverageStatistic(area.Name, check, statistic)),
        .. from look in new[] { ("Front", 0f), ("Left", 90f), ("Rear", 180f), ("Right", 270f) }
           from step in BodyChecks.UnderCurtain(look.Item1, look.Item2, ClothFilter.Visible).Steps
           from statistic in Hems
           select (string.Create(CultureInfo.InvariantCulture, $"Under.{look.Item1}.{step.At:0.##}.{statistic}"), (MeshShapeMeasure)new CoverageStatistic(look.Item1, step.Check, statistic)),
    ];

    private static readonly HashSet<string> RawNames = [.. Raw.Select(r => r.Name)];

    // words naming a garment, its cut or its cloth
    private static readonly HashSet<string> Garments =
    [
        "BIKINI", "THONG", "STRING", "GSTRING", "PANTY", "PANTIES", "PANTIE", "BRA", "BRASSIERE", "LINGERIE", "LOINCLOTH", "LOIN",
        "SKIRT", "MINISKIRT", "MINI", "MICRO", "DRESS", "GOWN", "ROBE", "ROBES", "PANTS", "TROUSERS", "SHORTS", "HOTPANTS",
        "LEGGINGS", "STOCKINGS", "TIGHTS", "PANTYHOSE", "CORSET", "TOP", "TUBE", "CROP", "TANK", "HALTER", "PASTIES", "HARNESS",
        "STRAPS", "STRAP", "BODYSUIT", "CATSUIT", "LEOTARD", "SUIT", "SWIMSUIT", "CAPE", "CLOAK", "TABARD", "TASSET", "TASSETS",
        "CURTAIN", "SASH", "APRON", "BELT", "CUIRASS", "ARMOR", "ARMOUR", "BREASTPLATE", "CHESTPLATE", "PLATE", "MAIL", "SHIRT",
        "BLOUSE", "JACKET", "COAT", "VEST", "TUNIC", "SLEEVES", "SLEEVE", "SLEEVELESS", "GLOVES", "BOOTS", "HEELS", "SHOES",
        "SANDALS", "HELMET", "HOOD", "MASK", "NAKED", "NUDE", "SHEER", "TRANSPARENT", "LACE", "FISHNET", "MESH", "TIGHT", "LATEX",
        "RUBBER", "LEATHER", "FUR", "SILK", "KIMONO", "MAID", "NIGHTGOWN", "CHEMISE", "NEGLIGEE", "BABYDOLL", "SWIM", "BATHING",
        "UNDERWEAR", "UNDIES", "BRIEFS", "CLOTH", "CLOTHES", "OUTFIT", "SLIT", "OPEN", "TOPLESS", "BOTTOMLESS", "BACKLESS",
        "LEWD", "SLUTTY", "SEXY", "SKIMPY", "REVEALING", "XXTRA", "XTRA", "NSFW", "LONG", "SHORT", "FULL", "HALF",
    ];

    /// <summary>An armor's features: the cloth readings it has, and each slot, garment word and the game as 1.</summary>
    /// <param name="record">The armor.</param>
    /// <param name="value">A cloth reading's value; null where its skin is not reached.</param>
    /// <param name="modlist">Which game it is; without it the game is not read.</param>
    public static Dictionary<string, double> Of(IRecordContext record, Func<MeshShapeMeasure, double?> value, IModlistContext? modlist)
    {
        Dictionary<string, double> features = [with(StringComparer.Ordinal)];
        foreach (var (name, measure) in Raw)
        {
            if (value(measure) is { } v)
            {
                features[name] = v;
            }
        }
        foreach (var (name, _) in About(record, modlist))
        {
            features[name] = 1;
        }
        return features;
    }

    /// <summary>What a model reads of an armor besides its cloth: each slot, garment word and the game, as 1.</summary>
    /// <param name="record">The armor.</param>
    /// <param name="modlist">Which game it is; without it the game is not read.</param>
    public static Dictionary<string, double> About(IRecordContext record, IModlistContext? modlist)
    {
        Dictionary<string, double> features = [with(StringComparer.Ordinal)];
        foreach (var slot in record.BipedSlots ?? new HashSet<int>())
        {
            features[string.Create(CultureInfo.InvariantCulture, $"slot{slot}")] = 1;
        }
        foreach (var word in Words(record.EditorId, record.Name).Where(Garments.Contains))
        {
            features[$"word:{word}"] = 1;
        }
        if (modlist is not null)
        {
            features[$"game:{modlist.Release.ToCategory()}"] = 1;
        }
        return features;
    }

    /// <summary>The value a model reads for a feature an armor lacks: missing for a cloth reading, 0 for anything else.</summary>
    /// <param name="name">The feature's name.</param>
    public static double Absent(string name) => RawNames.Contains(name) ? double.NaN : 0;

    /// <summary>The words of an armor's editor ID and name: split where a lower case letter meets an upper case one and at anything not a letter, upper-cased, three letters or more.</summary>
    /// <param name="editorId">The editor ID.</param>
    /// <param name="name">The in-game name.</param>
    public static IReadOnlySet<string> Words(string? editorId, string? name) =>
        Letters().Split(CamelCase().Replace($"{editorId} {name}", "$1 $2").ToUpperInvariant()).Where(w => w.Length > 2).ToHashSet(StringComparer.Ordinal);

    [GeneratedRegex("([a-z])([A-Z])")]
    private static partial Regex CamelCase();

    [GeneratedRegex("[^A-Z]+")]
    private static partial Regex Letters();
}
