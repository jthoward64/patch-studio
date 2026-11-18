// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Patchers.Kit;
using Shouldly;

namespace PatchStudio.Patchers.Tests.Kit;

public sealed class SubstringIndexTests
{
    private static readonly SubstringIndex<string> Index = new([("he", "he"), ("she", "she"), ("his", "his"), ("hers", "hers"), ("boot", "boot"), ("boots", "boots"), ("ots", "ots")]);

    private static HashSet<string> Find(string text)
    {
        var found = new HashSet<string>();
        Index.Find(text, found);
        return found;
    }

    [Theory]
    [InlineData("ushers", new[] { "he", "she", "hers" })]
    [InlineData("leather boots", new[] { "he", "boot", "boots", "ots" })]
    [InlineData("history", new[] { "his" })]
    [InlineData("helmet", new[] { "he" })]
    [InlineData("gauntlets", new string[0])]
    [InlineData("", new string[0])]
    public void FindsEveryNeedleTheTextHolds(string text, string[] needles) => Find(text).ShouldBe(needles, ignoreOrder: true);

    [Fact]
    public void AgreesWithSearchingForEachNeedle()
    {
        string[] needles = ["ab", "abab", "bab", "b", "aaa", "ba"];
        var index = new SubstringIndex<string>(needles.Select(n => (n, n)));
        // every text of a and b up to ten long
        foreach (var text in Enumerable.Range(0, 11).SelectMany(length => Enumerable.Range(0, 1 << length)
            .Select(bits => new string([.. Enumerable.Range(0, length).Select(i => ((bits >> i) & 1) == 0 ? 'a' : 'b')]))))
        {
            var found = new HashSet<string>();
            index.Find(text, found);
            found.ShouldBe(needles.Where(n => text.Contains(n, StringComparison.Ordinal)), ignoreOrder: true, text);
        }
    }
}
