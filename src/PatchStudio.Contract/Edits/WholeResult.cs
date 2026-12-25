// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>How a framework keeps what it computes for a field the game holds as a whole number.</summary>
/// <param name="Rounding">Which way a fraction goes.</param>
/// <param name="Min">The lowest number kept.</param>
/// <param name="Max">The highest number kept.</param>
/// <param name="Rejects">Whether a result out of range leaves the field as it was, rather than being held to the range.</param>
/// <param name="Snaps">Whether a product a rounding error away from a whole number counts as that number.</param>
/// <param name="PerOne">How many the game counts for each 1 of the field, such as 100 for a Skyrim armor's rating.</param>
public sealed record WholeResult(MidpointRounding Rounding, double Min, double Max, bool Rejects = false, bool Snaps = false, double PerOne = 1)
{
    private const double SnapTolerance = 1e-9;

    /// <returns>Null when the result is rejected.</returns>
    internal double? Of(double held, double factor, double amount)
    {
        var result = (Math.Round(held * PerOne) * factor) + (amount * PerOne);
        if (Snaps && Math.Round(result, MidpointRounding.AwayFromZero) is var whole && Math.Abs(result - whole) <= SnapTolerance * Math.Max(1, Math.Abs(result)))
        {
            result = whole;
        }
        if (Rejects && !(result >= Min && result <= Max))
        {
            return null;
        }
        return double.IsNaN(result) ? 0 : Math.Round(Math.Clamp(result, Min, Max), Rounding) / PerOne;
    }
}
