// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Inspection.Filters;
using Shouldly;

namespace PatchStudio.Core.Tests.Inspection;

public sealed class FieldFiltersTests
{
    private static readonly IReadOnlyList<InspectedField> Fields =
    [
        Field("Name", setBy: 1),
        Field("Value", setBy: 0),
        Field("BodyTemplate", setBy: 1, Field("FirstPersonFlags", setBy: 1), Field("ArmorType", setBy: 0)),
        Field("Keywords", setBy: 0, Field("[0]", setBy: 0, value: "ArmorHeavy")),
    ];

    [Fact]
    public void ChangedKeepsChangedFieldsWithEverythingInside() =>
        Names(FieldFilters.Apply(Fields, new ChangedFilter())).ShouldBe(["Name", "BodyTemplate", "BodyTemplate/FirstPersonFlags", "BodyTemplate/ArmorType"]);

    [Fact]
    public void AMatchInsideKeepsItsParents() =>
        Names(FieldFilters.Apply(Fields, new ValueFilter("heavy"))).ShouldBe(["Keywords", "Keywords/[0]"]);

    [Fact]
    public void FiltersCompose() =>
        Names(FieldFilters.Apply(Fields, new AllFilter([new NotFilter(new ChangedFilter()), new NameFilter("armor")])))
            .ShouldBe(["BodyTemplate", "BodyTemplate/ArmorType"]);

    [Fact]
    public void AnOverrideThatOnlyRestampsACellsGroupsShowsNoChangeOnceHousekeepingIsHidden()
    {
        var key = new FormKey(ModKey.FromFileName("Base.esm"), 0x800);
        var origin = new Cell(key, SkyrimRelease.SkyrimSE) { EditorID = "Hall", WaterHeight = 0 };
        var restamped = new Cell(key, SkyrimRelease.SkyrimSE)
        {
            EditorID = "Hall",
            WaterHeight = 0,
            Timestamp = 11550,
            UnknownGroupData = 1,
            PersistentTimestamp = 12621,
            PersistentUnknownGroupData = 1,
            TemporaryTimestamp = 10307,
            TemporaryUnknownGroupData = 1,
        };
        var flooded = new Cell(key, SkyrimRelease.SkyrimSE) { EditorID = "Hall", WaterHeight = 12, Timestamp = 9589 };
        var shown = new AllFilter([new NotFilter(new HousekeepingFilter()), new ChangedFilter()]);

        FieldFilters.Apply(RecordInspection.Compare([RecordFields.Read(origin), RecordFields.Read(restamped)]), shown).ShouldBeEmpty();
        Names(FieldFilters.Apply(RecordInspection.Compare([RecordFields.Read(origin), RecordFields.Read(restamped), RecordFields.Read(flooded)]), shown))
            .ShouldBe(["WaterHeight"]);
    }

    [Fact]
    public void AnOverrideThatOnlyRestampsAWorldspacesSubCellsShowsNoChangeOnceHousekeepingIsHidden()
    {
        var key = new FormKey(ModKey.FromFileName("Base.esm"), 0x800);
        var origin = new Worldspace(key, SkyrimRelease.SkyrimSE) { EditorID = "Tamriel" };
        var restamped = new Worldspace(key, SkyrimRelease.SkyrimSE) { EditorID = "Tamriel", SubCellsTimestamp = 11550, SubCellsUnknown = 1 };
        var shown = new AllFilter([new NotFilter(new HousekeepingFilter()), new ChangedFilter()]);

        FieldFilters.Apply(RecordInspection.Compare([RecordFields.Read(origin), RecordFields.Read(restamped)]), shown).ShouldBeEmpty();
    }

    private static InspectedField Field(string name, int setBy, params InspectedField[] children) => Field(name, setBy, null, children);

    private static InspectedField Field(string name, int setBy, string? value, params InspectedField[] children) =>
        new(name, [value, value], [null, null], setBy, children);

    private static List<string> Names(IReadOnlyList<InspectedField> fields, string prefix = "") =>
        [.. fields.SelectMany(f => (IEnumerable<string>)[prefix + f.Name, .. Names(f.Children, prefix + f.Name + "/")])];
}
