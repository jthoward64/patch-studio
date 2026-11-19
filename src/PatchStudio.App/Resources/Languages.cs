// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Resources;

/// <param name="Culture">The culture's name, or <see langword="null"/> for the system's.</param>
/// <param name="Name">What the picker shows, in that language itself.</param>
internal sealed record LanguageChoice(string? Culture, string Name);

/// <summary>The languages the app's text is worded in.</summary>
internal static class Languages
{
    public static IReadOnlyList<LanguageChoice> All =>
    [
        new(null, Strings.LanguageSystem),
        new("en", "English"),
        new("es", "Español"),
        new("fr", "Français"),
        new("de", "Deutsch"),
        new("ru", "Русский"),
        new("ja", "日本語"),
        new("zh-Hans", "简体中文"),
        new("zh-Hant", "繁體中文"),
    ];

    /// <summary>Words text, and writes and reads numbers, in <paramref name="culture"/> from here on, patchers included; the system's culture when <see langword="null"/>.</summary>
    public static void Apply(string? culture)
    {
        if (culture is null)
        {
            return;
        }

        var info = CultureInfo.GetCultureInfo(culture);
        CultureInfo.DefaultThreadCurrentUICulture = info;
        CultureInfo.CurrentUICulture = info;
        CultureInfo.DefaultThreadCurrentCulture = info;
        CultureInfo.CurrentCulture = info;
    }
}
