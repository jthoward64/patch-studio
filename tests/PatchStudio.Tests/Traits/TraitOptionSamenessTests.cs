// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.ViewModels.Traits.Layout;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class TraitOptionSamenessTests
{
    [Fact]
    public void AnOptionStandingForOneShownTakesTheFirstSuchShownOneAndAnyOtherStaysItself()
    {
        IReadOnlySet<string> armor = new HashSet<string> { "Armor" };
        var shownFirst = new TraitOptionViewModel("p:heavy", "Heavy", usedOn: armor);
        var shownAgain = new TraitOptionViewModel("p:heavy", "Heavy", usedOn: armor);
        var mixed = new TraitOptionViewModel(null, "Mixed", enabled: false);
        TraitOptionViewModel[] shown = [shownFirst, shownAgain, mixed, new("p:light", "Light")];
        TraitOptionViewModel[] options =
        [
            new("p:heavy", "Heavy", usedOn: armor),
            new("p:heavy", "Heavy", usedOn: new HashSet<string> { "Armor" }),
            new(null, "Mixed", enabled: false),
            new(null, "Mixed"),
            new("p:light", "Light (new)"),
            new("p:heavy", "Heavy", usedOn: armor),
        ];

        var kept = TraitOptionSameness.Kept(shown, options);

        kept.ShouldBe([shownFirst, options[1], mixed, options[3], options[4], shownFirst]);
    }
}
