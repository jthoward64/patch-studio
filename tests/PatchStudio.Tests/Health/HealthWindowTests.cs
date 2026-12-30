// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Health;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Health;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Health;

/// <summary>The Health Checks window over the main one: opening, staying put while a check runs, its details and closing with its project.</summary>
public sealed class HealthWindowTests
{
    [Theory]
    [InlineData(HealthLevel.Ok, 25)]
    [InlineData(HealthLevel.Problem, 25)]
    [InlineData(HealthLevel.Problem, 10)]
    public Task RunningACheckScrollsNothing(HealthLevel level, int after) => Headless.Run(async () =>
    {
        using var game = Game();
        static HealthResult Found(string name, HealthLevel level) =>
            level == HealthLevel.Ok ? HealthResult.Ok("fine") : new("found", [.. Enumerable.Range(0, 6).Select(i => Finding(level, "c", $"{name} {i}"))]);
        FakeCheck[] checks =
        [
            .. Enumerable.Range(0, 10).Select(i => new FakeCheck($"live{i}", true, _ => Found($"live{i}", HealthLevel.Warning))),
            new FakeCheck("zasked", false, _ => Found("zasked", level)),
            .. Enumerable.Range(0, after).Select(i => new FakeCheck($"zz{i}", true, _ => HealthResult.Ok("fine"))),
        ];
        using var project = Open(game, checks);
        var main = Show(project);
        var window = await OpenAsync(project, main, 11 + after).ConfigureAwait(true);
        var list = project.Health.List;
        var lines = window.FindControl<ListBox>("Lines")!;
        var scroll = lines.GetVisualDescendants().OfType<ScrollViewer>().First();
        CheckItem Asked() => list.Items.OfType<CheckItem>().Single(c => c.Row.Title == "zasked");
        double Top() => lines.ContainerFromItem(Asked())!.TranslatePoint(default, scroll)!.Value.Y;
        scroll.Offset = new Vector(0, (list.Items.IndexOf(Asked()) * 28) - 100);
        Settle();
        list.Selected = Asked();
        Settle();
        var before = (scroll.Offset.Y, Top(), list.Items.IndexOf(Asked()), list.Selected);
        before.Y.ShouldBeGreaterThan(0);
        // at the very end with few checks after it, the height is that of the lines alone
        (scroll.Extent.Height, scroll.Offset.Y + scroll.Viewport.Height >= scroll.Extent.Height).ShouldBe((list.Items.Count * 28, after == 10));

        await project.Health.Run.Execute(Asked().Row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Asked() is { Progress: CheckProgress.None, Status: null }, "the check run").ConfigureAwait(true);
        Settle();

        (scroll.Offset.Y, Top(), list.Items.IndexOf(Asked()), list.Selected).ShouldBe(before);
        main.Close();
    });

    [Fact]
    public Task OneWindowOpensOverTheMainOneFromTheMenuOrABadgeAndClosesWithItsProject() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = Open(game, new FakeCheck("c", true, _ => new("t", [
            Finding(HealthLevel.Warning, "c", "a"), new(HealthLevel.Warning, "c", new PatcherText("layer"), [new LayerSubject(Project.FirstLayer)])])));
        var main = Show(project);
        main.OwnedWindows.ShouldBeEmpty();
        var window = await OpenAsync(project, main, 1).ConfigureAwait(true);
        var list = project.Health.List;
        (window.Title, window.Owner, main.IsEnabled, list.Items.Count).ShouldBe((Strings.HealthTitle, main, true, 3));

        await project.ShowHealthOfAsync(Project.FirstLayer).ConfigureAwait(true);
        main.OwnedWindows.ShouldBe([window]);
        list.Items.Count.ShouldBe(2);
        window.Close();
        (main.OwnedWindows.Count, list.IsOpen).ShouldBe((0, false));

        await project.Health.Open.Execute(null).ToTask().ConfigureAwait(true);
        Settle();
        main.OwnedWindows.ShouldHaveSingleItem().ShouldNotBe(window);
        list.Items.Count.ShouldBe(3);
        await project.ResetLayout.Execute().ToTask().ConfigureAwait(true);
        main.OwnedWindows.Count.ShouldBe(1);
        ((ProjectView)main.Content!).DataContext = null;
        main.OwnedWindows.ShouldBeEmpty();
        main.Close();
    });

    [Fact]
    public Task EveryKindOfLineShowsItsDetailsWithTheSubjectsAsAListAndNoBindingFails() => Headless.Run(async () =>
    {
        using var game = Game();
        using var gate = new SemaphoreSlim(0);
        var mixed = new FakeCheck("mixed", true, _ => new("t", [
            new(HealthLevel.Problem, "worn", new PatcherText("The full sentence"), [new ModSubject("Culprit"), new FileSubject("1.nif"), new FileSubject("2.nif")]), Finding(HealthLevel.Info, "slots", "b")]),
            new Dictionary<string, string> { ["worn"] = "Worn Out" });
        var slow = new FakeCheck("slow", false, _ =>
        {
            gate.Wait(TestContext.Current.CancellationToken);
            return HealthResult.Ok("ok");
        });
        using var project = Open(game, mixed, slow);
        await Ui.Until(() => project.Health.Checks.Count == 2, "the checks").ConfigureAwait(true);
        await project.Act.Execute([new AcknowledgeFindings([new Core.Health.CheckAcknowledged("p:gone")])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Health.Unused.Count == 1, "the unused one").ConfigureAwait(true);
        var main = Show(project);
        using var errors = Views.BindingErrors.Capture();
        var window = await OpenAsync(project, main, 2).ConfigureAwait(true);
        var list = project.Health.List;
        list.Toggles[^1].IsOn = true;
        var details = window.FindControl<ContentControl>("Details")!;
        string[] Shown() => [.. details.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text)).Select(t => t.Text!)];
        foreach (var item in list.Items.ToList())
        {
            list.Selected = item;
            Settle();
            Shown().ShouldNotBeEmpty();
        }

        list.Selected = list.Items.OfType<FindingItem>().First();
        Settle();
        Shown().ShouldBeSubsetOf(["Worn Out", "mixed", "✕", "The full sentence", Strings.HealthAcknowledge, Strings.HealthCopyList, "•", "Culprit", "1.nif", "2.nif"]);
        Shown().Count(t => t == "•").ShouldBe(3);

        var running = list.Items.OfType<CheckItem>().Single(c => c.Row.Title == "slow");
        list.Selected = running;
        await project.Health.Run.Execute(running.Row).ToTask().ConfigureAwait(true);
        Settle();
        Shown().ShouldContain(Strings.HealthRunning);
        var spinner = window.FindControl<ListBox>("Lines")!.ContainerFromItem(running)!.GetVisualDescendants().OfType<RunningRing>().Single();
        (spinner.IsEffectivelyVisible, spinner.Bounds.Size, spinner.GetVisualDescendants().Any()).ShouldBe((true, new Size(14, 14), true));
        details.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "Run").IsEffectivelyEnabled.ShouldBeFalse();
        gate.Release();
        await Ui.Until(() => running.Progress == CheckProgress.None, "the check done").ConfigureAwait(true);
        Settle();
        spinner.IsEffectivelyVisible.ShouldBeFalse();
        main.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task ASubjectsDetailsShowUnderItUntilHiddenAndTheSearchFindsThem() => Headless.Run(async () =>
    {
        using var game = Game();
        var culprit = new ModSubject("Culprit");
        var form = FormKey.Factory("000ABC:Missing.esp");
        var lost = new Finding(HealthLevel.Warning, "lost", new PatcherText("Lost"), [culprit, new ModSubject("Bystander")])
        {
            Details = [new EntryDropped(culprit, form, ModKey.FromFileName("Adds.esp")), new EntryKept(culprit, form, ModKey.FromFileName("Takes.esp"))],
        };
        using var project = Open(game, new FakeCheck("c", true, _ => new("t", [lost, Finding(HealthLevel.Warning, "lost", "other")])));
        var main = Show(project);
        using var errors = Views.BindingErrors.Capture();
        var window = await OpenAsync(project, main, 1).ConfigureAwait(true);
        var list = project.Health.List;
        list.Search = "adds.esp";
        Settle();
        list.Selected = list.Items.OfType<FindingItem>().ShouldHaveSingleItem();
        Settle();
        var details = window.FindControl<ContentControl>("Details")!;
        string[] Shown() => [.. details.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && !string.IsNullOrEmpty(t.Text)).Select(t => t.Text!)];
        string[] lines = [$"{form} from Adds.esp", $"{form}, removed by Takes.esp"];
        Shown().Where(t => lines.Contains(t)).ShouldBe(lines);
        var mark = details.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Text is "+" or "-").ToList();
        mark.Select(t => (t.Text, t.Classes.Contains("success"), t.Classes.Contains("danger"))).ShouldBe([("+", true, false), ("-", false, true)]);

        var toggle = details.GetVisualDescendants().OfType<Button>().Single(b => b.IsEffectivelyVisible && b.DataContext is SubjectRowViewModel);
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
        Shown().ShouldNotContain(lines[0]);
        Shown().ShouldContain("Culprit");
        toggle.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
        Shown().Where(t => lines.Contains(t)).ShouldBe(lines);
        main.Close();
        errors.Logged.ShouldBeEmpty();
    });

    [Fact]
    public Task AReasonWithThousandsOfRulesShowsOnlyThoseInViewDownToTheLast() => Headless.Run(async () =>
    {
        const int Count = 5000;
        using var game = Game();
        game.Files("Rules", "many.ini", string.Join('\n', Enumerable.Range(1, Count).Select(i => $"rule {i}")));
        var unread = new FrameworkLinesUnread("SPID", UnreadKind.Skipped, [new(UnreadKind.Skipped, "bad filter", [.. Enumerable.Range(1, Count).Select(i => new RuleSource("many.ini", i))])]);
        using var project = Open(game, new FakeCheck("c", true, _ => new("t", [new(HealthLevel.Warning, "many", unread, [new FileSubject("many.ini")])])));
        var main = Show(project);
        var window = await OpenAsync(project, main, 1).ConfigureAwait(true);
        project.Health.List.Selected = project.Health.List.Items.OfType<FindingItem>().ShouldHaveSingleItem();
        Settle();
        var details = window.FindControl<ContentControl>("Details")!;
        string[] Shown() => [.. details.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.Text?.StartsWith("rule ", StringComparison.Ordinal) == true).Select(t => t.Text!)];
        Shown().ShouldContain("rule 1");
        Shown().Length.ShouldBeLessThan(200);

        var scroll = details.GetVisualDescendants().OfType<ScrollViewer>().First();
        for (var i = 0; i < 20 && !Shown().Contains($"rule {Count}"); i++)
        {
            scroll.ScrollToEnd();
            Settle();
        }
        Shown().ShouldContain($"rule {Count}");
        Shown().Length.ShouldBeLessThan(200);
        main.Close();
    });

    private static SkyrimMo2 Game()
    {
        var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plain");
        return game;
    }

    private static Finding Finding(HealthLevel level, string code, string mod) => new(level, code, new PatcherText($"Text of {mod}"), [new ModSubject(mod)]);

    private static ProjectViewModel Open(SkyrimMo2 game, params FakeCheck[] checks) => ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [], checks: checks)]);

    private static Window Show(ProjectViewModel project)
    {
        var main = new Window { Width = 1200, Height = 800, Content = new ProjectView { DataContext = project } };
        main.Show();
        Settle();
        return main;
    }

    private static async Task<HealthWindow> OpenAsync(ProjectViewModel project, Window main, int checks)
    {
        await Ui.Until(() => project.Health.Checks.Count == checks, "the checks", () => project.Health.Message ?? "").ConfigureAwait(true);
        await project.Health.Open.Execute(null).ToTask().ConfigureAwait(true);
        Settle();
        return main.OwnedWindows.ShouldHaveSingleItem().ShouldBeOfType<HealthWindow>();
    }

    private static void Settle() => Dispatcher.UIThread.RunJobs();
}
