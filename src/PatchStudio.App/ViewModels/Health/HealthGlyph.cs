// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.ViewModels.Health;

internal static class HealthGlyph
{
    public static string Of(HealthLevel level) => level switch
    {
        HealthLevel.Ok => "✓",
        HealthLevel.Info => "ℹ",
        HealthLevel.Warning => "⚠",
        HealthLevel.Problem => "✕",
        _ => throw new ArgumentOutOfRangeException(nameof(level), level, null),
    };
}
