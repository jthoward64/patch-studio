// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Resources;
using Shouldly;

namespace PatchStudio.Tests.Localization;

// the process's default cultures change here, which every other thread words its text and numbers by
[CollectionDefinition("Culture", DisableParallelization = true)]
[Collection("Culture")]
public sealed class LanguagesTests
{
    [Fact]
    public void AppliedLanguageWordsTheAppsTextAndTheSystemsLeavesItAlone()
    {
        var saved = Saved();
        try
        {
            Languages.Apply(null);
            Saved().ShouldBe(saved);

            Languages.Apply("fr");
            Strings.SettingsLanguage.ShouldBe("Langue");
            Languages.Apply("zh-Hant");
            Strings.SettingsLanguage.ShouldBe("語言");
            Languages.Apply("en");
            Strings.SettingsLanguage.ShouldBe("Language");
        }
        finally
        {
            Restore(saved);
        }
    }

    [Fact]
    public void AppliedLanguageWritesAndReadsNumbersAsItDoesHereAndOnThreadsStartedAfter()
    {
        var saved = Saved();
        try
        {
            Languages.Apply("de");

            RecordLabels.Number(1.5).ShouldBe("1,5");
            NumberText.Read("1,5").ShouldBe(1.5);
            CultureInfo.DefaultThreadCurrentCulture.ShouldBe(CultureInfo.GetCultureInfo("de"));
            Languages.Apply("en");
            RecordLabels.Number(1.5).ShouldBe("1.5");
        }
        finally
        {
            Restore(saved);
        }
    }

    private static (CultureInfo Ui, CultureInfo? DefaultUi, CultureInfo Culture, CultureInfo? DefaultCulture) Saved() =>
        (CultureInfo.CurrentUICulture, CultureInfo.DefaultThreadCurrentUICulture, CultureInfo.CurrentCulture, CultureInfo.DefaultThreadCurrentCulture);

    private static void Restore((CultureInfo Ui, CultureInfo? DefaultUi, CultureInfo Culture, CultureInfo? DefaultCulture) saved) =>
        (CultureInfo.CurrentUICulture, CultureInfo.DefaultThreadCurrentUICulture, CultureInfo.CurrentCulture, CultureInfo.DefaultThreadCurrentCulture) =
        (saved.Ui, saved.DefaultUi, saved.Culture, saved.DefaultCulture);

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
