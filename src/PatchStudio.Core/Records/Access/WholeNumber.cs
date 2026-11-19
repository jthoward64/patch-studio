// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;

namespace PatchStudio.Core.Records.Access;

/// <summary>How a value is stored in a field that holds a whole number.</summary>
internal static class WholeNumber
{
    /// <summary>The value rounded to the nearest whole number, halves away from zero, and held to the type's range; zero for not a number.</summary>
    public static T Of<T>(double value)
        where T : IBinaryInteger<T> => T.CreateSaturating(Math.Round(value, MidpointRounding.AwayFromZero));
}
