// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.ViewModels.Health;
using Shouldly;

namespace PatchStudio.Tests.Health;

/// <summary>The words for what is wrong with one thing a finding is about.</summary>
public sealed class DetailRowTests
{
    private static readonly ModKey Lower = ModKey.FromFileName("Lower.esp");
    private static readonly ModSubject About = new("Hall");
    private static readonly FormKey Coast = new(Lower, 0x801);
    private static readonly FormKey Hills = new(Lower, 0x802);

    [Fact]
    public void AFieldTellsItsValueAndTheOneItHadBefore()
    {
        Text(new("Music", "Music", Lower, Now: null, Restored: Coast)).ShouldBe("Music: none, was Coast in Lower.esp");
        Text(new("PublicArea", "Public area", Lower, Now: false, Restored: true)).ShouldBe("Public area: off, was on in Lower.esp");
    }

    [Fact]
    public void AListTellsOnlyTheEntriesItLacks()
    {
        Text(new("Regions", "Regions", Lower, Now: new List<object?> { Coast }, Restored: new List<object?> { Coast, Hills })).ShouldBe("Regions: missing Hills (last added by Lower.esp)");
        Text(new("Regions", "Regions", Lower, Now: null, Restored: new List<object?> { Coast, Hills })).ShouldBe("Regions: missing Coast, Hills (last added by Lower.esp)");
    }

    [Fact]
    public void AValueWithNoWordsOfItsOwnTellsOnlyThatItWasReverted() =>
        Text(new("Lighting", "Lighting", Lower, Now: new object(), Restored: new object())).ShouldBe("Lighting: change by Lower.esp reverted");

    [Fact]
    public void AListWithTheSameFormsButOtherSettingsAndAMissingFormSaySo()
    {
        DetailRow.Of(new EntriesDiffer(About), Name).ShouldBe(new DetailRow("•", "Same items, with different levels, counts or list settings"));
        DetailRow.Of(new TargetMissing(About, Coast), Name).ShouldBe(new DetailRow("•", $"Missing: {Coast}"));
    }

    [Fact]
    public void TheFormsToNameAreThoseInAnyDetailListsIncluded()
    {
        DetailRow.Forms(new EntryDropped(About, Coast, Lower)).ShouldBe([Coast]);
        DetailRow.Forms(new TargetMissing(About, Coast)).ShouldBeEmpty();
        DetailRow.Forms(new FieldReverted(About, new("Regions", "Regions", Lower, Now: Coast, Restored: new List<object?> { Hills, "text", null }))).ShouldBe([Coast, Hills]);
    }

    private static string Text(RegressedField field) => DetailRow.Of(new FieldReverted(About, field), Name).Text;

    private static string Name(FormKey form) => form == Coast ? "Coast" : "Hills";
}
