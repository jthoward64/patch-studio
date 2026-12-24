// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Health;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Health;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Health;

/// <summary>The Health Checks window's list over an open project: kinds, filters, what Acknowledge All takes, the order it keeps and what runs.</summary>
public sealed class HealthListTests
{
    private static readonly Dictionary<string, string> Kinds = new() { ["worn"] = "Worn Out", ["slots"] = "Wrong Slots" };

    [Fact]
    public Task ACheckRunWhenAskedSaysItsResultIsOutOfDateOnceWhatItReadChangesAndNoMoreOnceRunAgain() => Headless.Run(async () =>
    {
        using var game = Game();
        var asked = new FakeCheck("asked", false, ask => HealthResult.Ok($"{ask.Project.Problems.Count} problems"));
        using var project = Open(game, asked);
        var health = project.Health;
        var list = await OpenListAsync(project, 1).ConfigureAwait(true);
        CheckItem Item() => list.Items.OfType<CheckItem>().Single();
        await health.Run.Execute(Item().Row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Item() is { Progress: CheckProgress.None, Status: null }, "the check run").ConfigureAwait(true);
        Item().Text.ShouldBe("0 problems");

        await project.Act.Execute([Gone(1)]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Item().Status == Strings.HealthOutdated, "the result out of date", () => Item().Status ?? "").ConfigureAwait(true);
        (Item().Text, asked.Runs).ShouldBe(("0 problems", 1));

        await health.Run.Execute(Item().Row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Item() is { Progress: CheckProgress.None, Status: null }, "the check run again").ConfigureAwait(true);
        (Item().Text, asked.Runs).ShouldBe(("1 problems", 2));
    });

    [Fact]
    public Task ChangesMadeWhileTheChecksRunAreReadInOnePassAfterAndACheckAskedForMeanwhileStillRuns() => Headless.Run(async () =>
    {
        using var game = Game();
        using var gate = new ManualResetEventSlim(true);
        var live = new FakeCheck("live", true, ask =>
        {
            var problems = ask.Project.Problems.Count;
            return gate.Wait(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken) ? HealthResult.Ok($"{problems} problems") : throw new TimeoutException("never let through");
        });
        var asked = new FakeCheck("asked", false, _ => HealthResult.Ok("done"));
        using var project = Open(game, live, asked);
        var health = project.Health;
        await OpenListAsync(project, 2).ConfigureAwait(true);
        CheckRowViewModel Row(string title) => health.Checks.Single(c => c.Title == title);
        gate.Reset();
        await project.Act.Execute([Gone(1)]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => live.Runs == 2, "the live check held").ConfigureAwait(true);
        var passes = 0;
        using var counting = health.WhenAnyValue(h => h.Checks).Skip(1).Subscribe(_ => passes++);

        for (uint i = 2; i <= 6; i++)
        {
            await project.Act.Execute([Gone(i)]).ToTask().ConfigureAwait(true);
        }
        await health.Run.Execute(Row("asked")).ToTask().ConfigureAwait(true);
        gate.Set();
        await Ui.Until(() => Row("asked").HasRun && Row("live").Text == "6 problems", "both current", () => Row("live").Text).ConfigureAwait(true);

        // the one held, one for all the changes, the one asked for, and one more should a change have come late
        passes.ShouldBeLessThanOrEqualTo(4);
        asked.Runs.ShouldBe(1);
    });

    [Fact]
    public Task FindingsStandUnderTheirNamedKindsWhichACheckOfOneKindLeavesOutAndTheirLinesSayWhatIsAtFaultAndHowMuchItCovers() => Headless.Run(async () =>
    {
        using var game = Game();
        var mixed = new FakeCheck("mixed", true, _ => new("m", [Found("slots", "a"), Found("worn", "b", HealthLevel.Problem), Found("slots", "c"), Found("odd", "d")]), Kinds);
        var single = new FakeCheck("single", true, _ => new("s", [Found("only", "e")]));
        var fine = new FakeCheck("fine", true, _ => HealthResult.Ok("ok"));
        var covers = new FakeCheck("wide", true, _ => new("w", [new(HealthLevel.Info, "x", new PatcherText("The whole text"), [new ModSubject("M"), new FileSubject("1.nif"), new FileSubject("2.nif")]),
            new(HealthLevel.Info, "x", new PatcherText("Two alike"), [new ModSubject("M"), new ModSubject("N")])]));
        using var project = Open(game, mixed, single, fine, covers);
        var list = await OpenListAsync(project, 4).ConfigureAwait(true);

        list.Items.Select(Line).ShouldBe([
            "check mixed", "kind Worn Out 1", "b", "kind Wrong Slots 2", "a", "c", $"kind {Strings.HealthKindOther} 1", "d",
            "check single", "e", "check wide", "M +2", "Two alike", "check fine"]);
        Groups(list).Where(g => g.HasOpen).Select(g => (Line(g), g.AcknowledgeAllText)).ShouldBe([
            ("kind Worn Out 1", "Acknowledge All (1)"), ("kind Wrong Slots 2", "Acknowledge All (2)"), ($"kind {Strings.HealthKindOther} 1", "Acknowledge All (1)"),
            ("check single", "Acknowledge All (1)"), ("check wide", "Acknowledge All (2)")]);
        list.Selected.ShouldBe(list.Items[0]);
    });

    [Fact]
    public Task AcknowledgeAllTakesOnlyTheListedFindingsEachByItselfInOneUndoStepAndTheListMovesToTheNextOne() => Headless.Run(async () =>
    {
        using var game = Game();
        var check = new FakeCheck("mixed", true, _ => new("m", [Found("worn", "red boots"), Found("worn", "blue boots"), Found("worn", "red hat"), Found("slots", "red belt")]), Kinds);
        using var project = Open(game, check);
        var health = project.Health;
        var list = await OpenListAsync(project, 1).ConfigureAwait(true);
        list.Search = "RED  worn";
        list.Items.Select(Line).ShouldBe(["check mixed", "kind Worn Out 2", "red boots", "red hat"]);
        list.Selected = list.Items[2];
        var worn = Groups(list).Single(g => g.HasOpen);

        await health.AcknowledgeAll.Execute(worn).ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.NoneListed, "nothing left to list").ConfigureAwait(true);

        project.Session!.Project.Acknowledged.OfType<FindingAcknowledged>().Select(a => (a.Code, a.Stamps.Keys.Single())).ShouldBe(
            [("worn", new ModSubject("red boots")), ("worn", new ModSubject("red hat"))], ignoreOrder: true);
        list.Search = "";
        list.Items.Select(Line).ShouldBe(["check mixed", "kind Worn Out 1", "blue boots", "kind Wrong Slots 1", "red belt"]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Items.Count == 7, "every finding back after one undo").ConfigureAwait(true);
        project.Session!.Project.Acknowledged.ShouldBeEmpty();

        list.Selected = list.Items.Single(i => Line(i) == "red hat");
        await health.Acknowledge.Execute(((FindingItem)list.Selected).Row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Items.Count == 6, "the finding gone").ConfigureAwait(true);
        Line(list.Selected!).ShouldBe("red belt");
    });

    [Fact]
    public Task LevelsAndAcknowledgedFindingsAreShownAndHiddenByTheirButtonsWhichCountThem() => Headless.Run(async () =>
    {
        using var game = Game();
        var check = new FakeCheck("mixed", true, _ => new("m", [Found("worn", "a", HealthLevel.Problem), Found("worn", "b"), Found("slots", "c"), Found("slots", "d", HealthLevel.Info)]), Kinds);
        var fine = new FakeCheck("fine", true, _ => HealthResult.Ok("ok"));
        using var project = Open(game, check, fine);
        var health = project.Health;
        var list = await OpenListAsync(project, 2).ConfigureAwait(true);
        var (problems, warnings, information, acknowledged) = (list.Toggles[0], list.Toggles[1], list.Toggles[2], list.Toggles[3]);
        int[] Counts() => [.. list.Toggles.Select(t => t.Count)];
        list.Toggles.Select(t => t.IsOn).ShouldBe([true, true, true, false]);
        Counts().ShouldBe([1, 2, 1, 0]);

        warnings.IsOn = false;
        list.Items.Select(Line).ShouldBe(["check mixed", "kind Worn Out 1", "a", "kind Wrong Slots 1", "d"]);
        Counts().ShouldBe([1, 2, 1, 0]);
        warnings.IsOn = true;
        (problems.IsOn, information.IsOn) = (false, true);
        list.Items.Select(Line).ShouldNotContain("a");
        problems.IsOn = true;

        FindingRowViewModel Row(string label) => health.Checks.SelectMany(c => c.Findings).Single(f => f.Label == label);
        await health.Acknowledge.Execute(Row("a")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => acknowledged.Count == 1, "one acknowledged").ConfigureAwait(true);
        await health.IgnoreKind.Execute(Row("c").Ignoring).ToTask().ConfigureAwait(true);
        await Ui.Until(() => acknowledged.Count == 3, "the kind ignored too").ConfigureAwait(true);
        Counts().ShouldBe([0, 1, 0, 3]);
        list.Items.Select(Line).ShouldBe(["check mixed", "kind Worn Out 1", "b", "check fine"]);

        acknowledged.IsOn = true;
        list.Items.Select(Line).ShouldBe(["check mixed", "kind Worn Out 2", "a", "b", "kind Wrong Slots 2", "c", "d", "check fine"]);
        (Row("a").Mark, Row("a").RestoreText, Row("c").Mark, Row("c").RestoreText).ShouldBe(
            (FindingMark.Acknowledged, Strings.HealthUnacknowledge, FindingMark.Ignored, Strings.HealthStopIgnoring));
        Groups(list).Where(g => g.HasOpen).ShouldHaveSingleItem().Open.Select(f => f.Label).ShouldBe(["b"]);
        await health.Restore.Execute(Row("c")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => acknowledged.Count == 1, "the kind no longer ignored").ConfigureAwait(true);
        await health.Restore.Execute(Row("a")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => acknowledged.Count == 0, "nothing set aside").ConfigureAwait(true);
        project.Session!.Project.Acknowledged.ShouldBeEmpty();

        await project.Act.Execute([new AcknowledgeFindings([new CodeAcknowledged("p:fine", "gone")])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Items.OfType<UnusedItem>().Any(), "the one matching nothing").ConfigureAwait(true);
        list.Items[^2].ShouldBeOfType<UnusedHeadingItem>();
        await health.Forget.Execute(((UnusedItem)list.Items[^1]).Row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => !list.Items.OfType<UnusedItem>().Any(), "it forgotten").ConfigureAwait(true);
    });

    [Fact]
    public Task IgnoringACheckKeepsNewFindingsOfItOutTooWhileAnAcknowledgedOnesNewNeighbourShows() => Headless.Run(async () =>
    {
        using var game = Game();
        List<Finding> kept = [Found("only", "a")];
        List<Finding> ignored = [Found("only", "x")];
        using var project = Open(game, new FakeCheck("kept", false, _ => new("k", [.. kept])), new FakeCheck("ignored", false, _ => new("i", [.. ignored])));
        var health = project.Health;
        var list = await OpenListAsync(project, 2).ConfigureAwait(true);
        CheckRowViewModel Check(string name) => health.Checks.Single(c => c.Title == name);
        await health.Run.Execute(Check("kept")).ToTask().ConfigureAwait(true);
        await health.Run.Execute(Check("ignored")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Items.Count == 4, "both run").ConfigureAwait(true);
        await health.AcknowledgeAll.Execute(Groups(list).Single(g => g.Check == "p:kept")).ToTask().ConfigureAwait(true);
        await health.IgnoreCheck.Execute(Check("ignored")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Toggles[3].Count == 2, "both set aside").ConfigureAwait(true);

        kept.Add(Found("only", "b"));
        ignored.Add(Found("only", "y"));
        await health.Run.Execute(Check("kept")).ToTask().ConfigureAwait(true);
        await health.Run.Execute(Check("ignored")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Check("ignored").Findings.Count == 2, "both run again").ConfigureAwait(true);

        list.Items.Select(Line).ShouldBe(["check ignored", "check kept", "b"], ignoreOrder: true);
        list.Toggles[3].Count.ShouldBe(3);
    });

    [Fact]
    public Task ARunCheckKeepsItsPlaceLineAndSelectionUntilTheWindowOpensAgainWorstFirst() => Headless.Run(async () =>
    {
        using var game = Game();
        var warns = new FakeCheck("a-warns", true, _ => new("w", [Found("only", "a")]));
        var asked = new FakeCheck("z-asked", false, _ => new("z", [Found("only", "z", HealthLevel.Problem)]));
        using var project = Open(game, warns, asked);
        var health = project.Health;
        var list = await OpenListAsync(project, 2).ConfigureAwait(true);
        list.Items.Select(Line).ShouldBe(["check a-warns", "a", "check z-asked"]);
        HealthItem[] before = [.. list.Items];
        list.Selected = before[2];
        ((CheckItem)before[2]).Text.ShouldBe(Strings.HealthNotRun);

        await health.Run.Execute(((CheckItem)before[2]).Row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => list.Items.Count == 4, "the asked check's finding").ConfigureAwait(true);

        list.Items.Take(3).ShouldBe(before);
        (list.Selected, ((CheckItem)before[2]).Text, health.Checks[0].Name).ShouldBe((before[2], "z", "p:z-asked"));
        health.List.Close();
        await health.Open.Execute(null).ToTask().ConfigureAwait(true);
        list.Items.Select(Line).ShouldBe(["check z-asked", "z", "check a-warns", "a"]);
        list.Selected.ShouldBe(list.Items[0]);
    });

    [Fact]
    public Task ACheckAskedForShowsItRunsOneAskedMeanwhileWaitsAndNeitherIsAskedTwice() => Headless.Run(async () =>
    {
        using var game = Game();
        using var gate = new SemaphoreSlim(0);
        var slow = new FakeCheck("slow", false, ask =>
        {
            gate.Wait(TestContext.Current.CancellationToken);
            return HealthResult.Ok("done slow");
        });
        var next = new FakeCheck("next", false, _ => HealthResult.Ok("done next"));
        using var project = Open(game, slow, next);
        var health = project.Health;
        var list = await OpenListAsync(project, 2).ConfigureAwait(true);
        CheckItem Item(string name) => list.Items.OfType<CheckItem>().Single(c => c.Row.Title == name);
        (Item("slow").Progress, Item("slow").CanStart).ShouldBe((CheckProgress.None, true));

        await health.Run.Execute(Item("slow").Row).ToTask().ConfigureAwait(true);
        await health.Run.Execute(Item("next").Row).ToTask().ConfigureAwait(true);
        await health.Run.Execute(Item("next").Row).ToTask().ConfigureAwait(true);
        (Item("slow").Progress, Item("slow").Text, Item("slow").CanStart).ShouldBe((CheckProgress.Running, Strings.HealthRunning, false));
        (Item("next").Progress, Item("next").Text).ShouldBe((CheckProgress.Waiting, Strings.HealthWaiting));

        list.Search = "next";
        list.Items.Count.ShouldBe(1);
        list.Search = "";
        Item("slow").Progress.ShouldBe(CheckProgress.Running);

        gate.Release();
        await Ui.Until(() => list.Items.OfType<CheckItem>().All(c => c is { Progress: CheckProgress.None, Status: null }), "both done").ConfigureAwait(true);
        (Item("slow").Text, Item("next").Text, slow.Runs, next.Runs).ShouldBe(("done slow", "done next", 1, 1));
    });

    [Fact]
    public Task ABadgeListsItsLayersFindingsAloneUntilShowAll() => Headless.Run(async () =>
    {
        using var game = Game();
        var layer = new Finding(HealthLevel.Info, "l", new PatcherText("On the layer"), [new LayerSubject(Project.FirstLayer)]);
        using var project = Open(game, new FakeCheck("mixed", true, _ => new("m", [Found("l", "a"), layer])), new FakeCheck("fine", true, _ => HealthResult.Ok("ok")));
        var list = await OpenListAsync(project, 2).ConfigureAwait(true);
        list.Search = "nothing has this";
        (list.Items.Count, list.NoneListed).ShouldBe((0, true));

        await project.ShowHealthOfAsync(Project.FirstLayer).ConfigureAwait(true);

        var name = project.Session!.Project.Layers[0].Name;
        (list.Search, list.LayerText).ShouldBe(("", Formats.Format(Formats.HealthOnlyLayer, name)));
        list.Items.Select(Line).ShouldBe(["check mixed", name]);
        list.Toggles.Select(t => t.Count).ShouldBe([0, 0, 1, 0]);
        await list.ShowAll.Execute().ToTask().ConfigureAwait(true);
        (list.LayerText, list.Items.Count).ShouldBe((null, 4));
    });

    [Fact]
    public Task FindingsOfAKindAboutTheSameKeepLinesOfTheirOwn() => Headless.Run(async () =>
    {
        using var game = Game();
        using var project = Open(game, new FakeCheck("twice", true, _ => new("t", [
            new(HealthLevel.Warning, "c", new PatcherText("First"), []), new(HealthLevel.Warning, "c", new PatcherText("Second"), []), Found("c", "a"), Found("c", "a")])));
        var list = await OpenListAsync(project, 1).ConfigureAwait(true);

        list.Items.Select(Line).ShouldBe(["check twice", "First", "Second", "a", "a"]);
    });

    // a rule on a record no plugin has, which is a problem of the project
    private static AddRule Gone(uint id) => new(new Edit(new FormKey(ModKey.FromFileName("Missing.esp"), 0x800 + id), new SetName("X")));

    private static SkyrimMo2 Game()
    {
        var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plain");
        return game;
    }

    private static ProjectViewModel Open(SkyrimMo2 game, params FakeCheck[] checks) => ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [], checks: checks)]);

    private static Finding Found(string code, string mod, HealthLevel level = HealthLevel.Warning) => new(level, code, new PatcherText($"Text of {mod}"), [new ModSubject(mod)]);

    private static async Task<HealthListViewModel> OpenListAsync(ProjectViewModel project, int checks)
    {
        await Ui.Until(() => project.Health.Checks.Count == checks, "the checks", () => project.Health.Message ?? "").ConfigureAwait(true);
        await project.Health.Open.Execute(null).ToTask().ConfigureAwait(true);
        return project.Health.List;
    }

    private static IEnumerable<HealthGroupItem> Groups(HealthListViewModel list) => list.Items.OfType<HealthGroupItem>();

    private static string Line(HealthItem item) => item switch
    {
        CheckItem check => $"check {check.Row.Title}",
        KindItem kind => $"kind {kind.Title} {kind.Count}",
        FindingItem { Row: var row } => row.Covered is { } covered ? $"{row.Label} +{covered}" : row.Label,
        UnusedItem unused => $"unused {unused.Row.Text}",
        _ => "unused",
    };
}
