// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.RegularExpressions;
using PatchStudio.Core.Projects;

namespace PatchStudio.BodySlide;

/// <summary>Whether an outfit is one with physics, as its name tells, else its file's.</summary>
internal static partial class OutfitPhysics
{
    /// <returns>Null when neither says.</returns>
    public static bool? Of(OutfitId outfit) => Said(outfit.Name) ?? Said(Path.GetFileName(outfit.File));

    private static bool? Said(string name)
    {
        var words = Separators().Replace(name, " ");
        return Without().IsMatch(words) ? false : With().IsMatch(words) ? true : null;
    }

    [GeneratedRegex("[^a-zA-Z0-9]+")]
    private static partial Regex Separators();

    [GeneratedRegex(@"\b(no|non|without) ?(hdt|smp|cbpc|physics|phys|phy)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Without();

    [GeneratedRegex(@"\b(hdt|smp|cbpc|physics|phys|phy)\b|\bhdt ?smp", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex With();
}
