// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Inspection;
using Shouldly;

namespace PatchStudio.Core.Tests.Inspection;

public sealed class RecordInspectionTests
{
    private static FieldNode Leaf(string name, string? value) => new(name, value, []);

    private static FieldNode List(string name, params string[] values) => new(name, null, [.. values.Select((v, i) => Leaf($"[{i}]", v))]);

    [Fact]
    public void EachFieldKnowsThePluginThatLastChangedIt()
    {
        IReadOnlyList<FieldNode>[] layers =
        [
            [Leaf("Name", "Iron Cuirass"), Leaf("Weight", "30"), Leaf("Value", "125"), List("Keywords", "Heavy")],
            [Leaf("Name", "Iron Cuirass"), Leaf("Weight", "25"), Leaf("Value", "125"), List("Keywords", "Heavy", "Cuirass")],
            [Leaf("Name", "Rusty Cuirass"), Leaf("Weight", "30"), Leaf("Value", "125"), List("Keywords", "Heavy", "Cuirass")],
        ];

        var fields = RecordInspection.Compare(layers).ToDictionary(f => f.Name);

        fields["Name"].SetBy.ShouldBe(2);
        fields["Name"].Values.ShouldBe(["Iron Cuirass", "Iron Cuirass", "Rusty Cuirass"]);
        fields["Weight"].SetBy.ShouldBe(2);
        fields["Value"].SetBy.ShouldBe(0);
        fields["Value"].Changed.ShouldBeFalse();
        fields["Keywords"].SetBy.ShouldBe(1);
        fields["Keywords"].Children.Select(c => (c.Name, c.SetBy)).ShouldBe([("[0]", 0), ("[1]", 1)]);
        fields["Keywords"].Children[1].Values.ShouldBe([null, "Cuirass", "Cuirass"]);
    }

    [Fact]
    public void KeywordsAreMatchedByValueSoOneInsertedOrTakenOutMarksOnlyItself()
    {
        var key = new FormKey(ModKey.FromFileName("Base.esm"), 0x800);
        FormKey Keyword(uint id) => new(ModKey.FromFileName("Base.esm"), id);
        Armor With(params uint[] keywords) => new(key, SkyrimRelease.SkyrimSE) { EditorID = "Cuirass", Keywords = [.. keywords.Select(k => new FormLink<IKeywordGetter>(Keyword(k)))] };

        var keywords = RecordInspection.Compare([RecordFields.Read(With(1, 2, 3, 4)), RecordFields.Read(With(1, 2, 9, 3, 4)), RecordFields.Read(With(1, 3, 4, 9))])
            .Single(f => f.Name == "Keywords").Children;

        keywords.Select(k => (k.Name, k.SetBy)).ShouldBe(
        [
            ($"[{Keyword(1)}]", 0),
            ($"[{Keyword(2)}]", 2),
            ($"[{Keyword(3)}]", 0),
            ($"[{Keyword(4)}]", 0),
            ($"[{Keyword(9)}]", 1),
        ]);
        keywords[1].Values.ShouldBe([Keyword(2).ToString(), Keyword(2).ToString(), null]);
        keywords[2].Values.ShouldBe([.. Enumerable.Repeat(Keyword(3).ToString(), 3)]);
    }

    [Fact]
    public void ARepeatedValueInAListIsKeptApart()
    {
        var key = new FormKey(ModKey.FromFileName("Base.esm"), 0x800);
        var item = new FormLink<IItemGetter>(new FormKey(ModKey.FromFileName("Base.esm"), 0x900));
        var list = new FormList(key, SkyrimRelease.SkyrimSE) { Items = [item, item] };

        RecordFields.Read(list).Single(f => f.Name == "Items").Children.Select(c => c.Name).ShouldBe([$"[{item.FormKey}]", $"[{item.FormKey}]#2"]);
    }

    [Fact]
    public void APluginWithoutTheRecordHasNoValues()
    {
        var fields = RecordInspection.Compare([[Leaf("Name", "A")], null, [Leaf("Name", "A")]]);

        fields.ShouldHaveSingleItem().Values.ShouldBe(["A", null, "A"]);
    }
}
