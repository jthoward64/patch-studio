// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Tests;
using PatchStudio.Tests.Traits;

namespace PatchStudio.Screenshot.Tests;

/// <summary>The Traits panel for an armor, written as PNGs for looking at headings, sections and spacing.</summary>
public sealed class TraitsScreenshots
{
    public static TheoryData<string> Themes => ["light", "dark"];

    [Theory]
    [MemberData(nameof(Themes))]
    public Task EveryOutfitVocabularyInItsSections(string theme) => Headless.Run(async () =>
    {
        Shots.Folder();
        using var panel = await TraitsWindow.Show(
            [BuiltPatchers.Get("outfit")], SessionOptions.Default with { OffersMissing = true }, width: 640, height: 3200, theme: Shots.Theme(theme)).ConfigureAwait(true);
        await Ui.Until(() => !panel.Traits.Empty, "the Traits for the armor").ConfigureAwait(true);

        Shots.Save(panel.Window, $"traits-outfit-{theme}");
    });
}
