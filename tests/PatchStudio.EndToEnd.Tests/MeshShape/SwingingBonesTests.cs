// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Assets;
using PatchStudio.Core.MeshShape;
using Shouldly;

namespace PatchStudio.EndToEnd.Tests.MeshShape;

public sealed class SwingingBonesTests
{
    [Fact]
    public void BonesTheSkeletonLacksAndItsSkirtBonesSwingAndTheBodysDoNot()
    {
        var skeleton = Skeleton.Read(new MemoryStream(TestAssets.Read("skyrimse/skeletons/3ba/skeleton_female.nif")), "NPC Root [Root]");
        var swings = SwingingBones.Of(skeleton.ShouldNotBeNull());

        swings("NPC Pelvis [Pelv]").ShouldBeFalse();
        swings("L Breast01").ShouldBeFalse();
        swings("cocoa1").ShouldBeTrue();
        swings("SkirtBBone02").ShouldBeTrue();
        SwingingBones.Of(null)("cocoa1").ShouldBeFalse();
    }
}
