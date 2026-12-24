// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Rules;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Import;
using Shouldly;

namespace PatchStudio.Tests.Import;

public sealed class ImportViewModelTests
{
    [Fact]
    public Task ImportingAPatchPluginAddsItsChangesAsOneUndoStepAndSaysWhatItCarried() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorLight");
        var armory = game.Mod("Armory");
        var plate = armory.Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.Weight = 30;
        plate.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorLight"))];
        var chest = armory.Containers.AddNew("Chest");
        chest.Items = [new ContainerEntry { Item = new ContainerItem { Item = plate.ToLink<IItemGetter>(), Count = 1 } }];
        var patch = game.Mod("Patch");
        var over = patch.Armors.GetOrAddAsOverride(plate);
        over.Keywords = [new FormLink<IKeywordGetter>(game.Keyword("ArmorHeavy"))];
        over.Weight = 45;
        patch.Containers.GetOrAddAsOverride(chest).Items![0].Item.Count = 5;
        patch.Keywords.AddNew("PatchOwnKeyword");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project to open").ConfigureAwait(true);
        var import = new ImportViewModel(project.Session!, project.GenerateAsync);
        var canImport = true;
        using var watch = import.Import.CanExecute.Subscribe(c => canImport = c);

        import.Search = "patch";
        import.Plugins.ShouldBe([patch.ModKey]);
        canImport.ShouldBeFalse();
        import.Selected = patch.ModKey;
        await import.Import.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.IsDirty, "the imported changes").ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).OfType<CreateRecord>().ShouldHaveSingleItem().EditorId.ShouldBe("PatchOwnKeyword");
        project.Project.Actions(TestOrder.Plain).OfType<AddRule>().Select(a => a.Rule).ShouldBe(
        new Edit[]
        {
            new(plate.FormKey, new AddKeyword(new KeywordForm(game.Keyword("ArmorHeavy")))),
            new(plate.FormKey, new RemoveKeyword(new KeywordForm(game.Keyword("ArmorLight")))),
            new(plate.FormKey, new SetField(RecordField.Weight, 45)),
        }.Select(Rule.For), ignoreOrder: true);
        import.Result.ShouldNotBeNull();
        import.Carried.ShouldBe(["Container changed entries (records: 1)"]);
        import.HasCarried.ShouldBeTrue();
        project.Session!.LayerProblems.Select(p => p.Problem).OfType<LayerSupersedes>().ShouldHaveSingleItem().Items
            .ShouldBe([new Superseded(SupersededKind.Plugin, patch.ModKey.FileName.String, SupersededReason.Imported) { Mod = "Patch" }]);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !project.IsDirty, "the import to be undone").ConfigureAwait(true);
        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
    });
}
