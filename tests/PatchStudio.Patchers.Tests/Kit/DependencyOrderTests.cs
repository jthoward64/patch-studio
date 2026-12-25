// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class DependencyOrderTests
{
    private static IReadOnlyList<string> Order(string[] items, Dictionary<string, string[]> dependencies) =>
        DependencyOrder.Of(items, items.SelectMany(i => dependencies.GetValueOrDefault(i, []).Select(on => (i, on))));

    [Fact]
    public void FewerDependenciesGoFirstThenFirstAppearance() =>
        Order(["a", "b", "c"], new() { ["a"] = ["c"] }).ShouldBe(["b", "c", "a"]);

    [Fact]
    public void AnItemComesAfterWhatItDependsOnThoughItAppearsFirst() =>
        Order(["a", "b", "c"], new() { ["a"] = ["b"], ["b"] = ["c"] }).ShouldBe(["c", "b", "a"]);

    [Fact]
    public void ADependencyThatWouldCloseACycleIsDropped() =>
        Order(["p", "q", "r"], new() { ["p"] = ["q"], ["q"] = ["p"] }).ShouldBe(["q", "r", "p"]);

    [Fact]
    public void ADependencyOnSomethingElseThanAnItemCountsButIsNotOrdered() =>
        Order(["a", "b"], new() { ["a"] = ["other"] }).ShouldBe(["b", "a"]);

    [Fact]
    public void ADependencyAlreadyImpliedOrOnTheItemItselfDoesNotCount() =>
        Order(["b", "a", "c", "d"], new() { ["b"] = ["c"], ["a"] = ["b", "c", "a"], ["d"] = ["other"] }).ShouldBe(["c", "b", "a", "d"]);
}
