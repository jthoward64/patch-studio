// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Concurrency;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class ToolLogViewTests
{
    [Fact]
    public void LinesAreShownAFewTimesASecondWithTheirFoldersShortAndTheNewestWhileFolded()
    {
        var time = new HistoricalScheduler();
        var log = new ToolLog();
        log.Name("/run/data/", ToolFolder.Data);
        log.Add("Loading");
        using var view = new ToolLogView(log, new LogFold(), time);
        (view.Text, view.Newest, view.Folded).ShouldBe(("Loading", "Loading", "Loading"));
        view.Legend.ShouldBe($"{Strings.ToolFolderData}  /run/data");

        log.Add("Reading /run/data/meshes/rock.nif");
        log.Add("Done");
        time.AdvanceBy(ToolLogView.Refresh / 2);
        view.Newest.ShouldBe("Loading");
        time.AdvanceBy(ToolLogView.Refresh);
        view.Text.ShouldBe($"Loading\nReading {Strings.ToolFolderData}/meshes/rock.nif\nDone");
        view.Folded.ShouldBe("Done");

        view.Open = true;
        view.Folded.ShouldBeNull();
    }

    [Fact]
    public void UnfoldingOneRunsLogUnfoldsEveryOthersToo()
    {
        var time = new HistoricalScheduler();
        var fold = new LogFold();
        using var first = new ToolLogView(new ToolLog(), fold, time);
        first.Open = true;

        using var next = new ToolLogView(new ToolLog(), fold, time);
        next.Open.ShouldBeTrue();
        var told = new List<string?>();
        next.PropertyChanged += (_, e) => told.Add(e.PropertyName);
        first.Open = false;
        next.Open.ShouldBeFalse();
        told.ShouldContain(nameof(ToolLogView.Open));
    }
}
