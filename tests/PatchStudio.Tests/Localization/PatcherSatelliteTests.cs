// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core.Patchers;
using Shouldly;

namespace PatchStudio.Tests.Localization;

public sealed class PatcherSatelliteTests
{
    private static string NameUnder(string culture)
    {
        var saved = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(culture);
        try
        {
            return PatcherLoader.LoadAll(Path.Combine(AppContext.BaseDirectory, "patchers"))
                .Loaded.Single(l => l.Patcher.Manifest.Id == "packs").Patcher.Manifest.Name;
        }
        finally
        {
            CultureInfo.CurrentUICulture = saved;
        }
    }

    [Fact]
    public void LoadedPatcherWordsItsTextInTheUiCulture()
    {
        NameUnder("fr").ShouldBe("Packs de mots-clés");
        NameUnder("en").ShouldNotBe("Packs de mots-clés");
    }
}
