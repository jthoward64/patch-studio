// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using Shouldly;

namespace PatchStudio.Core.Tests.Caching;

public sealed class TaskGenerationsTests
{
    [Fact]
    public async Task AValueIsReadOnceWhileKeptAndLetGoOnceTwoGenerationsOfBytesFollow()
    {
        var reads = new List<string>();
        // each value takes its text's length in bytes, and a generation holds 10
        var cache = new TaskGenerations<string, string>(10, v => v.Length);
        Task<string> Read(string key)
        {
            lock (reads)
            {
                reads.Add(key);
            }
            return Task.FromResult(key);
        }

        (await cache.Get("aaaa", Read)).ShouldBe("aaaa");
        (await cache.Get("aaaa", Read)).ShouldBe("aaaa");
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => cache.Get("bbbb", Read)));
        reads.ShouldBe(["aaaa", "bbbb"]);

        // 12 bytes overfill the first generation, and 12 more the next, which lets the first go
        await cache.Get("cccc", Read);
        await cache.Get("dddddddddddd", Read);
        await cache.Get("aaaa", Read);

        reads.ShouldBe(["aaaa", "bbbb", "cccc", "dddddddddddd", "aaaa"]);
    }

    [Fact]
    public async Task AReadThatFailedIsReadAgainTheNextTimeItIsAskedFor()
    {
        var cache = new TaskGenerations<string, string>(10, v => v.Length);
        var reads = 0;
        var pending = new TaskCompletionSource<string>();

        await Should.ThrowAsync<InvalidOperationException>(() => cache.Get("a", _ => Task.FromException<string>(new InvalidOperationException(++reads + " failed"))));
        // one that fails after being handed out fails for all waiting on it, then is let go
        var waiting = new[] { cache.Get("a", _ => { reads++; return pending.Task; }), cache.Get("a", _ => { reads++; return pending.Task; }) };
        pending.SetException(new InvalidOperationException("later"));
        foreach (var wait in waiting)
        {
            await Should.ThrowAsync<InvalidOperationException>(() => wait);
        }
        reads.ShouldBe(2);

        // the continuation that lets it go runs on the pool
        Task<string> Fine() => cache.Get("a", _ => { reads++; return Task.FromResult("fine"); });
        for (var i = 0; i < 500 && Fine().IsFaulted; i++)
        {
            await Task.Delay(10, TestContext.Current.CancellationToken);
        }
        (await cache.Get("a", _ => { reads++; return Task.FromResult("again"); })).ShouldBe("fine");
        reads.ShouldBe(3);
    }
}
