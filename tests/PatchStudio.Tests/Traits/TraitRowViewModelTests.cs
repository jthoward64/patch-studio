// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class TraitRowViewModelTests
{
    private const string Kid = "Keyword Item Distributor (KID)";

    private static readonly SessionTrait Trait = new("t:tag", new PatcherManifest("t", "T", new Version(1, 0), HostContract.Version), new FakeTrait("tag", _ => []));

    [Fact]
    public Task TheTipSaysWhichRuntimeRulesGiveTheTraitInGame() => Headless.Run(() =>
    {
        var fromMod = new RuntimeOrigin(Kid, new RuleSource("A_KID.ini", 3), "Kid");
        var fromGame = new RuntimeOrigin(Kid, new RuleSource("B_KID.ini", 1), null);

        Row().Tip.ShouldBeNull();
        Row(fromMod).Tip.ShouldBe(Formats.Format(Formats.TraitsGivenByMod, Kid, fromMod.Rule, "Kid"));
        Row(fromGame).Tip.ShouldBe(Formats.Format(Formats.TraitsGivenBy, Kid, fromGame.Rule));
        Row(fromMod, fromGame).Tip.ShouldBe(Formats.Format(Formats.TraitsGivenByMany, 2));
        return Task.CompletedTask;
    });

    private static TraitRowViewModel Row(params RuntimeOrigin[] givenBy) =>
        new(new TraitState(Trait, [], new HashSet<FormKey>(), new HashSet<FormKey>(), new HashSet<FormKey>(), GivenBy: givenBy), _ => { });
}
