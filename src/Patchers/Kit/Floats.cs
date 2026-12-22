// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Patchers.Kit;

/// <summary>Values a game or framework holds as floats.</summary>
public static class Floats
{
    /// <summary>The float as the shortest number that reads back as it, so 0.9f is 0.9.</summary>
    public static double Shortest(float value) => double.Parse(value.ToString("R", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
}
