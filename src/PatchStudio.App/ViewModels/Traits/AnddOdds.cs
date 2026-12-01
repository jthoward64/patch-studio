// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Traits;

/// <summary>Advanced Nudity Detection's default odds of a piece showing what is under it, by Outfit answer (docs/third-party/andd-v4-guide.txt).</summary>
internal static class AnddOdds
{
    private static readonly Dictionary<string, (int Normal, int Transparent)> Risks = new(StringComparer.Ordinal)
    {
        ["low"] = (20, 55),
        ["medium"] = (35, 65),
        ["high"] = (50, 75),
        ["extreme"] = (65, 85),
        ["ultra"] = (80, 95),
    };

    private static readonly Dictionary<string, int> Grades = new(StringComparer.Ordinal) { ["low"] = 30, ["medium"] = 50, ["high"] = 70 };

    private static readonly Dictionary<string, int> CStrings = new(StringComparer.Ordinal) { ["opaque"] = 60, ["low"] = 70, ["medium"] = 80, ["high"] = 90 };

    private static readonly HashSet<string> RiskFacts = new(["chestFlashRisk", "pelvicFlashRisk", "assFlashRisk"], StringComparer.Ordinal);

    private static readonly HashSet<string> GradeFacts = new(["topSheer", "braSheer", "bottomSheer", "skirtSheer", "pantiesSheer"], StringComparer.Ordinal);

    /// <returns>The odds as lines; null where it has none.</returns>
    /// <param name="fact">The fact's ID.</param>
    /// <param name="state">The answer.</param>
    /// <param name="answers">The answers so far, by fact ID.</param>
    public static string? Of(string fact, string state, IReadOnlyDictionary<string, string> answers)
    {
        if (RiskFacts.Contains(fact))
        {
            return Risks.TryGetValue(state, out var risk)
                ? $"{Formats.Format(Formats.OutfitOddsNormal, Percent(risk.Normal))}\n{Formats.Format(Formats.OutfitOddsTransparent, Percent(risk.Transparent))}"
                : null;
        }
        if (fact == "pantiesSheer" && answers.GetValueOrDefault("panties") == "cString")
        {
            return CStrings.TryGetValue(state, out var odds) ? Formats.Format(Formats.OutfitOddsNothingWorn, Percent(odds)) : null;
        }
        // a short skirt is curtains, its odds its flash risk's
        if (fact == "skirtSheer" && answers.GetValueOrDefault("skirt") is "short" or "mini" or "micro")
        {
            return null;
        }
        return GradeFacts.Contains(fact) && Grades.TryGetValue(state, out var grade) ? Formats.Format(Formats.OutfitOddsShows, Percent(grade)) : null;
    }

    private static string Percent(int odds) => (odds / 100.0).ToString("P0", CultureInfo.CurrentCulture);
}
