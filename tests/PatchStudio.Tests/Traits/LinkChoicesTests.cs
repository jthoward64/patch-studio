// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class LinkChoicesTests
{
    private static readonly ModKey Armory = ModKey.FromFileName("Armory.esp");

    private static readonly IReadOnlyList<RecordSummary> Records =
    [
        Record(1, "zeta", "Zeta"),
        Record(2, "Alpha", null),
        Record(3, null, "beta"),
        Record(4, "alpha", null),
        Record(5, "Gamma", "Gamma Hood"),
        Record(6, null, null),
    ];

    [Fact]
    public void ChoicesAreOrderedByLabelIgnoringCaseWithRecordsOfOneLabelInTheirOrderAndWorkedOutOncePerList()
    {
        var choices = LinkChoices.Of(Records);

        choices.ShouldBe(Unsorted(Records).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase));
        choices.Select(c => c.Form!.Value.ID).ShouldBe([6u, 2u, 4u, 3u, 5u, 1u]);
        LinkChoices.Of(Records).ShouldBeSameAs(choices);
        LinkChoices.Of([.. Records]).ShouldNotBeSameAs(choices);
    }

    [Fact]
    public void ALinkShowsNoneThenItsChoicesAndTheFormTheRecordsHoldAndKeepsItsChoicesForAListEqualToTheOneShown()
    {
        var link = new RecordLinkViewModel(RecordLink.Race, "Race", _ => Task.CompletedTask);
        var choices = LinkChoices.Of(Records);

        link.Show(new HashSet<FormKey?> { Records[2].FormKey }, choices);

        link.Choices.ShouldBe([new LinkChoice(null, Strings.EditLinkNone), .. choices]);
        link.Selected.ShouldBe(new LinkChoice(Records[2].FormKey, "beta"));
        link.Mixed.ShouldBeFalse();
        var shown = link.Choices.ToList();
        link.Show(new HashSet<FormKey?> { null }, [.. Unsorted(Records).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)]);
        link.Choices.Count.ShouldBe(shown.Count);
        link.Choices.Zip(shown).ShouldAllBe(p => ReferenceEquals(p.First, p.Second));
        link.Selected.ShouldBeSameAs(shown[0]);
        link.Show(new HashSet<FormKey?> { Records[0].FormKey, Records[1].FormKey }, choices);
        (link.Selected, link.Mixed, link.Applies).ShouldBe((null, true, true));
        link.Show(null, choices);
        link.Applies.ShouldBeFalse();
    }

    private static IEnumerable<LinkChoice> Unsorted(IEnumerable<RecordSummary> records) => records.Select(r => new LinkChoice(r.FormKey, LinkChoice.Of(r)));

    private static RecordSummary Record(uint id, string? editorId, string? name) => new(new FormKey(Armory, id), editorId, name, [Armory]);
}
