// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Export;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Export;
using Shouldly;

namespace PatchStudio.Tests.Export;

public sealed class ExportViewModelTests
{
    [Fact]
    public Task WithNothingChangedThePlanSaysSoAndExportStaysOff() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        Plate(game);
        var session = Open(game);
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out");
        var canExport = true;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        await Ui.Until(() => export.Plan.Lines.Count > 0, "the plan").ConfigureAwait(true);

        export.Plan.Lines.ShouldBe([Strings.ExportNothing]);
        export.Plan.CanWrite.ShouldBeFalse();
        canExport.ShouldBeFalse();
    });

    [Fact]
    public Task AFolderHoldingFilesNoExportWroteWarnsAndKeepsExportOffUntilAZipIsChosen() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        game.Tree.File("theirs/Theirs.esp", "their plugin");
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("theirs"), "Out");
        var canExport = true;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);
        await Ui.Until(() => export.Plan.CanWrite, "the plan").ConfigureAwait(true);

        export.Warning.ShouldBe(Strings.ExportFolderForeign);
        canExport.ShouldBeFalse();
        export.Zip = true;
        await Ui.Until(() => canExport, "export to come on for a zip").ConfigureAwait(true);
        export.Warning.ShouldBeNull();
    });

    [Fact]
    public Task TheDialogShowsItIsWorkingWhileThePlanTheConflictCheckAndAnExportRun() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out");
        var firstCheck = export.Conflicts;
        var working = new List<bool>();
        using var watch = export.WhenAnyValue(e => e.Working).Subscribe(working.Add);

        await Ui.Until(() => export.Plan.CanWrite && !ReferenceEquals(export.Conflicts, firstCheck) && !export.Working, "the plan and the check").ConfigureAwait(true);
        working.ShouldContain(true);
        working.Clear();
        await export.Export.Execute().ToTask().ConfigureAwait(true);
        // the command reports it is running on the UI thread's queue, which can lag the export itself
        await Ui.Until(() => working.Contains(true) && !export.Working, "the export to show it was working, then finish").ConfigureAwait(true);

        export.Result.ShouldNotBeNull();
    });

    [Fact]
    public Task APluginExportPreviewsAndWritesThePluginWithTheProjectsKeywords() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        export.Format.ShouldBe(ExportFormat.Plugin);
        await Ui.Until(() => canExport, "export to be ready", () => $"plan [{string.Join(" | ", export.Plan.Lines)}], warning {export.Warning}").ConfigureAwait(true);
        await export.Preview.Execute().ToTask().ConfigureAwait(true);
        export.Output.Select(o => o.Path).ShouldBe(["Out.esp"]);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        export.Problems.ShouldBeEmpty();
        export.Result!.ShouldContain(game.Tree.Path("out/Out.esp"));
        using var written = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        written.Armors.ShouldHaveSingleItem().Keywords!.Select(k => k.FormKey).ShouldBe([game.Keyword("ArmorHeavy")]);
    });

    [Fact]
    public Task AProjectThatTookInRuleFilesOffersToSwitchThemOffNamingTheirModsAndDoesSoByDefault() => Headless.Run(async () =>
    {
        const string Tweaks = "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini";
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Tweaks, $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:keywordsToAdd=Skyrim.esm|{game.Keyword("ArmorHeavy").ID:X}\n");
        var session = Open(game);
        var untouched = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("none"), "Out");
        session.Do(session.ImportActions([.. session.RuleFiles()]));
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        (untouched.HasTakenIn, untouched.SwitchOff).ShouldBe((false, false));
        (export.HasTakenIn, export.SwitchOff).ShouldBe((true, true));
        export.SwitchOffHint.ShouldBe(Formats.Format(Formats.ExportSwitchOffHint, 1, "Tweaks"));
        await Ui.Until(() => canExport, "export to be ready").ConfigureAwait(true);
        await export.Preview.Execute().ToTask().ConfigureAwait(true);
        export.Output.Select(o => o.Path).ShouldBe(["Out.esp", Tweaks], ignoreOrder: true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        new FileInfo(game.Tree.Path($"out/{Tweaks}")).Length.ShouldBe(0);
        export.SwitchOff = false;
        await export.Preview.Execute().ToTask().ConfigureAwait(true);
        export.Output.Select(o => o.Path).ShouldBe(["Out.esp"]);
    });

    [Fact]
    public Task UsingTheModFolderExportsUnzippedIntoAModOfTheExportsName() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        Plate(game);
        var session = Open(game);
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "My Patch") { ToPatcherConfig = true, Zip = true };

        await export.UseModFolder.Execute().ToTask().ConfigureAwait(true);

        export.Folder.ShouldBe(Path.Combine(game.Tree.Path("MO2/mods"), "My Patch"));
        export.Zip.ShouldBeFalse();
    });

    [Fact]
    public Task PatcherConfigOffersTheFormatsThatCanWriteAKindNotExportedUntilOneIsChosenAndTheProjectKeepsIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out") { ToPatcherConfig = true };

        await Ui.Until(() => export.HasChoices, "the format choices").ConfigureAwait(true);
        var choice = export.Choices.ShouldHaveSingleItem();
        choice.Label.ShouldBe(Formats.Format(Formats.ExportChoice, Strings.ExportKindAddKeyword, "Armor", 1));
        choice.Options.Select(o => o.Writer).ShouldBe([null, "kid", "skypatcher", "okt"]);
        choice.Options.Select(o => o.Description).ShouldBe([null, .. choice.Options.Skip(1).Select(o => session.Patchers.Writers.Single(w => w.Info.Id == o.Writer).Info.Description)]);
        choice.Options[1].Description.ShouldBe("A _KID.ini that adds keywords in game; KID cannot remove keywords");
        choice.Selected.ShouldBe(new FormatOption(null, Strings.ExportNotExported));
        export.Plan.Lines.ShouldBe([Formats.Format(Formats.ExportNotExportedCount, 1)]);
        export.Plan.CanWrite.ShouldBeFalse();
        choice.Selected = choice.Options.Single(o => o.Writer == "skypatcher");
        await Ui.Until(() => export.Plan.Lines.Contains(Formats.Format(Formats.ExportPlanWriter, "SkyPatcher", 1)), "the plan to follow the choice",
            () => string.Join(" | ", export.Plan.Lines)).ConfigureAwait(true);
        await export.Preview.Execute().ToTask().ConfigureAwait(true);

        session.Formats.ShouldBe(new Dictionary<EditType, string> { [new EditType(nameof(AddKeyword), "Armor")] = "skypatcher" });
        export.Output.Select(o => o.Path).ShouldBe(["SKSE/Plugins/SkyPatcher/armor/Vanilla/Armory.esp.ini"]);
        var reopened = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out") { ToPatcherConfig = true };
        await Ui.Until(() => reopened.HasChoices, "the format choices again").ConfigureAwait(true);
        reopened.Choices.ShouldHaveSingleItem().Selected.Writer.ShouldBe("skypatcher");
    });

    [Fact]
    public Task WhatAFrameworkChangesBackInGameIsSummedUpAndListedOnRequest() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher/armor/a.ini", $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:keywordsToRemove=ArmorHeavy\n");
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out");
        IReadOnlyList<ConflictGroup>? listed = null;
        using var handler = export.ShowConflicts.RegisterHandler(c =>
        {
            listed = c.Input;
            c.SetOutput(Unit.Default);
        });

        await Ui.Until(() => export.HasConflicts, "the conflicts", () => export.ConflictSummary ?? "none").ConfigureAwait(true);
        await export.ShowConflictList.Execute().ToTask().ConfigureAwait(true);

        export.ConflictSummary.ShouldBe(Formats.Format(Formats.ExportConflictCount, 1));
        var group = listed.ShouldHaveSingleItem();
        group.Header.ShouldBe(Formats.Format(Formats.ExportConflictsMod, "SkyPatcher", 1));
        var rule = group.Rules.ShouldHaveSingleItem();
        rule.Header.ShouldBe(Formats.Format(Formats.ExportConflictsRule, "SkyPatcher", "SKSE/Plugins/SkyPatcher/armor/a.ini:1"));
        rule.Changes.ShouldBe([Formats.Format(Formats.ExportConflictsChange, "Plate Cuirass", "keyword ArmorHeavy")]);
    });

    private static Armor Plate(SkyrimMo2 game)
    {
        var plate = game.Mod("Armory").Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        return plate;
    }

    private static ProjectSession Open(SkyrimMo2 game)
    {
        var modlist = game.Write();
        return SkyrimMo2.Open(modlist, new Project(modlist.Id, []));
    }
}
