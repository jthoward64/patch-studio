// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

public sealed class BipedSlotEffectTests
{
    [Fact]
    public void ARecordTakesTheSlotsItsEditsAddAndLosesTheOnesTheyRemove()
    {
        var armor = FakeRecords.Armor("SlotEffect", "Cuirass");
        ((Armor)armor.Record).BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([32, 33]) };
        var context = new PatchStudio.Core.Records.RecordContext(armor.Record, "Armor", armor.Plugin, _ => null);

        var effective = EffectiveContext.Of(context, [new Edit(armor.FormKey, new AddBipedSlot(52)), new Edit(armor.FormKey, new RemoveBipedSlot(33))], new TestModlist(Mutagen.Bethesda.GameRelease.SkyrimSE));

        effective.BipedSlots!.Order().ShouldBe([32, 52]);
    }
}
