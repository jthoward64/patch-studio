// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using Shouldly;

namespace PatchStudio.Core.Tests.Caching;

public sealed class ByteGenerationsTests
{
    [Fact]
    public void EntriesAreLetGoOnceTwoGenerationsHaveFilledAfterThem()
    {
        var cache = new ByteGenerations<string, int>(100);
        Add(cache, "a", 60);
        Add(cache, "b", 60);
        cache.TryGet("a", out _).ShouldBeTrue();
        cache.TryGet("b", out _).ShouldBeTrue();
        Add(cache, "c", 60);
        Add(cache, "d", 60);
        Add(cache, "e", 60);
        Add(cache, "f", 60);

        cache.TryGet("a", out _).ShouldBeFalse();
        cache.TryGet("e", out var e).ShouldBeTrue();
        e.ShouldBe(5);
    }

    [Fact]
    public void AnEntryFoundInTheOlderGenerationOutlivesOneThatWasNot()
    {
        var cache = new ByteGenerations<string, int>(100);
        Add(cache, "a", 60);
        Add(cache, "b", 60);
        cache.TryGet("a", out _).ShouldBeTrue();
        Add(cache, "c", 60);
        Add(cache, "d", 60);

        cache.TryGet("a", out _).ShouldBeTrue();
        cache.TryGet("b", out _).ShouldBeFalse();
    }

    [Fact]
    public void AddingAKeyAlreadyThereKeepsTheFirstValue()
    {
        var cache = new ByteGenerations<string, int>(100);
        cache.GetOrAdd("a", 1);

        cache.GetOrAdd("a", 2).ShouldBe(1);
    }

    private static void Add(ByteGenerations<string, int> cache, string key, long bytes)
    {
        cache.GetOrAdd(key, key[0] - 'a' + 1);
        cache.Charge(bytes);
    }
}
