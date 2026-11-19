// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class GamePatcherTests
{
    [Fact]
    public void OpensForItsGamesAndSaysWhichThoseAreForAnyOther()
    {
        var patcher = new SkyrimOnly();

        patcher.Manifest.ShouldBe(new PatcherManifest("only", "Only", new Version(1, 0), HostContract.Version));
        patcher.Open(new TestModlist(GameRelease.SkyrimSE), NullLogger.Instance).Session.ShouldNotBeNull();
        var other = patcher.Open(new TestModlist(GameRelease.Fallout4), NullLogger.Instance);
        other.Session.ShouldBeNull();
        other.Reason.ShouldBe(Openings.OnlyFor(GameCategory.Skyrim).Reason);
        patcher.Opened.ShouldBe(1);
    }

    [Fact]
    public void NamesTheModsAModlistLacksInTheOrderGiven()
    {
        Openings.Missing(("SkyUI", false), ("Wheeler", true), ("Inventory Injector", false)).ShouldBe(["SkyUI", "Inventory Injector"]);
        Openings.Missing(("SkyUI", true)).ShouldBeEmpty();
    }

    private sealed class SkyrimOnly() : GamePatcher("only", "Only", GameCategory.Skyrim)
    {
        public int Opened { get; private set; }

        protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
        {
            Opened++;
            return PatcherOpening.Opened(new PatcherSession([]));
        }
    }
}
