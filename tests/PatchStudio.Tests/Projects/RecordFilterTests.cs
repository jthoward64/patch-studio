// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RecordFilterTests
{
    private static readonly ModKey Armory = ModKey.FromFileName("Armory.esp");
    private static readonly RecordKind Armor = new(typeof(Mutagen.Bethesda.Skyrim.IArmorGetter), "Armor", "ARMO");

    [Fact]
    public void AStackShowsAsItsLeadWhenAnyOfItsRecordsMatchesAndItsMembersNeverAlone()
    {
        var lead = Row("PlateCuirass", "Plate Cuirass", 1);
        var member = Row("ToughCuirass", "Tough Cuirass", 2);
        (lead.Stacked, member.StackedUnder) = ([member], lead);
        var filter = Filter() with { Search = "tough" };

        filter.Shows(lead).ShouldBeTrue();
        filter.Shows(member).ShouldBeFalse();
        (filter with { Search = "boots" }).Shows(lead).ShouldBeFalse();
    }

    [Fact]
    public void ARacePicksTheRowsItCanWearOrWithLackingThoseItCannot()
    {
        var nord = new FormKey(ModKey.FromFileName("Skyrim.esm"), 0x13746);
        var worn = Row("Worn", "Worn", 1);
        worn.Races = new HashSet<FormKey> { nord };
        var other = Row("Other", "Other", 2);
        other.Races = new HashSet<FormKey>();

        (Filter() with { Race = nord }).Shows(worn).ShouldBeTrue();
        (Filter() with { Race = nord }).Shows(other).ShouldBeFalse();
        (Filter() with { Race = nord, Lacking = true }).Shows(other).ShouldBeTrue();
        (Filter() with { Race = nord, Lacking = true }).Shows(worn).ShouldBeFalse();
    }

    [Fact]
    public void AFrameworksChangesPickTheRecordsItChangesAndAStackByAnyOfThem()
    {
        var lead = Row("PlateCuirass", "Plate Cuirass", 1);
        var member = Row("ToughCuirass", "Tough Cuirass", 2);
        (lead.Stacked, member.StackedUnder) = ([member], lead);
        var plain = Row("Plain", "Plain", 3);
        var filter = Filter() with { ChangedBy = new HashSet<FormKey> { member.Record.FormKey } };

        filter.Shows(lead).ShouldBeTrue();
        filter.Shows(plain).ShouldBeFalse();
        (filter with { ChangedBy = null }).Shows(plain).ShouldBeTrue();
    }

    private static RecordFilter Filter() =>
        new("", false, null, null, null, new HashSet<FlagKind>(), new HashSet<int>(), new HashSet<int>(), null, false, null);

    private static RecordRowViewModel Row(string editorId, string name, uint id) =>
        new(Armor, new RecordSummary(new FormKey(Armory, id), editorId, name, [Armory]), new Dictionary<int, string>());
}
