// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using Shouldly;

namespace PatchStudio.Tests.Projects;

/// <summary>A saved project opens where the user left off in it, from a file of its own beside the app's settings, skipping what is gone since.</summary>
public sealed class LeftOffTests
{
    // the outfit vocabularies offered, so the Outfit view can say something of the armors
    private static readonly SessionOptions Offering = SessionOptions.Default with { OffersMissing = true };

    [Fact]
    public Task WhereTheUserLeftOffThatCannotBeRestoredIsLoggedAndTheProjectStillOpens() => Headless.Run(async () =>
    {
        using var game = Armory(out _, out _);
        using var log = LogCapture.Start();
        var files = Files();
        var path = game.Tree.Path("Armory.patchstudio");
        var file = files.PathOf(path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        // as a newer version may write it, without what this one reads
        await File.WriteAllTextAsync(file, """<leftOff xmlns="urn:patchstudio:leftoff" version="1000" />""", TestContext.Current.CancellationToken).ConfigureAwait(true);

        using var project = ProjectSetup.Open(game.Write(), path: path, leftOff: files);

        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 4, "the armors listed").ConfigureAwait(true);
        await Ui.Until(() => log.Text.Contains("Could not restore where the user left off", StringComparison.Ordinal), "the failure logged").ConfigureAwait(true);
        project.Problems.ShouldBeEmpty();
    });

    [Fact]
    public Task ReopenedAProjectComesBackWithItsRecordListTraitsTabsAndOutfitAsLeft() => Headless.Run(async () =>
    {
        using var game = Armory(out _, out var helmet);
        var modlist = game.Write();
        var files = Files();
        var path = game.Tree.Path("Armory.patchstudio");
        var first = ProjectSetup.Open(modlist, options: Offering, path: path, leftOff: files);
        await Ui.Until(() => first.Session is not null && first.Records!.Rows.Count == 4, "the armors listed").ConfigureAwait(true);
        var list = first.Records!;
        (await list.Filters.AddTypedAsync("plugin:Armory.esp", TestContext.Current.CancellationToken).ConfigureAwait(true))!.Problem.ShouldBeNull();
        (list.StackSameMeshes, list.MatchTextures, list.Search) = (true, false, "u");
        await Ui.Until(() => ProjectSetup.Listed(first).Order().SequenceEqual(["Iron Gauntlets", "Plate Cuirass"]), "the Armory's armors with a u",
            () => string.Join(", ", ProjectSetup.Listed(first))).ConfigureAwait(true);
        var (plate, gauntlets) = (Row(first, "Plate Cuirass"), Row(first, "Iron Gauntlets"));
        ProjectSetup.Select(first, gauntlets, plate);
        list.Sort = new ColumnSort("Name", Descending: true);
        list.Top = plate.Record.FormKey;
        var document = first.Document!;
        await Ui.Until(() => document.OffersOutfit && first.SelectionTraits!.Asked.Rows.Count == 3, "the Outfit view offered for both and the steel plate stacked under one").ConfigureAwait(true);
        document.ShowsOutfit = true;
        var outfit = first.Traits!.Outfit;
        outfit.ForMen = true;
        await Ui.Until(() => outfit.Sync, "synced by default, the meshes alike").ConfigureAwait(true);
        outfit.Sync = false;
        await list.KeepTraits.Execute(list.Find([helmet]).Single()).ToTask().ConfigureAwait(true);
        await Ui.Until(() => first.Kept.Count == 1, "the helmet kept").ConfigureAwait(true);
        var kept = first.Kept.Single();
        kept.Document.ShowsRules = true;
        first.CurrentTraits = kept;
        first.Dispose();

        using var reopened = ProjectSetup.Open(modlist, options: Offering, kind: null, path: path, leftOff: files);
        var records = reopened.Records!;
        await Ui.Until(() => reopened.Kept.Count == 1 && records.Rows.Count == 2, "the list and kept tab back",
            () => $"{records.Kind?.Name}, {string.Join(", ", ProjectSetup.Listed(reopened))}, {reopened.Kept.Count} kept").ConfigureAwait(true);
        records.Kind!.Name.ShouldBe("Armor");
        (records.StackSameMeshes, records.MatchTextures, records.Search, records.Sort, records.Top).ShouldBe((true, false, "u", new ColumnSort("Name", true), plate.Record.FormKey));
        records.Filters.Chips.ShouldHaveSingleItem().Values.Single().ToSaved().Key.ShouldBe("Armory.esp");
        records.SelectedRows.Select(r => r.Name).Order().ShouldBe(["Iron Gauntlets", "Plate Cuirass", "Steel Plate"]);
        records.Selected!.Name.ShouldBe("Iron Gauntlets");
        var restored = reopened.Traits!.Outfit;
        await Ui.Until(() => reopened.Document!.ShowsOutfit && !restored.Sync, "the Outfit view, unsynced", () => $"{reopened.Document!.View}, sync {restored.Sync}").ConfigureAwait(true);
        restored.ForMen.ShouldBeTrue();
        var tab = reopened.Kept.Single();
        (tab.Title, tab.Document.View).ShouldBe(("Iron Helmet", TraitsDocumentView.Rules));
        tab.Asked.Rows.Select(r => r.Record.FormKey).ShouldBe([helmet]);
        reopened.CurrentTraits.ShouldBeSameAs(tab);

        ProjectSetup.Select(reopened, records.Rows.Single(r => r.Name == "Plate Cuirass"));
        await Ui.Until(() => reopened.SelectionTraits!.Asked.Rows.Count == 2, "the plate and its stack alone selected").ConfigureAwait(true);
        await Ui.Until(() => restored.Sync, "the plate's own default sync, the kept one not fighting it").ConfigureAwait(true);
    });

    [Fact]
    public void AFilterNeedingAllItsValuesIsKeptAsOne()
    {
        var files = Files();
        var path = Path.Combine(TestTemp.Path("leftoff-all"), "Armory.patchstudio");
        SavedValue[] keywords = [new("Heavy", "Heavy"), new("Daedric", "Daedric")];
        files.Save(path, new LeftOff(
            new RecordsLeftOff("Armor", new SavedFilter("", [new SavedChip("keyword", false, keywords, All: true), new SavedChip("keyword", true, keywords)]), "", [], null, null, null),
            new TabLeftOff(TraitsDocumentView.Traits, false, false), [], null, null));

        files.Load(path)!.Records.Filter.Chips.Select(c => (c.Negated, c.All, Values: string.Join(",", c.Values.Select(v => v.Key))))
            .ShouldBe([(false, true, "Heavy,Daedric"), (true, false, "Heavy,Daedric")]);
    }

    [Fact]
    public Task RecordsAndTypesGoneSinceAreSkippedAndATabLeftWithNoneIsNotReopened() => Headless.Run(async () =>
    {
        using var game = Armory(out var plate, out _);
        var modlist = game.Write();
        var files = Files();
        var path = game.Tree.Path("Armory.patchstudio");
        var gone = FormKey.Factory("000ABC:Gone.esp");
        var none = new TabLeftOff(TraitsDocumentView.Traits, false, false);
        files.Save(path, new LeftOff(
            new RecordsLeftOff("Armor", new SavedFilter("", []), "", [gone, plate], gone, gone, null),
            none,
            [new KeptLeftOff("Armor", [gone], none), new KeptLeftOff("NoSuchType", [plate], none), new KeptLeftOff("Armor", [gone, plate], new TabLeftOff(TraitsDocumentView.Edits, false, false))],
            2,
            "gone"));

        using var project = ProjectSetup.Open(modlist, kind: null, path: path, leftOff: files);
        var records = project.Records!;
        await Ui.Until(() => project.Kept.Count == 1 && records.SelectedRows.Count == 1, "the plate selected and kept", () => $"{project.Kept.Count} kept").ConfigureAwait(true);

        records.Selected!.Name.ShouldBe("Plate Cuirass");
        records.Rows.Count.ShouldBe(4);
        project.Session!.ActiveLayer.ShouldBe(Project.FirstLayer);
        var tab = project.Kept.Single();
        (tab.Title, tab.Document.View).ShouldBe(("Plate Cuirass", TraitsDocumentView.Edits));
        project.CurrentTraits.ShouldBeSameAs(tab);
    });

    [Fact]
    public Task AnUnreadableFileOpensAsNewAndIsWrittenAgainAsTheUserWorks() => Headless.Run(async () =>
    {
        using var game = Armory(out _, out _);
        var modlist = game.Write();
        var files = Files();
        var path = game.Tree.Path("Armory.patchstudio");
        Directory.CreateDirectory(Path.GetDirectoryName(files.PathOf(path))!);
        await File.WriteAllTextAsync(files.PathOf(path), "<leftOff version=\"0\"", TestContext.Current.CancellationToken).ConfigureAwait(true);

        var project = ProjectSetup.Open(modlist, kind: null, path: path, leftOff: files);
        await Ui.Until(() => project.Session is not null && project.Records!.Kinds.Count > 0, "the project open").ConfigureAwait(true);
        var records = project.Records!;
        records.Kind.ShouldBeNull();
        (records.Search, project.Kept.Count, project.Document!.View).ShouldBe(("", 0, TraitsDocumentView.Traits));
        records.Search = "plate";
        await Ui.Until(() => files.Load(path)?.Records.Search == "plate", "kept while the project is open").ConfigureAwait(true);
        project.Dispose();

        files.Load(path)!.Records.Search.ShouldBe("plate");
    });

    [Fact]
    public Task TheActiveLayerComesBackAsLeftWithoutAnUndoStepOrAnUnsavedChangeEvenInAReadOnlyProject() => Headless.Run(async () =>
    {
        using var game = Armory(out _, out _);
        var modlist = game.Write();
        var files = Files();
        var path = game.Tree.Path("Armory.patchstudio");
        var two = LayerOperations.Add(Project.New("Test", null), new RulesLayer("top", "Top", EspWriter.Id), null);
        using (var first = ProjectSetup.Open(modlist, path: path, leftOff: files, readOnly: true, project: two))
        {
            await Ui.Until(() => first.Session is not null && first.Records!.Rows.Count == 4, "the armors listed").ConfigureAwait(true);
            first.Session!.ActiveLayer.ShouldBe("top");
            await first.ActivateAsync(Project.FirstLayer).ConfigureAwait(true);
            (first.Session.ActiveLayer, first.IsDirty, first.CanUndo).ShouldBe((Project.FirstLayer, false, false));
            await Ui.Until(() => files.Load(path)?.Layer == Project.FirstLayer, "kept while the project is open").ConfigureAwait(true);
        }

        using var reopened = ProjectSetup.Open(modlist, kind: null, path: path, leftOff: files, project: two);
        await Ui.Until(() => reopened.Session?.ActiveLayer == Project.FirstLayer, "the lower layer active again").ConfigureAwait(true);
        (reopened.IsDirty, reopened.CanUndo).ShouldBe((false, false));
    });

    [Fact]
    public Task EachProjectKeepsAFileOfItsOwn() => Headless.Run(async () =>
    {
        using var game = Armory(out _, out _);
        var modlist = game.Write();
        var files = Files();
        var (one, other) = (game.Tree.Path("One.patchstudio"), game.Tree.Path("Other.patchstudio"));
        files.PathOf(one).ShouldNotBe(files.PathOf(other));
        files.PathOf(one).ShouldBe(files.PathOf(Path.Combine(game.Tree.Path(""), ".", "One.patchstudio")));

        foreach (var (path, search) in new[] { (one, "iron"), (other, "plate") })
        {
            using var project = ProjectSetup.Open(modlist, path: path, leftOff: files);
            await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 4, "the armors listed").ConfigureAwait(true);
            project.Records!.Search = search;
        }

        (files.Load(one)!.Records.Search, files.Load(other)!.Records.Search).ShouldBe(("iron", "plate"));
        Directory.GetFiles(Path.GetDirectoryName(files.PathOf(one))!).Order().ShouldBe(new[] { files.PathOf(one), files.PathOf(other) }.Order());
    });

    private static LeftOffFiles Files() => new(TestTemp.Path("leftoff"));

    // the plate and the steel plate share meshes
    private static SkyrimMo2 Armory(out FormKey plateKey, out FormKey helmetKey)
    {
        var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var addon = armory.ArmorAddons.AddNew("PlateAA");
        addon.WorldModel = new Mutagen.Bethesda.Plugins.Records.GenderedItem<Mutagen.Bethesda.Skyrim.Model?>(
            new Mutagen.Bethesda.Skyrim.Model { File = "armor/plate.nif" }, new Mutagen.Bethesda.Skyrim.Model { File = "armor/plate.nif" });
        var plate = armory.Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        plate.Armature.Add(addon);
        armory.Armors.AddNew("IronGauntlets").Name = "Iron Gauntlets";
        var helmet = armory.Armors.AddNew("IronHelmet");
        helmet.Name = "Iron Helmet";
        (plateKey, helmetKey) = (plate.FormKey, helmet.FormKey);
        var steel = game.Mod("Smithy").Armors.AddNew("SteelPlate");
        steel.Name = "Steel Plate";
        steel.Armature.Add(addon);
        return game;
    }

    private static RecordRowViewModel Row(ProjectViewModel project, string name) => project.Records!.Rows.Single(r => r.Name == name);
}
