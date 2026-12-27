// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class LinkIndexTests
{
    [Fact]
    public void FindsTheWinningRecordsLinkingToAFormWithTheirTypesAndMapsAKeptFileWhileThePluginsStand()
    {
        using var tree = new TempTree();
        var ids = ReferenceIndexTests.Modlist(tree, out var data);
        var resolver = new RecordResolver(data, RecordKinds.For(data.Source.Release));
        List<RecordKind> kinds = [.. resolver.Kinds, .. resolver.PlacedKinds];
        var cache = tree.Path("cache/links.bin");

        using (var built = LinkIndexCache.Get(data, kinds, cache))
        {
            built.Of(ids.Chair).ShouldBe([new LinkingRecord(ids.InsideChair, PlacedKinds.ObjectReference)]);
            built.Of(ids.Bench).ShouldBe([new LinkingRecord(ids.MovedChair, PlacedKinds.ObjectReference), new LinkingRecord(ids.OutsideBench, PlacedKinds.ObjectReference)], ignoreOrder: true);
            built.Of(ids.Guard).ShouldBe([new LinkingRecord(ids.Sentry, PlacedKinds.Npc)]);
            built.Of(ids.InsideChair).ShouldBeEmpty();
            built.Unread.ShouldBeEmpty();
        }
        File.Exists(cache).ShouldBeTrue();
        var plugin = tree.Path($"{TestAmethyst.Skyrim}/profiles/P/mods/Patch/Patch.esp");
        var time = File.GetLastWriteTimeUtc(plugin);
        // the same size and time: the kept index is mapped, which reading the plugin now could not give
        File.WriteAllBytes(plugin, new byte[new FileInfo(plugin).Length]);
        File.SetLastWriteTimeUtc(plugin, time);
        using var kept = LinkIndexCache.Get(data, kinds, cache);
        kept.Of(ids.Bench).Select(r => r.Record).ShouldBe([ids.MovedChair, ids.OutsideBench], ignoreOrder: true);
        kept.Unread.ShouldBeEmpty();
    }

    [Fact]
    public void AChangedPluginIsReadAgainWhileTheIndexBeforeItIsStillMapped()
    {
        using var tree = new TempTree();
        var ids = ReferenceIndexTests.Modlist(tree, out var data);
        var resolver = new RecordResolver(data, RecordKinds.For(data.Source.Release));
        var cache = tree.Path("cache/links.bin");
        using (var old = LinkIndexCache.Get(data, resolver.PlacedKinds, cache))
        {
            File.SetLastWriteTimeUtc(tree.Path($"{TestAmethyst.Skyrim}/profiles/P/mods/Patch/Patch.esp"), new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc));

            using var rebuilt = LinkIndexCache.Get(data, resolver.PlacedKinds, cache);

            rebuilt.Of(ids.Guard).Select(r => r.Record).ShouldBe([ids.Sentry]);
            old.Of(ids.Guard).Select(r => r.Record).ShouldBe([ids.Sentry]);
        }
        LinkIndexCache.Get(data, resolver.PlacedKinds, cache).Dispose();
        Directory.GetFiles(tree.Path("cache")).Select(Path.GetFileName).ShouldBe(["links.bin"]);
    }

    [Fact]
    public void WithoutACacheTheIndexIsBuiltIntoAFileItDoesNotLeaveBehind()
    {
        using var tree = new TempTree();
        var ids = ReferenceIndexTests.Modlist(tree, out var data);
        var resolver = new RecordResolver(data, RecordKinds.For(data.Source.Release));
        var before = Temporary();

        using var index = LinkIndexCache.Get(data, resolver.PlacedKinds, null);

        index.Of(ids.Guard).Select(r => r.Record).ShouldBe([ids.Sentry]);
        if (!OperatingSystem.IsWindows())
        {
            // other tests build theirs beside it, each there for a moment
            var made = Temporary().Except(before).ToList();
            SpinWait.SpinUntil(() => !made.Any(File.Exists), TimeSpan.FromSeconds(10)).ShouldBeTrue();
        }

        static string[] Temporary() => Directory.GetFiles(Path.GetTempPath(), "patchstudio-links-*");
    }
}
