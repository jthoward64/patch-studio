// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Import;
using Shouldly;

namespace PatchStudio.Core.Tests.Import;

public sealed class BipedSlotDiffTests
{
    [Fact]
    public void AnArmorWhoseSlotsAloneChangedImportsAsSlotsAddedAndRemoved()
    {
        var (before, after) = Versions(ArmorType.HeavyArmor);

        var edits = RecordDiff.Of(before, after, RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE), out var carried);

        edits.ShouldBe([new Edit(after.FormKey, new AddBipedSlot(52)), new Edit(after.FormKey, new RemoveBipedSlot(32))]);
        carried.ShouldBeEmpty();
    }

    [Fact]
    public void AnArmorWhoseBodyTemplateChangedBeyondItsSlotsStillCarriesTheTemplate()
    {
        var (before, after) = Versions(ArmorType.LightArmor);

        RecordDiff.Of(before, after, RecordReaders.For(GameRelease.SkyrimSE), RecordMutators.For(GameRelease.SkyrimSE), out var carried);

        carried.ShouldContain(new CarriedChange(CarriedKind.Field, "BodyTemplate"));
    }

    private static (Armor Before, Armor After) Versions(ArmorType afterType)
    {
        var mod = new SkyrimMod(ModKey.FromFileName("Diff.esp"), SkyrimRelease.SkyrimSE);
        var before = mod.Armors.AddNew("Cuirass");
        before.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([32]), ArmorType = ArmorType.HeavyArmor };
        var after = before.DeepCopy();
        after.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)BipedSlotFlags.Of([52]), ArmorType = afterType };
        return (before, after);
    }
}
