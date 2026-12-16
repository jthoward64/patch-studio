// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Import;
using Shouldly;

namespace PatchStudio.Tests.Import;

public sealed class PatcherImportViewModelTests
{
    private static readonly FormKey Plate = new(ModKey.FromFileName("Armory.esp"), 0x800);

    [Fact]
    public Task ImportingBringsEveryEditInAsOneStepAndListsWhatWasSkipped() => Headless.Run(async () =>
    {
        Edit[] edits = [new(Plate, new SetField(RecordField.Weight, 45)), new(Plate, new SetField(RecordField.Value, 90))];
        List<IReadOnlyList<ProjectAction>> steps = [];
        var import = new PatcherImportViewModel(new Importer(() => new ImportedEdits(edits, ["no slot for the cape"])), Step, step =>
        {
            steps.Add(step.Actions);
            return Task.CompletedTask;
        });

        await import.Import.Execute().ToTask().ConfigureAwait(true);

        steps.ShouldHaveSingleItem().Cast<AddRule>().Select(a => a.Rule).ShouldBe(edits.Select(Rule.For));
        import.Result.ShouldBe(Formats.Format(Formats.PatcherImportDone, 2));
        import.Skipped.ShouldBe(["no slot for the cape"]);
        await Ui.Until(() => !import.Working, "the import to end").ConfigureAwait(true);
    });

    [Fact]
    public Task AnImporterThatFailsSaysWhyAndBringsNothingIn() => Headless.Run(async () =>
    {
        List<IReadOnlyList<ProjectAction>> steps = [];
        var import = new PatcherImportViewModel(new Importer(() => throw new InvalidOperationException("the mod's file is gone")), Step, step =>
        {
            steps.Add(step.Actions);
            return Task.CompletedTask;
        });

        await import.Import.Execute().ToTask().ConfigureAwait(true);

        steps.ShouldBeEmpty();
        import.Result.ShouldNotBeNull().ShouldContain("the mod's file is gone");
        import.Skipped.ShouldBeEmpty();
    });

    [Fact]
    public Task AStepThatFailsSaysWhyAndLeavesNoSkippedListFromBefore() => Headless.Run(async () =>
    {
        var fail = false;
        var import = new PatcherImportViewModel(new Importer(() => new ImportedEdits([new(Plate, new SetField(RecordField.Weight, 45))], ["no slot for the cape"])), Step,
            _ => fail ? Task.FromException(new InvalidOperationException("the project is read-only")) : Task.CompletedTask);
        await import.Import.Execute().ToTask().ConfigureAwait(true);
        import.Skipped.ShouldNotBeEmpty();
        fail = true;

        await Should.ThrowAsync<InvalidOperationException>(import.Import.Execute().ToTask()).ConfigureAwait(true);

        await Ui.Until(() => import.Result == "the project is read-only", "the failure to show", () => $"{import.Result}").ConfigureAwait(true);
        import.Skipped.ShouldBeEmpty();
        await Ui.Until(() => !import.Working, "the import to end").ConfigureAwait(true);
    });

    private static GeneratedStep Step(Core.Import.ImportResult imported) =>
        new("Capes", Core.Export.EspWriter.Id, LayerRun.Imported("import:x", new Dictionary<string, object>()), imported.Actions);

    private sealed class Importer(Func<ImportedEdits> import) : IImporter
    {
        public ImporterInfo Info { get; } = new("Capes");

        public ImportedEdits Import() => import();
    }
}
