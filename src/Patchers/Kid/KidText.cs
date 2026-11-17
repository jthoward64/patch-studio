// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics.CodeAnalysis;

namespace PatchStudio.Patchers.Kid;

internal static class KidText
{
    [SuppressMessage("Globalization", "CA1308", Justification = "KID lowercases; its keyword editor ID quirk depends on lower case")]
    public static string Lower(string text) => text.ToLowerInvariant();
}
