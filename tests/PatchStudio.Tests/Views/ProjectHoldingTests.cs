// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Tools;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ProjectHoldingTests
{
    [Fact]
    public Task ThePanelsTakeNoInputFromTheStartOfWorkAndAreShadedOnlyOnceItIsShown() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var gated = new GatedTraitPatcher();
        using var project = ProjectSetup.Open(game.Write(), patchers: [gated]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var holding = view.FindControl<Grid>("HeldForWork")!;
        var shades = holding.GetVisualChildren().OfType<Border>().ToList();
        var card = view.FindControl<ContentControl>("ShownWork")!;
        string? CardText() => card.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault()?.Text;
        var busy = project.Busy!;
        await Ui.Until(() => !busy.Working, "the project to settle").ConfigureAwait(true);
        holding.IsVisible.ShouldBeFalse();
        // as the overlay's state changes, the panels are held whenever there is work and shaded whenever it is shown
        var seen = new List<(bool Working, bool Held, bool Shown, bool Shaded)>();
        void Look() => seen.Add((busy.Working, holding.IsVisible, busy.Shown is not null, shades.All(s => s.IsVisible)));
        using var watching = busy.Changed.Subscribe(_ => Avalonia.Threading.Dispatcher.UIThread.Post(Look));

        TextBox? box = null;
        await Ui.Until(() => (box = view.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(b => b.IsEffectivelyVisible && b.IsEffectivelyEnabled)) is not null, "a panel's text box").ConfigureAwait(true);
        var typed = box!.Text ?? "";
        var keys = 0;
        box.KeyDown += (_, _) => keys++;

        gated.Arm();
        var reading = project.Act.Execute([new ApplyTrait(GatedTraitPatcher.Trait, [project.Records!.Rows[0].Record.FormKey])]).ToTask();
        await Ui.Until(() => busy.Working, "the work to hold the panels").ConfigureAwait(true);
        Type(window, box);
        await Ui.Until(() => busy.Shown is not null, "the work to be shown").ConfigureAwait(true);
        Look();
        await Ui.Until(() => CardText() == busy.Shown?.Text, "the card to show the work").ConfigureAwait(true);
        (box.Text ?? "", keys).ShouldBe((typed, 0));
        gated.Release();
        await reading.ConfigureAwait(true);
        await Ui.Until(() => !busy.Working, "the work to end").ConfigureAwait(true);
        Look();

        seen.ShouldContain(s => s.Working && !s.Shown);
        seen.ShouldAllBe(s => s.Held == s.Working && s.Shaded == s.Shown);
        holding.Background.ShouldNotBeNull();
        CardText().ShouldBeNull();
        errors.Logged.ShouldNotContain(e => e.Contains("Shown", StringComparison.Ordinal));
        Type(window, box);
        (box.Text, keys).ShouldBe((typed + "z", 1));
        window.Close();
    });

    [Fact]
    public Task TabFromTheHeldPanelsReachesTheShownWorksCancelAndEnterPressesIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var armed = new ManualResetEventSlim();
        using var gate = new ManualResetEventSlim();
        var slow = new FakeRecipe("slow", _ =>
        {
            if (armed.IsSet)
            {
                gate.Wait(TimeSpan.FromSeconds(20));
            }
            return ["p:tag"];
        });
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [new FakeTrait("tag", _ => [])], [slow])]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var busy = project.Busy!;
        await Ui.Until(() => !busy.Working, "the project to settle").ConfigureAwait(true);
        TextBox? box = null;
        await Ui.Until(() => (box = view.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(b => b.IsEffectivelyVisible && b.IsEffectivelyEnabled)) is not null, "a panel's text box").ConfigureAwait(true);
        var typed = box!.Text ?? "";
        var shown = view.FindControl<ContentControl>("ShownWork")!;
        Button? cancel = null;

        armed.Set();
        using var answering = ProjectSetup.AcceptingSuggestions(project);
        var accepting = project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask();
        await Ui.Until(() => (cancel = shown.GetVisualDescendants().OfType<Button>().FirstOrDefault(b => b.IsEffectivelyVisible)) is not null, "the work to offer Cancel").ConfigureAwait(true);
        Type(window, box);
        (box.Text ?? "").ShouldBe(typed);
        window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        cancel!.IsFocused.ShouldBeTrue();
        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);
        busy.Working.ShouldBeTrue();
        gate.Set();
        await accepting.ConfigureAwait(true);
        await Ui.Until(() => !busy.Working, "the work to end").ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        window.Close();
    });

    [Fact]
    public Task TheShownWorkSaysHowLongTimedWorkHasLeftOnceItHasReportedThreeTimes() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var busy = project.Busy!;
        await Ui.Until(() => !busy.Working, "the project to settle").ConfigureAwait(true);
        var card = view.FindControl<ContentControl>("ShownWork")!;
        TextBlock? Left() => card.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Name == "TimeLeft");
        var reported = new TaskCompletionSource<IProgress<double>>();
        var finish = new TaskCompletionSource();

        var working = project.WorkAsync("Working", async progress =>
        {
            reported.SetResult(progress);
            await finish.Task.ConfigureAwait(true);
        });
        var progress = await reported.Task.ConfigureAwait(true);
        progress.Report(0.1);
        await Ui.Until(() => busy.Shown is { Done: 0.1 } && Left() is not null, "the work to be shown").ConfigureAwait(true);
        Left()!.IsVisible.ShouldBeFalse();
        await Task.Delay(50).ConfigureAwait(true);
        progress.Report(0.2);
        await Task.Delay(50).ConfigureAwait(true);
        progress.Report(0.3);
        await Ui.Until(() => busy.Time is not null && Left() is { IsVisible: true } shown && shown.Text == busy.Time, "the time left to be shown").ConfigureAwait(true);
        finish.SetResult();
        await working.ConfigureAwait(true);
        await Ui.Until(() => !busy.Working, "the work to end").ConfigureAwait(true);

        busy.Time.ShouldBeNull();
        errors.Logged.ShouldNotContain(e => e.Contains("Busy", StringComparison.Ordinal) || e.Contains("Left", StringComparison.Ordinal));
        window.Close();
    });

    [Fact]
    public Task TheShownWorkHasALogOnlyOnceItsRunHasWrittenALine() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new ProjectView { DataContext = project };
        var window = new Window { Width = 1400, Height = 900, Content = view };
        window.Show();
        var busy = project.Busy!;
        await Ui.Until(() => !busy.Working, "the project to settle").ConfigureAwait(true);
        var card = view.FindControl<ContentControl>("ShownWork")!;
        StackPanel? Log() => card.GetVisualDescendants().OfType<StackPanel>().FirstOrDefault(p => p.Name == "WorkLog");
        var started = new TaskCompletionSource<ToolWork>();
        var finish = new TaskCompletionSource();

        var running = project.ToolLayers.RunAsync("Tool", null, async work =>
        {
            work.Say("Running");
            started.SetResult(work);
            await finish.Task.ConfigureAwait(true);
            return null;
        }, game.Tree.Path("cache"));
        var work = await started.Task.ConfigureAwait(true);
        await Ui.Until(() => busy.Shown is not null && Log() is not null, "the work to be shown").ConfigureAwait(true);
        busy.Log.ShouldNotBeNull();
        Log()!.IsVisible.ShouldBeFalse();
        work.Log!.Add("Reading");
        await Ui.Until(() => Log() is { IsVisible: true }, "the log to be shown").ConfigureAwait(true);
        finish.SetResult();
        await running.ConfigureAwait(true);
        await Ui.Until(() => !busy.Working, "the work to end").ConfigureAwait(true);

        errors.Logged.ShouldNotContain(e => e.Contains("Busy", StringComparison.Ordinal) || e.Contains("Log", StringComparison.Ordinal));
        window.Close();
    });

    private static void Type(Window window, TextBox box)
    {
        box.Focus();
        window.KeyPress(Key.Z, RawInputModifiers.None, PhysicalKey.Z, "z");
        window.KeyTextInput("z");
    }
}
