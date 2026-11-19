// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Patchers.Kid;

/// <summary>A filter entry naming a model, as <c>RE::SanitizePath</c> rewrites it (include/RE.h:5-16).</summary>
internal static partial class KidModelPath
{
    /// <summary>The entry lowered, slashes run together into one backslash, a leading backslash dropped and every part up to a <c>meshes\</c> cut.</summary>
    public static string Sanitize(string entry)
    {
        var path = Slashes().Replace(AsciiText.Lower(entry), "\\");
        path = LeadingSlashes().Replace(path, "");
        return Meshes().Replace(path, "");
    }

    [GeneratedRegex(@"/+|\\+")]
    private static partial Regex Slashes();

    [GeneratedRegex(@"^\\+")]
    private static partial Regex LeadingSlashes();

    [GeneratedRegex(@".*?[^\s]meshes\\|^meshes\\", RegexOptions.IgnoreCase)]
    private static partial Regex Meshes();
}
