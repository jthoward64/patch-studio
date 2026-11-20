// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Avalonia.Controls;
using Avalonia.VisualTree;
using PatchStudio.Tests.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ProjectHoldingTests
{
    [Fact]
    public Task ThePanelsTakeNoInputFromTheStartOfWorkAndAreShadedOnlyOnceItIsShown() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var gated = new GatedLayersPatcher();
        using var project = ProjectSetup.Open(game.Write(), patchers: [gated], pluginsOnly: true);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var holding = view.FindControl<Grid>("HeldForWork")!;
        var shades = holding.GetVisualChildren().OfType<Border>().ToList();
        var busy = project.Busy!;
        await Ui.Until(() => !busy.Working, "the project to settle").ConfigureAwait(true);
        holding.IsVisible.ShouldBeFalse();
        // as the overlay's state changes, the panels are held whenever there is work and shaded whenever it is shown
        var seen = new List<(bool Working, bool Held, bool Shown, bool Shaded)>();
        void Look() => seen.Add((busy.Working, holding.IsVisible, busy.Shown is not null, shades.All(s => s.IsVisible)));
        using var watching = busy.Changed.Subscribe(_ => Avalonia.Threading.Dispatcher.UIThread.Post(Look));

        var reading = project.SetPluginsOnly.Execute(false).ToTask();
        await Ui.Until(() => busy.Shown is not null, "the work to be shown").ConfigureAwait(true);
        Look();
        gated.Release();
        await reading.ConfigureAwait(true);
        await Ui.Until(() => !busy.Working, "the work to end").ConfigureAwait(true);
        Look();

        seen.ShouldContain(s => s.Working && !s.Shown);
        seen.ShouldAllBe(s => s.Held == s.Working && s.Shaded == s.Shown);
        holding.Background.ShouldNotBeNull();
        window.Close();
    });
}
