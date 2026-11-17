// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Strings;
using PatchStudio.Core.GameSetup;
using PatchStudio.Core.GameSetup.Games;
using Shouldly;

namespace PatchStudio.Core.Tests.GameSetup.Games;

public sealed class GameLanguageTests
{
    [Fact]
    public void SkyrimUsesFullNamesAndCustomWins()
    {
        using var tree = new TempTree();
        tree.File("game/Skyrim_Default.ini", "[General]\nsLanguage=ENGLISH\n");
        tree.File("inis/SkyrimCustom.ini", "[General]\nsLanguage=GERMAN\n");

        GameLanguage.Of(DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), "plugins.txt", tree.Path("inis"))).ShouldBe(Language.German);
    }

    [Fact]
    public void FalloutUsesIsoCodes()
    {
        using var tree = new TempTree();
        tree.File("game/Fallout4_Default.ini", "[General]\nsLanguage=fr\n");

        GameLanguage.Of(DataSource.FromGameData(GameRelease.Fallout4, tree.Path("game"), "plugins.txt")).ShouldBe(Language.French);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[General]\nsLanguage=KLINGON\n")]
    public void FallsBackToEnglish(string ini)
    {
        using var tree = new TempTree();
        tree.File("game/Skyrim_Default.ini", ini);

        GameLanguage.Of(DataSource.FromGameData(GameRelease.SkyrimSE, tree.Path("game"), "plugins.txt")).ShouldBe(Language.English);
    }
}
