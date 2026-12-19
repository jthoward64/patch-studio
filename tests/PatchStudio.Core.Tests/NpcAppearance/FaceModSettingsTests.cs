// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.NpcAppearance;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.NpcAppearance;

/// <summary>Which fields a face mod gives, ticked on and off.</summary>
public sealed class FaceModSettingsTests
{
    [Fact]
    public void ADefaultFieldTurnedOffAndOnAgainAndAnExtraOneTurnedOnAndOffAgainLeaveTheDefaults()
    {
        var off = FaceModSettings.Default.Taking("Height", byDefault: true, taken: false);
        var extra = off.Taking("Sex", byDefault: false, taken: true);

        (off.Takes("Height", true), extra.Takes("Sex", false), extra.Takes("Weight", true), extra.Takes("Race", false)).ShouldBe((false, true, true, false));
        extra.Removed.ShouldBe(["Height"]);
        extra.Added.ShouldBe(["Sex"]);
        extra.Taking("Height", true, true).Taking("Sex", false, false).ShouldBe(FaceModSettings.Default);
    }

    [Fact]
    public void EachGamesFieldsListTheDefaultsFirst() =>
        FaceFields.Of(GameRelease.SkyrimSE).Select(f => f.ByDefault).SkipWhile(d => d).ShouldAllBe(d => !d);
}
