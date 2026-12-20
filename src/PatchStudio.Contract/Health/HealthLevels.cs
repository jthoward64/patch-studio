// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Health;

/// <summary>What a health level means for the user's attention.</summary>
public static class HealthLevels
{
    /// <summary>Whether the level raises an alert: worth a look or worse.</summary>
    /// <param name="level">The level.</param>
    public static bool Alerts(this HealthLevel level) => level >= HealthLevel.Warning;
}
