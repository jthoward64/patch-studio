// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Core.Assets;
using Shouldly;

namespace PatchStudio.Core.Tests.Assets;

public sealed class SkeletonsTests
{
    private const string Few = "skeletal-adjustments/skeleton.nif";
    private const string Many = "zex/skeleton.nif";

    private static readonly Skeletons All = new(
        path => File.Exists(Asset(path)) ? File.OpenRead(Asset(path)) : null, GameRelease.Fallout4, () => ["absent.nif", Few, Many]);

    [Fact]
    public void AShapeGoesOnTheFirstSkeletonWithAllItsBonesOrOnTheOneWithMostOfThem()
    {
        var (few, many) = (All.Get(Few)!, All.Get(Many)!);
        var added = many.Bones.Except(few.Bones, StringComparer.OrdinalIgnoreCase).First();

        All.For(["Chest"], null).ShouldBeSameAs(few);
        All.For(["Chest", added], null).ShouldBeSameAs(many);
        All.For(["Chest", added, "NoSkeletonsBone"], null).ShouldBeSameAs(many);
        All.For(["Chest", "NoSkeletonsBone"], null).ShouldBeSameAs(few);
        All.For(["Chest", added, "NoSkeletonsBone"], Few).ShouldBeSameAs(few);
        All.For(["NoSkeletonsBone"], null).ShouldBeNull();
    }

    private static string Asset(string path) => Path.Combine(AppContext.BaseDirectory, "assets/fallout4/skeletons", path);
}
