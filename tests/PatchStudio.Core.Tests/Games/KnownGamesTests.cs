// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Games;
using PatchStudio.Core.Records;
using Shouldly;
using Fallout4 = Mutagen.Bethesda.Fallout4;
using Skyrim = Mutagen.Bethesda.Skyrim;

namespace PatchStudio.Core.Tests.Games;

public sealed class KnownGamesTests
{
    private static readonly FormKey Key = new(ModKey.FromFileName("Base.esm"), 0x800);

    [Fact]
    public void AGameIsFoundFromItsReleaseAndFromItsRecordsAndAnotherIsRefused()
    {
        KnownGames.Of(new Skyrim.Armor(Key, Skyrim.SkyrimRelease.SkyrimSE)).ShouldBeSameAs(KnownGames.For(GameRelease.SkyrimSE));
        KnownGames.Of(new Fallout4.Armor(Key, Fallout4.Fallout4Release.Fallout4)).ShouldBeSameAs(KnownGames.For(GameRelease.Fallout4));
        KnownGames.For(GameRelease.SkyrimVR).ShouldBeSameAs(KnownGames.For(GameRelease.SkyrimSE));
        Should.Throw<NotSupportedException>(() => KnownGames.For(GameRelease.Oblivion));
    }

    [Fact]
    public void ARecordsGameIsFoundWithoutAllocatingOnceItsTypeWasSeen()
    {
        var armor = new Fallout4.Armor(Key, Fallout4.Fallout4Release.Fallout4);
        KnownGames.Of(armor);
        var before = GC.GetAllocatedBytesForCurrentThread();

        for (var i = 0; i < 1000; i++)
        {
            KnownGames.Of(armor);
        }

        (GC.GetAllocatedBytesForCurrentThread() - before).ShouldBe(0);
    }

    [Fact]
    public void OnlySkyrimRecordsAreFollowedToTheirEffects()
    {
        var effects = new EffectKeywords(_ => null);

        effects.Of(new Skyrim.Armor(Key, Skyrim.SkyrimRelease.SkyrimSE)).ShouldBe(CarriedEffect.None);
        effects.Of(new Skyrim.Keyword(Key, Skyrim.SkyrimRelease.SkyrimSE)).ShouldBe(CarriedEffect.None);
        effects.Of(new Fallout4.Armor(Key, Fallout4.Fallout4Release.Fallout4)).ShouldBeNull();
    }
}
