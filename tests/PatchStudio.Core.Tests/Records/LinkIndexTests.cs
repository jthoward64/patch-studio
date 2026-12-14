// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;
using Shouldly;

namespace PatchStudio.Core.Tests.Records;

public sealed class LinkIndexTests
{
    [Fact]
    public void FindsTheWinningRecordsLinkingToAFormMarkingPlacedReferencesAndMapsAKeptFileWhileThePluginsStand()
    {
        using var tree = new TempTree();
        var ids = ReferenceIndexTests.Modlist(tree, out var data);
        var resolver = new RecordResolver(data, RecordKinds.For(data.Source.Release));
        List<(RecordKind, bool)> kinds = [.. resolver.Kinds.Select(k => (k, false)), .. resolver.PlacedKinds.Select(k => (k, true))];
        var cache = tree.Path("cache/links.bin");

        using (var built = LinkIndexCache.Get(data, kinds, cache))
        {
            built.Of(ids.Chair).ShouldBe([new LinkingRecord(ids.InsideChair, true)]);
            built.Of(ids.Bench).ShouldBe([new LinkingRecord(ids.MovedChair, true), new LinkingRecord(ids.OutsideBench, true)], ignoreOrder: true);
            built.Of(ids.Guard).ShouldBe([new LinkingRecord(ids.Sentry, true)]);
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
    public void WithoutACacheTheIndexIsBuiltIntoAFileItDoesNotLeaveBehind()
    {
        using var tree = new TempTree();
        var ids = ReferenceIndexTests.Modlist(tree, out var data);
        var resolver = new RecordResolver(data, RecordKinds.For(data.Source.Release));
        var before = Directory.GetFiles(Path.GetTempPath(), "patchstudio-links-*").Length;

        using var index = LinkIndexCache.Get(data, [.. resolver.PlacedKinds.Select(k => (k, true))], null);

        index.Of(ids.Guard).Select(r => r.Record).ShouldBe([ids.Sentry]);
        Directory.GetFiles(Path.GetTempPath(), "patchstudio-links-*").Length.ShouldBe(before);
    }
}
