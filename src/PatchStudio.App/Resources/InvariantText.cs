// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections;
using System.Collections.Concurrent;
using System.Globalization;

namespace PatchStudio.Resources;

/// <summary>The English a translated string was made from, so typed values can name things in either.</summary>
internal static class InvariantText
{
    private static readonly ConcurrentDictionary<CultureInfo, IReadOnlyDictionary<string, string>> ByCulture = new();

    /// <returns>The English text the shown text translates; null when no string reads so, or it reads the same in English.</returns>
    public static string? Of(string text) => ByCulture.GetOrAdd(Strings.Culture ?? CultureInfo.CurrentUICulture, Read).GetValueOrDefault(text);

    private static IReadOnlyDictionary<string, string> Read(CultureInfo culture)
    {
        var english = Strings.ResourceManager.GetResourceSet(CultureInfo.InvariantCulture, createIfNotExists: true, tryParents: true);
        var map = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (DictionaryEntry entry in english!)
        {
            if (entry is { Key: string key, Value: string invariant } && Strings.ResourceManager.GetString(key, culture) is { } shown && shown != invariant)
            {
                map.TryAdd(shown, invariant);
            }
        }
        return map;
    }
}
