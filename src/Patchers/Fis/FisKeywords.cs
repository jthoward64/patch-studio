// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.Fis;

/// <summary>The keywords that give an item its FIS tag through its instance naming rule, one per tag and slot.</summary>
internal static partial class FisKeywords
{
    private const string First = "FIS_Tag_";
    private const string Second = "FIS_Tag2_";

    public static string For(string tag, bool second) => (second ? Second : First) + Unsafe().Replace(tag, "_");

    public static bool IsSlot(string editorId, bool second) => editorId.StartsWith(second ? Second : First, StringComparison.Ordinal);

    [GeneratedRegex("[^A-Za-z0-9_]")]
    private static partial Regex Unsafe();
}
