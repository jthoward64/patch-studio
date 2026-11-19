// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Localization;

// the process's default UI culture changes here, which every other thread words its text by
[CollectionDefinition("Culture", DisableParallelization = true)]
[Collection("Culture")]
public sealed class LanguagesTests
{
    [Fact]
    public void AppliedLanguageWordsTheAppsTextAndTheSystemsLeavesItAlone()
    {
        var (ui, defaultUi) = (CultureInfo.CurrentUICulture, CultureInfo.DefaultThreadCurrentUICulture);
        try
        {
            Languages.Apply(null);
            CultureInfo.CurrentUICulture.ShouldBe(ui);

            Languages.Apply("fr");
            Strings.SettingsLanguage.ShouldBe("Langue");
            Languages.Apply("zh-Hant");
            Strings.SettingsLanguage.ShouldBe("語言");
            Languages.Apply("en");
            Strings.SettingsLanguage.ShouldBe("Language");
        }
        finally
        {
            (CultureInfo.CurrentUICulture, CultureInfo.DefaultThreadCurrentUICulture) = (ui, defaultUi);
        }
    }

    [Fact]
    public void EveryChoiceNamesACultureTheAppHasTextFor()
    {
        foreach (var choice in Languages.All.Where(l => l.Culture is not (null or "en")))
        {
            var dir = Path.Combine(AppContext.BaseDirectory, choice.Culture!);
            Directory.Exists(dir).ShouldBeTrue(choice.Culture);
        }
    }
}
