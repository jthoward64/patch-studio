// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Caching;
using Shouldly;

namespace PatchStudio.Core.Tests.Caching;

public sealed class BuildDataTests
{
    [Fact]
    public void OnlyWhatThisProjectKeepsForLayersItNoLongerHasGoes()
    {
        using var tree = new TempTree();
        var (data, other) = (new BuildData(tree.Path("caches"), Guid.NewGuid()), new BuildData(tree.Path("caches"), Guid.NewGuid()));
        data.KeepOnly([]);
        static string Kept(BuildData of, string? layer)
        {
            var file = Path.Combine(of.Of(layer), "deep", "state.bin");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "x");
            return file;
        }
        var (stays, goes, others, unmade) = (Kept(data, "a"), Kept(data, "b"), Kept(other, "b"), Kept(data, null));

        data.KeepOnly(["a", "c"]);

        File.Exists(stays).ShouldBeTrue();
        File.Exists(goes).ShouldBeFalse();
        Directory.Exists(data.Of("b")).ShouldBeFalse();
        Directory.Exists(data.Of("c")).ShouldBeFalse();
        File.Exists(unmade).ShouldBeTrue();

        data.Clear();

        Directory.EnumerateFileSystemEntries(data.Root).ShouldBeEmpty();
        File.Exists(others).ShouldBeTrue();
    }
}
