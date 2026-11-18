// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using Avalonia.Threading;
using PatchStudio.ViewModels;
using Shouldly;

namespace PatchStudio.Tests;

public sealed class StagedSyncTests
{
    [Fact]
    public Task ShowsTheFirstAndKeptItemsAtOnceThenOneNewItemPerJobInOrder() => Headless.Run(() =>
    {
        string a = "a", b = "b", c = "c", d = "d";
        var shown = new ObservableCollection<string> { c };
        var sync = new StagedSync<string>(shown);

        sync.To([a, b, c, d]);
        shown.ShouldBe([a, c]);
        Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
        shown.ShouldBe([a, b, c, d]);
        return Task.CompletedTask;
    });

    [Fact]
    public Task StepsStillToComeAreDroppedByALaterCall() => Headless.Run(() =>
    {
        string a = "a", b = "b", c = "c";
        var shown = new ObservableCollection<string>();
        var sync = new StagedSync<string>(shown);

        sync.To([a, b]);
        sync.To([c, a]);
        Dispatcher.UIThread.RunJobs(DispatcherPriority.Background);
        shown.ShouldBe([c, a]);
        return Task.CompletedTask;
    });
}
