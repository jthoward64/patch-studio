// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Export;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Tests.Tools;
using PatchStudio.Tools;
using Shouldly;

namespace PatchStudio.Core.Tests.Health;

public sealed class SessionProjectViewTests
{
    private static readonly FormKey Boots = new(ModKey.FromFileName("Base.esm"), 0x800);
    private static readonly FormKey Gone = new(ModKey.FromFileName("Base.esm"), 0xFFF);

    [Fact]
    public void ShowsEveryLayerInGameOrderWithWhatMadeItAndTheProjectsProblemsAndStalenessAsTheSessionHasThemWhenRead()
    {
        using var tree = new TempTree();
        var ran = ToolProjects.Ran(tree, new ToolReads(false, [], ["Meshes"]));
        var rule = new Rule(new AnyOf([new FormIs(Boots), new FormIs(Gone)]), [new SetName("X")]);
        var project = ran with
        {
            Layers =
            [
                .. ran.Layers.Select(l => l.Id == Project.FirstLayer ? l with { Rules = [rule] } : l),
                new RulesLayer("off", "Off", EspWriter.Id),
                new RulesLayer("b", "BodySlide", EspWriter.Id) { Settings = OutfitChoices.None },
                new RulesLayer("p", "Pandora", EspWriter.Id) { Settings = BehaviorPatching.Default },
            ],
            Stack = [.. ran.Stack, new LayerItem("off", Enabled: false), new LayerItem("b"), new LayerItem("p")],
        };
        var session = ToolProjects.Open(tree, project);
        var view = new SessionProjectView(session);

        view.Layers.ShouldBe(
        [
            new ProjectLayer(Project.FirstLayer, ran.Layers[0].Name, EspWriter.Id, Enabled: true),
            new ProjectLayer("t", ran.Layers.Single(l => l.Id == "t").Name, EspWriter.Id, Enabled: true, GeneratorKind.Tool, ToolKind.Custom),
            new ProjectLayer("off", "Off", EspWriter.Id, Enabled: false),
            new ProjectLayer("b", "BodySlide", EspWriter.Id, Enabled: true, GeneratorKind.Tool, ToolKind.BodySlide),
            new ProjectLayer("p", "Pandora", EspWriter.Id, Enabled: true, GeneratorKind.Tool, ToolKind.Pandora),
        ]);
        view.Problems.ShouldBe([new ProjectProblem(ProblemArea.Rules, new Finding(HealthLevel.Warning, nameof(RecordGone), new RecordGone(Gone) { Rule = rule }, [], new Contract.Health.RemoveRule(rule)))]);
        view.Layers.Select(l => view.StalenessOf(l.Id).Stale).ShouldAllBe(stale => !stale);

        session.AddLayer(id => new RulesLayer(id, "Added", EspWriter.Id));
        view.Layers.ShouldContain(l => l.Name == "Added");

        var mesh = tree.Path($"{ToolProjects.Mods}/Base/meshes/deep/a.nif");
        File.SetLastWriteTimeUtc(mesh, File.GetLastWriteTimeUtc(mesh).AddSeconds(1));
        var reopened = new SessionProjectView(ToolProjects.Open(tree, project));

        reopened.StalenessOf("t").ShouldBe(new Staleness([StaleReason.Files]));
        reopened.StalenessOf(Project.FirstLayer).ShouldBe(Staleness.Fresh);
    }
}
