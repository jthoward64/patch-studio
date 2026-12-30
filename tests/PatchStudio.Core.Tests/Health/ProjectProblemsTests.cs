// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using Shouldly;

namespace PatchStudio.Core.Tests.Health;

/// <summary>Each standing problem described as a finding: where it is, its level, what it is about and its fix.</summary>
public sealed class ProjectProblemsTests
{
    private static readonly ModKey Theirs = ModKey.FromFileName("Theirs.esp");
    private static readonly FormKey Boots = FormKey.Factory("000801:Theirs.esp");

    [Fact]
    public void EachKindIsDescribedWithItsAreaLevelSubjectsAndFix()
    {
        var writer = new WriterInfo("esp", "Plugin");
        var installed = new Rule(new FormIs(Boots), [], new RuleSource("SKSE/Plugins/SkyPatcher/npc/Armory.ini", 33));
        var own = new Rule(new FormIs(Boots), []);
        LayerSupersedes supersedes = new("Imports", [
            new Superseded(SupersededKind.Plugin, "Theirs.esp", SupersededReason.Imported) { Mod = "Their Mod" },
            new Superseded(SupersededKind.File, "SKSE/Plugins/x.ini", SupersededReason.Imported) { Mod = "Their Mod" }], 4);

        Expect(new PatcherNotOpened("Broken", new PatcherText("no")), null, ProblemArea.Patchers, HealthLevel.Problem, nameof(PatcherNotOpened), [], null);
        Expect(new FrameworkLinesUnread("SPID", UnreadKind.Unsupported, [new(UnreadKind.Unsupported, "a", [new("x_DISTR.ini", 1), new("x_DISTR.ini", 2)]), new(UnreadKind.Unsupported, "b", [new("X_distr.ini", 2)])]), null, ProblemArea.Frameworks, HealthLevel.Warning, "FrameworkLinesUnread.Unsupported", [new FileSubject("x_DISTR.ini")], null);
        Expect(new FrameworkLinesUnread("SPID", UnreadKind.Failing, [new(UnreadKind.Unsupported, "a", [new("x_DISTR.ini", 1), new("x_DISTR.ini", 2)]), new(UnreadKind.Unsupported, "b", [new("X_distr.ini", 2)])]), null, ProblemArea.Frameworks, HealthLevel.Warning, "FrameworkLinesUnread.Failing", [new FileSubject("x_DISTR.ini")], null);
        Expect(new FrameworkLinesUnread("SPID", UnreadKind.Random, [new(UnreadKind.Unsupported, "a", [new("x_DISTR.ini", 1), new("x_DISTR.ini", 2)]), new(UnreadKind.Unsupported, "b", [new("X_distr.ini", 2)])]), null, ProblemArea.Frameworks, HealthLevel.Info, "FrameworkLinesUnread.Random", [new FileSubject("x_DISTR.ini")], null);
        Expect(new FrameworkLinesUnread("SPID", UnreadKind.Skipped, [new(UnreadKind.Unsupported, "a", [new("x_DISTR.ini", 1), new("x_DISTR.ini", 2)]), new(UnreadKind.Unsupported, "b", [new("X_distr.ini", 2)])]), null, ProblemArea.Frameworks, HealthLevel.Info, "FrameworkLinesUnread.Skipped", [new FileSubject("x_DISTR.ini")], null);
        Expect(new PluginsAfterProject(ModKey.FromFileName("Output.esp"), [Theirs]), null, ProblemArea.Output, HealthLevel.Problem, nameof(PluginsAfterProject), [new PluginSubject(Theirs)], null);
        Expect(supersedes, "l1", ProblemArea.Layers, HealthLevel.Problem, "LayerSupersedes.Imported",
            [new LayerSubject("l1"), new PluginSubject(Theirs), new ModSubject("Their Mod"), new FileSubject("SKSE/Plugins/x.ini")], null);
        Expect(new LayerCannotExpress("Mine", writer, []), "l2", ProblemArea.Layers, HealthLevel.Problem, nameof(LayerCannotExpress), [new LayerSubject("l2")], null);
        Expect(new WriterFailed(writer, new PatcherText("no")), "l3", ProblemArea.Layers, HealthLevel.Problem, nameof(WriterFailed), [new LayerSubject("l3")], null);
        Expect(new WrittenFilesDiffer("Mine", ["a.ini"]), "l4", ProblemArea.Layers, HealthLevel.Warning, nameof(WrittenFilesDiffer), [new LayerSubject("l4"), new FileSubject("a.ini")], null);
        Expect(new RecordGone(Boots) { Rule = installed }, null, ProblemArea.Rules, HealthLevel.Warning, nameof(RecordGone),
            [new FileSubject("SKSE/Plugins/SkyPatcher/npc/Armory.ini")], new RemoveRule(installed));
        Expect(new RuleWithoutTargets { Rule = own }, null, ProblemArea.Rules, HealthLevel.Warning, nameof(RuleWithoutTargets), [], new RemoveRule(own));
        Expect(new CannotCreate(Boots, "Mine", "Armor"), null, ProblemArea.Records, HealthLevel.Problem, nameof(CannotCreate), [new RecordSubject(Boots, "Armor")], null);
        Expect(new TraitsFailed("Kid", Boots, "Armor", new PatcherText("no")), null, ProblemArea.Records, HealthLevel.Problem, nameof(TraitsFailed), [new RecordSubject(Boots, "Armor")], null);
        Expect(new PrecombinedEdits([Boots], 1), null, ProblemArea.Records, HealthLevel.Warning, nameof(PrecombinedEdits), [new RecordSubject(Boots, "PlacedObject")], null);
        Expect(new CellsSkipped("Previs", [Boots], [Theirs]), "l5", ProblemArea.Layers, HealthLevel.Warning, nameof(CellsSkipped), [new LayerSubject("l5"), new RecordSubject(Boots, "Cell")], null);
        Expect(new TraitMissing("gone:trait"), null, ProblemArea.Records, HealthLevel.Warning, nameof(TraitMissing), [], null);
    }

    private static void Expect(Problem problem, string? layer, ProblemArea area, HealthLevel level, string code, Subject[] subjects, FindingAction? action) =>
        ProjectProblems.Of(problem, layer).ShouldBe(new ProjectProblem(area, new Finding(level, code, problem, subjects, action)));
}
