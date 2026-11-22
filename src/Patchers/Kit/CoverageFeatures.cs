// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text.RegularExpressions;
using PatchStudio.Contract;
using PatchStudio.Contract.Coverage;

namespace PatchStudio.Patchers.Kit;

/// <summary>
/// What a learned model reads of an armor, each by a name that stays put as rules change: raw readings of the skin round
/// the body, the body slots it fills, the words of its names, and the keywords the rules suggest for it.
/// </summary>
public static partial class CoverageFeatures
{
    private static readonly SkinFacing[] Facings = [SkinFacing.Front, SkinFacing.Back, SkinFacing.Out, SkinFacing.In];
    private static readonly (float From, float To)[] Thirds = [(0, 0.34f), (0.33f, 0.67f), (0.66f, 1)];

    // cloth standing far enough off the skin to hang
    private static readonly ClothFilter Hanging = new(ClothOpacity.Any, MinGap: 1.5);

    /// <summary>Each raw reading by its name: per body part, facing and third down the part, how much opaque, visible and hanging cloth covers it, how far off the skin, how solid and how see-through.</summary>
    public static IReadOnlyList<(string Name, CoverageMeasure Measure)> Raw { get; } =
    [
        .. from part in Enum.GetValues<BodyPart>()
           from facing in Facings
           from third in Thirds
           let area = string.Create(CultureInfo.InvariantCulture, $"{part}.{facing}.{third.From:0.##}")
           let check = BodyChecks.Skin(new SkinArea(part, facing, BodySide.Both, third.From, third.To))
           from reading in Readings(area, check)
           select reading,
    ];

    private static readonly HashSet<string> RawNames = [.. Raw.Select(r => r.Name)];

    private static (string, CoverageMeasure)[] Readings(string area, CoverageCheck check) =>
    [
        ($"{area}.op", new CoverageShare(area, check, ClothFilter.Opaque)),
        ($"{area}.vis", new CoverageShare(area, check, ClothFilter.Visible)),
        ($"{area}.hang", new CoverageShare(area, check, Hanging)),
        ($"{area}.gap", new CoverageGap(area, check)),
        ($"{area}.solid", new CoverageSolid(area, check)),
        ($"{area}.sheer", new CoverageTransparency(area, check)),
    ];

    /// <summary>An armor's features: the raw readings it has, and each slot, word and suggested keyword it has as 1.</summary>
    /// <param name="record">The armor.</param>
    /// <param name="value">A raw reading's value; null where its skin is not reached.</param>
    /// <param name="suggested">The keywords the rules suggest for the wearer.</param>
    public static Dictionary<string, double> Of(IRecordContext record, Func<CoverageMeasure, double?> value, IEnumerable<string> suggested)
    {
        Dictionary<string, double> features = [with(StringComparer.Ordinal)];
        foreach (var (name, measure) in Raw)
        {
            if (value(measure) is { } v)
            {
                features[name] = v;
            }
        }
        foreach (var slot in record.BipedSlots ?? new HashSet<int>())
        {
            features[string.Create(CultureInfo.InvariantCulture, $"slot{slot}")] = 1;
        }
        foreach (var word in Words(record.EditorId, record.Name))
        {
            features[$"word:{word}"] = 1;
        }
        foreach (var keyword in suggested)
        {
            features[$"rule:{keyword}"] = 1;
        }
        return features;
    }

    /// <summary>The value a model reads for a feature an armor lacks: missing for a raw reading, 0 for a slot, word or keyword it does not have.</summary>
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
