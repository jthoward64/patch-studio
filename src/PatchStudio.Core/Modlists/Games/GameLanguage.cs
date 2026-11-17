// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Meta;
using Mutagen.Bethesda.Strings;

namespace PatchStudio.Core.Modlists.Games;

/// <summary>The language the game plays in: <c>[General] sLanguage</c>, in the game's own spelling.</summary>
public static class GameLanguage
{
    /// <summary>The language as the INIs name it, as SKSE appends it to translation file names; <c>ENGLISH</c> when they name none.</summary>
    public static string Name(DataSource source) => Configured(source) is { Length: > 0 } name ? name : "ENGLISH";

    /// <returns>The configured language, or English when the INIs set none the game knows.</returns>
    public static Language Of(DataSource source)
    {
        var configured = Configured(source);
        return configured is not null
            && GameConstants.Get(source.Release).StringsLanguageFormat is { } format
            && StringsUtility.TryGetLanguage(format, configured, out var language)
                ? language
                : Language.English;
    }

    private static string? Configured(DataSource source) => BethesdaIni.Load(source.IniFiles).Get("General/sLanguage")?.Trim();
}
