// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Projects;

/// <summary>What runs left in a project folder when the app that staged them ended before saving is found and removed.</summary>
public sealed class ProjectRepairTests
{
    [Fact]
    public void RunsLeftByAnAppThatEndedNeedRepairAndRepairRemovesThemAndNothingElse()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        ProjectFolder.Create(path, Project.Of([]));
        tree.File("P/runs/.staging-locked/records/a.yaml", "half");
        tree.File("P/runs/.staging-locked.lock");
        tree.File("P/runs/.staging-bare/records/b.yaml", "half");

        ProjectFolder.NeedsRepair(path).ShouldBeTrue();
        File.Exists(tree.Path("P/runs/.staging-locked.lock")).ShouldBeTrue();
        ProjectFolder.Repair(path);

        Directory.GetFileSystemEntries(tree.Path("P/runs")).ShouldBeEmpty();
        ProjectFolder.NeedsRepair(path).ShouldBeFalse();
        ProjectFolder.Load(path).Unwrap().Project.ShouldNotBeNull();
    }

    [Fact]
    public void WhatARunningAppIsStagingNeedsNoRepairAndStays()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        ProjectFolder.Create(path, Project.Of([]));
        using var live = new StagingFolder(Path.Combine(path, "runs"));

        ProjectFolder.NeedsRepair(path).ShouldBeFalse();
        ProjectFolder.Repair(path);

        Directory.Exists(live.Path).ShouldBeTrue();
        File.Exists(live.Path + ".lock").ShouldBeTrue();
    }

    [Fact]
    public void ANewProjectNeedsNoRepair()
    {
        using var tree = new TempTree();
        var path = tree.Path("P");
        ProjectFolder.Create(path, Project.Of([]));

        ProjectFolder.NeedsRepair(path).ShouldBeFalse();
    }
}
