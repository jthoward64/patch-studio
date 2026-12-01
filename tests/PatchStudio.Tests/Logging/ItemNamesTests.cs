// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Logging;
using Shouldly;

namespace PatchStudio.Tests.Logging;

public sealed class ItemNamesTests
{
    private sealed record Named(string Name, string FormKey);

    [Fact]
    public void ItemsOfManyTypesNamedFromManyThreadsAtOnceAreEachNamed()
    {
        // the closed generic types are new to the cache, so threads add to it while others read it
        Type[] types = [.. Enumerable.Range(0, 300).Select(i => typeof(Dictionary<,>).MakeGenericType(typeof(int), Enumerable.Range(0, i % 30).Aggregate(typeof(object), (t, _) => typeof(List<>).MakeGenericType(t))))];
        object[] items = [.. types.Select(Activator.CreateInstance).OfType<object>()];

        var named = new string[items.Length * 8];
        Parallel.For(0, named.Length, i => named[i] = ItemNames.Of(items[i % items.Length]));

        named.ShouldAllBe(n => n.StartsWith("Dictionary", StringComparison.Ordinal));
        ItemNames.Of(new Named("Plate", "000800:Skyrim.esm")).ShouldBe("'Plate' [000800:Skyrim.esm]");
    }
}
