// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;

namespace PatchStudio.Patchers.SkyPatcher;

internal static class SkyPatcherText
{
    [SuppressMessage("Globalization", "CA1308", Justification = "SkyPatcher lowercases both sides of its contains filters")]
    public static string Lower(string text) => text.ToLowerInvariant();
}
