// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Health;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Health;
using Shouldly;

namespace PatchStudio.Tests.Health;

/// <summary>The Health Checks panel over an open project: its lines, acknowledging, running and fixing.</summary>
public sealed class HealthViewModelTests
{
    [Fact]
    public Task ListsChecksWorstFirstAndAcknowledgingTakesFindingsOutOfTheLevelUntilUndone() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plain = game.Mod("Armory").Armors.AddNew("Plain");
        plain.Name = "Plain";
        var worn = new Finding(HealthLevel.Problem, "worn", new PatcherText("Worn wrong"), [new RecordSubject(plain.FormKey, "Armor")], new OpenRecord(plain.FormKey, "Armor"));
        var slots = new Finding(HealthLevel.Warning, "slots", new PatcherText("Slots"), [new PluginSubject(ModKey.FromFileName("Armory.esp"))]);
        var live = new FakeCheck("live", live: true, _ => new HealthResult("Two things", [slots, worn]));
        var asked = new FakeCheck("asked", live: false, _ => HealthResult.Ok("Fine"));
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [], checks: [live, asked])]);
        await Ui.Until(() => project.Records?.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        var health = project.Health;
        var worsened = 0;
        using var counting = health.Worsened.Subscribe(_ => worsened++);
        await Ui.Until(() => health.Worst == HealthLevel.Problem, "the live check's findings", () => health.Message ?? "").ConfigureAwait(true);
        worsened = 0;
        Task Level(HealthLevel level) => Ui.Until(() => health.Worst == level, $"the level {level}", () => health.Message ?? "");
        FindingRowViewModel Row(string code) => health.Checks[0].Findings.Single(f => f.Finding.Code == code);

        health.Checks.Select(c => (c.Name, c.Glyph, c.Text, c.CanRun)).ShouldBe([("p:live", "✕", "Two things", false), ("p:asked", "✓", Strings.HealthNotRun, true)]);
        health.Checks[0].Findings.Select(f => (f.Finding.Code, f.Glyph, f.Text, f.Details, f.ActionText)).ShouldBe(
            [("worn", "✕", "Worn wrong", "Plain", Strings.HealthActionOpenRecord), ("slots", "⚠", "Slots", "Armory.esp", null)]);
        health.Empty.ShouldBeNull();
        (health.Glyph, health.IsProblem, health.Summary, health.IsFlashing).ShouldBe(
            ("✕", true, Punctuation.Labeled(Strings.PanelHealth, Strings.HealthLevelProblem), true));

        await health.Acknowledge.Execute(Row("worn")).ToTask().ConfigureAwait(true);
        await Level(HealthLevel.Warning).ConfigureAwait(true);
        health.Checks[0].Findings.Select(f => (f.Finding.Code, f.IsAcknowledged)).ShouldBe([("slots", false), ("worn", true)]);
        await health.AcknowledgeKind.Execute(Row("slots")).ToTask().ConfigureAwait(true);
        await Level(HealthLevel.Ok).ConfigureAwait(true);
        (health.Glyph, health.IsOk).ShouldBe(("✓", true));
        await Ui.Until(() => !health.IsFlashing, "the flash over").ConfigureAwait(true);
        project.Session!.Project.Acknowledged.Count.ShouldBe(2);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Level(HealthLevel.Warning).ConfigureAwait(true);
        await health.Unacknowledge.Execute(Row("worn")).ToTask().ConfigureAwait(true);
        await Level(HealthLevel.Problem).ConfigureAwait(true);
        // from ok back to worth a look on undo, then to wrong
        worsened.ShouldBe(2);

        await project.Act.Execute([new SetFlag(FlagKind.Suspect, [plain.FormKey])]).ToTask().ConfigureAwait(true);
        await health.Run.Execute(health.Checks.Single(c => c.Name == "p:asked")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => health.Checks.Single(c => c.Name == "p:asked").Text == "Fine", "the asked check run").ConfigureAwait(true);
        (live.Runs, asked.Runs).ShouldBe((1, 1));

        await health.CarryOut.Execute(Row("worn")).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Records!.Selected?.Record.FormKey == plain.FormKey, "the armor opened").ConfigureAwait(true);

        await project.Act.Execute([new AcknowledgeFindings([new CheckAcknowledged("q:gone")])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => health.Unused.Count == 1, "the unused acknowledgement").ConfigureAwait(true);
        health.Unused[0].Text.ShouldBe(Formats.Format(Formats.HealthUnusedCheck, "q:gone"));
        await health.Forget.Execute(health.Unused[0]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => health.Unused.Count == 0, "the acknowledgement forgotten").ConfigureAwait(true);
        project.Session!.Project.Acknowledged.ShouldBeEmpty();
        health.Message.ShouldBeNull();
    });

    [Fact]
    public Task SaysWhenNoPatcherHasChecks() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [])]);
        await Ui.Until(() => project.Health.Empty is not null, "the panel read").ConfigureAwait(true);
        (project.Health.Empty, project.Health.Worst, project.Health.Checks.Count).ShouldBe((Strings.HealthNoChecks, HealthLevel.Ok, 0));
    });
}
