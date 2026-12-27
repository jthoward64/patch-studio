// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using System.Reactive.Linq;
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

    [Fact]
    public Task TheTipSaysWhenTheLoadOrderAloneGivesTheTraitSoItCannotBeUnchecked() => Headless.Run(() =>
    {
        var locked = Row([], [Record]);
        locked.Toggle.CanExecute.FirstAsync().Wait().ShouldBeFalse();
        locked.Tip.ShouldBe(Strings.TraitsLocked);
        Row([Record], [Record]).Tip.ShouldBeNull();
        return Task.CompletedTask;
    });

    [Fact]
    public Task ATraitForAModThatIsNotInstalledSaysSoFirst() => Headless.Run(() =>
    {
        var trait = new SessionTrait("t:sla", Trait.Patcher, new FakeTrait("sla", _ => [], missing: "SexLabAroused.esm"));
        var row = new TraitRowViewModel(new TraitState(trait, [Record], new HashSet<FormKey>(), new HashSet<FormKey>(), new HashSet<FormKey>(), GivenBy: [new RuntimeOrigin(Kid, new RuleSource("A_KID.ini", 3), null)]), _ => { });

        row.Missing.ShouldBe(Formats.Format(Formats.TraitsMissing, "SexLabAroused.esm"));
        row.Tip.ShouldNotBeNull().Split('\n')[0].ShouldBe(row.Missing);
        Row().Missing.ShouldBeNull();
        return Task.CompletedTask;
    });

    [Fact]
    public Task AStateHoldingTheSameRaisesNothingAndAnotherRaisesTheStateAndTip() => Headless.Run(() =>
    {
        var row = Row([], []);
        List<string?> raised = [];
        row.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        row.State = new TraitState(Trait, [Record], new HashSet<FormKey>(), new HashSet<FormKey>(), new HashSet<FormKey>(), GivenBy: []);
        raised.ShouldBeEmpty();
        row.State = new TraitState(Trait, [Record], new HashSet<FormKey> { Record }, new HashSet<FormKey> { Record }, new HashSet<FormKey>());

        raised.ShouldContain(nameof(TraitRowViewModel.State));
        raised.ShouldContain(nameof(TraitRowViewModel.Tip));
        row.IsChecked.ShouldBe(true);
        return Task.CompletedTask;
    });

    private static readonly FormKey Record = FormKey.Factory("000800:Test.esp");

    private static TraitRowViewModel Row(params RuntimeOrigin[] givenBy) => Row([], [], givenBy);

    private static TraitRowViewModel Row(HashSet<FormKey> applied, HashSet<FormKey> present, params RuntimeOrigin[] givenBy) =>
        new(new TraitState(Trait, [Record], applied, present, new HashSet<FormKey>(), GivenBy: givenBy), _ => { });
}
