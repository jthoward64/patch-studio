// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Health;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Health;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Sources;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Health;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class PrecombinedReferencesTests
{
    [Fact]
    public Task ReferencesInAPrecombinedMeshAreMarkedWhereTheyAreChangedAndTheirEditsAreAProblem() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);
        using var project = ProjectSetup.Open(Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))), kind: "Static");
        await Ui.Until(() => project.Records?.Rows.Any(r => r.Record.FormKey == hall.Barrel) == true, "the barrel to be listed").ConfigureAwait(true);
        var references = project.References!;
        references.IsShown = true;
        ProjectSetup.Select(project, project.Records!.Rows.Single(r => r.Record.FormKey == hall.Barrel));

        await Ui.Until(() => references.Rows.Count == 7, "the barrels placed").ConfigureAwait(true);
        references.Rows.Where(r => r.Precombined).Select(r => r.Reference.Reference).ShouldBe(hall.Baked, ignoreOrder: true);
        references.Warning.ShouldBe(Formats.Format(Formats.PrecombinedReferences, 4, 7));
        ProjectProblems.Of(project.Session!).ShouldBeEmpty();

        references.SelectedRows = [.. references.Rows.Where(r => r.Precombined || r.Reference.Reference == hall.Loose)];
        await references.Disable.Execute().ToTask().ConfigureAwait(true);

        var finding = ProjectProblems.Of(project.Session!).ShouldHaveSingleItem().Finding;
        finding.Problem.ShouldBeOfType<PrecombinedEdits>().References.ShouldBe(hall.Baked, ignoreOrder: true);
        ProblemText.Of(finding.Problem).ShouldBe(Formats.Format(Formats.ProblemPrecombinedEdits, 4, 1));
        ProblemKindText.Of(finding.Code).ShouldBe(Strings.HealthKindPrecombinedEdits);
    });

    [Fact]
    public Task TheWarningsGoOnceAPrevisLayerBuiltTheCellAgain() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);
        using var project = ProjectSetup.Open(Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))), kind: "Static");
        await Ui.Until(() => project.Records?.Rows.Any(r => r.Record.FormKey == hall.Barrel) == true, "the barrel to be listed").ConfigureAwait(true);
        project.PrevisCache = tree.Path("cache");
        using var asking = project.AskPrevis.RegisterHandler(context => context.SetOutput(true));
        var references = project.References!;
        references.IsShown = true;
        ProjectSetup.Select(project, project.Records!.Rows.Single(r => r.Record.FormKey == hall.Barrel));
        await Ui.Until(() => references.Rows.Count == 7, "the barrels placed").ConfigureAwait(true);
        references.SelectedRows = [.. references.Rows.Where(r => r.Precombined)];
        await references.Disable.Execute().ToTask().ConfigureAwait(true);
        ProjectProblems.Of(project.Session!).ShouldHaveSingleItem().Finding.Action.ShouldBe(new AddToolLayer(ToolKind.Previsibine));

        await project.Layers.AddPrevis.Execute().ToTask().ConfigureAwait(true);
        if (project.Problems.Any(p => p.Contains("no GPU", StringComparison.Ordinal)))
        {
            Assert.Skip(string.Join("; ", project.Problems));
        }

        ProjectProblems.Of(project.Session!).ShouldBeEmpty();
        await Ui.Until(() => references.Warning is null && references.Rows.Count == 7 && !references.Rows.Any(r => r.Precombined), "the warnings to go").ConfigureAwait(true);
    });

    [Fact]
    public Task TheRecordCardSaysAReferenceIsInAPrecombinedMeshOnlyWhenItIs() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var hall = PrecombinedHall.In(tree);
        using var project = ProjectSetup.Open(Modlist.Discovered(new GameDataFolder(GameRelease.Fallout4, tree.Path("game"), tree.Path("plugins.txt"))), kind: "Static");
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        var index = await project.Session!.Records.ReferencesAsync().ConfigureAwait(true);
        async Task<string?> Warning(params Mutagen.Bethesda.Plugins.FormKey[] shown)
        {
            var kind = project.Session!.Records.PlacedKind("PlacedObject");
            var card = project.Keep(new([.. shown.Select(r => new ViewModels.Projects.RecordRowViewModel(kind, index.Find(r)!.Summary, new Dictionary<int, string>()))])).Traits.Record;
            await Ui.Until(() => card.Links.Any(l => l.Link == RecordLink.BaseObject && l.Applies), "the references' fields").ConfigureAwait(true);
            return card.Warning;
        }

        (await Warning(hall.Baked[0]).ConfigureAwait(true)).ShouldBe(Strings.PrecombinedReference);
        (await Warning(hall.Baked[0], hall.Baked[1], hall.Loose).ConfigureAwait(true)).ShouldBe(Formats.Format(Formats.PrecombinedReferences, 2, 3));
        (await Warning(hall.Loose, hall.Newer).ConfigureAwait(true)).ShouldBeNull();
    });
}
