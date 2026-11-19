// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Core.Tests.Rules;

public sealed class ChangePartsTests
{
    [Fact]
    public void AddingAndRemovingTheSamePartDecideItAndKeysCompareByValue()
    {
        var slot = FakeRecords.Keyword("Slot");

        ChangeParts.Decides(new AddBipedSlot(52), new(ChangePartKind.BipedSlot, 52)).ShouldBeTrue();
        ChangeParts.Decides(new RemoveBipedSlot(52), new(ChangePartKind.BipedSlot, 52)).ShouldBeTrue();
        ChangeParts.Decides(new AddBipedSlot(52), new(ChangePartKind.BipedSlot, 53)).ShouldBeFalse();
        ChangeParts.Decides(new SetRecordFlag(RecordFlagKind.InitiallyDisabled, true), new(ChangePartKind.Flag, RecordFlagKind.InitiallyDisabled)).ShouldBeTrue();
        ChangeParts.Decides(new RemoveAttachParentSlot(slot), new(ChangePartKind.AttachParentSlot, slot)).ShouldBeTrue();
        ChangeParts.Decides(new AddEntry(RecordList.Factions, slot, 3), new(ChangePartKind.Entry, (RecordList.Factions, slot))).ShouldBeTrue();
        ChangeParts.Decides(new DistributeItem(slot, 1), new(ChangePartKind.Entry, (RecordList.Factions, slot))).ShouldBeFalse();
    }

    [Fact]
    public void ApplyingAndTakingOffATraitDecideTheSamePartAndSuppressingItsSuggestionAnother()
    {
        ChangeParts.Of(new HasTrait("sakr:Heavy", "sakr:Armor")).ShouldBe(ChangeParts.Of(new NotTrait("sakr:Heavy")));
        ChangeParts.Of(new HasTrait("sakr:Heavy")).ShouldNotBe(ChangeParts.Of(new HasTrait("sakr:Light")));
        ChangeParts.Of(new SuppressSuggestion("sakr:Heavy")).ShouldNotBe(ChangeParts.Of(new NotTrait("sakr:Heavy")));
    }
}
