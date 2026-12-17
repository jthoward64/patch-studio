// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Net;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Resources;
using PatchStudio.Tools;
using PatchStudio.ViewModels.Tools;
using PatchStudio.Views.Tools;
using Shouldly;

namespace PatchStudio.Tests.Tools;

public sealed class ToolProgramWindowTests
{
    private static readonly Uri Page = new("https://example.test/");

    [Fact]
    public Task AProgramIsDownloadedAgainAfterAFailureAndTheWindowClosesWithIt() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var tree = new TempTree();
        var ready = new TaskCompletionSource();
        using var site = new FakeDownload(".zip", ("Tool.exe", "x")) { Status = HttpStatusCode.NotFound, Ready = ready.Task };
        using var http = new HttpClient(site);
        using var asked = new ToolProgramViewModel("Tool", "Pick", "Tool.exe", Page, site.Tool, new ToolDownloads(http, tree.Path("tools")));
        var owner = new Window();
        owner.Show();
        var window = new ToolProgramWindow(asked);
        var closed = window.ShowDialog<string?>(owner);
        T Find<T>(string name)
            where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        (Find<Button>("Download").IsVisible, Find<Button>("Page").IsVisible, Find<ProgressBar>("Share").IsVisible).ShouldBe((true, false, false));
        Find<TextBlock>("Detail").Text.ShouldBe(asked.Detail);

        Click();
        await Ui.Until(() => Find<ProgressBar>("Share").IsVisible, "the download").ConfigureAwait(true);
        (Find<Button>("Download").IsEffectivelyEnabled, Find<Button>("Choose").IsEffectivelyEnabled).ShouldBe((false, false));
        ready.SetResult();
        await Ui.Until(() => Find<TextBlock>("Problem").IsVisible, "the failure").ConfigureAwait(true);
        asked.Problem.ShouldStartWith(Strings.ToolGetFailed);
        site.Status = HttpStatusCode.OK;
        Click();

        (await closed.ConfigureAwait(true)).ShouldBe(tree.Path("tools/Tool/1.0/Tool.exe"));
        errors.Logged.ShouldBeEmpty();
        owner.Close();

        void Click() => Find<Button>("Download").Command!.Execute(null);
    });

    [Fact]
    public Task CancellingStopsTheDownloadAndAProgramWithoutOneLinksToItsPage() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        using var site = new FakeDownload(".zip", ("Tool.exe", "x")) { Ready = new TaskCompletionSource().Task };
        using var http = new HttpClient(site);
        var downloads = new ToolDownloads(http, tree.Path("tools"));
        var asked = new ToolProgramViewModel("Tool", "Pick", "Tool.exe", Page, site.Tool, downloads);
        var executing = false;
        using var watching = asked.IsDownloading.Subscribe(d => executing = d);
        asked.Download.Execute().Subscribe();
        await Ui.Until(() => site.Asked == 1, "the request").ConfigureAwait(true);
        asked.Dispose();
        await Ui.Until(() => !executing, "the stop").ConfigureAwait(true);
        (asked.Program, asked.Problem).ShouldBe((null, null));
        await Ui.Until(() => !Directory.EnumerateFileSystemEntries(tree.Path("tools/Tool")).Any(), "the files to go").ConfigureAwait(true);

        using var paged = new ToolProgramViewModel("Tool", "Pick", null, Page, null, downloads);
        var window = new ToolProgramWindow(paged);
        window.Show();
        window.GetVisualDescendants().OfType<Button>().Where(b => b.IsVisible).Select(b => b.Name).ShouldBe(["Page", "Choose", null]);
        window.Close();
    });
}
