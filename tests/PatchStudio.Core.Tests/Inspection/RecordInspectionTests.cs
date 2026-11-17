// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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
    public void APluginWithoutTheRecordHasNoValues()
    {
        var fields = RecordInspection.Compare([[Leaf("Name", "A")], null, [Leaf("Name", "A")]]);

        fields.ShouldHaveSingleItem().Values.ShouldBe(["A", null, "A"]);
    }
}
