// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class RecordLinkTargetsTests
{
    [Fact]
    public void AReplacementFitsOnlyWhereEveryLinkToTheFormTakesItsType()
    {
        var mod = new SkyrimMod(ModKey.FromFileName("Base.esm"), SkyrimRelease.SkyrimSE);
        var iron = mod.Keywords.AddNew("Iron");
        var steel = mod.Keywords.AddNew("Steel");
        var robe = mod.Armors.AddNew("Robe");
        var boots = mod.Armors.AddNew("Boots");
        boots.Keywords = [iron.ToLink()];

        RecordLinkTargets.Of(boots).ShouldBe([iron.FormKey]);
        RecordLinkTargets.Types(boots, iron.FormKey).ShouldBe([typeof(IKeywordGetter)]);
        RecordLinkTargets.CanHold(boots, iron.FormKey, steel).ShouldBeTrue();
        RecordLinkTargets.CanHold(boots, iron.FormKey, robe).ShouldBeFalse();
    }
}
