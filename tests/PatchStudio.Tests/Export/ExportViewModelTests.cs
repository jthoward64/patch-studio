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
        export.ShowPreview = true;
        await Previewed(export, ["Out.esp"]).ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        export.Problems.ShouldBeEmpty();
        export.Result.ShouldBe(Formats.Format(Formats.ExportDone, 2, game.Tree.Path("out")));
        using var written = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        written.Armors.ShouldHaveSingleItem().Keywords!.Select(k => k.FormKey).ShouldBe([game.Keyword("ArmorHeavy")]);
    });

    [Fact]
    public void ManyModsOfTakenInFilesAreCountedInTheHintAndAllNamedInItsTip()
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        string[] mods = ["A", "B", "C", "D", "E"];
        foreach (var mod in mods)
        {
            game.Files(mod, $"SKSE/Plugins/SkyPatcher/armor/{mod}/vendor.ini", $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:keywordsToAdd=Skyrim.esm|{game.Keyword("ArmorHeavy").ID:X}\n");
        }
        var session = Open(game);
        session.Do(session.ImportActions([.. session.RuleFiles()]));

        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out");

        export.SwitchOffHint.ShouldBe(Formats.Format(Formats.ExportSwitchOffHint, 5, Formats.Format(Formats.EditSkippedMore, Punctuation.List("A", "B", "C"), 2)));
        export.SwitchOffMods.ShouldBe(Punctuation.List(mods));
    }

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
        export.SwitchOffMods.ShouldBe("Tweaks");
        await Ui.Until(() => canExport, "export to be ready").ConfigureAwait(true);
        export.ShowPreview = true;
        await Previewed(export, ["Out.esp", Tweaks]).ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        new FileInfo(game.Tree.Path($"out/{Tweaks}")).Length.ShouldBe(0);
        export.SwitchOff = false;
        await Previewed(export, ["Out.esp"]).ConfigureAwait(true);
    });

    [Fact]
    public Task AShownPreviewFollowsTheNameKeepingTheFileShownAndTogglingItOffHidesIt() => Headless.Run(async () =>
    {
        const string Tweaks = "SKSE/Plugins/SkyPatcher/armor/Tweaks/vendor.ini";
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableArmorPatching=1\n");
        game.Files("Tweaks", Tweaks, $"filterByArmors=Armory.esp|{plate.FormKey.ID:X}:keywordsToAdd=Skyrim.esm|{game.Keyword("ArmorHeavy").ID:X}\n");
        var session = Open(game);
        session.Do(session.ImportActions([.. session.RuleFiles()]));
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out") { ShowPreview = true };

        await Previewed(export, ["Out.esp", Tweaks]).ConfigureAwait(true);
        export.SelectedOutput = export.Output.Single(o => o.Path == Tweaks);
        export.Name = "Renamed";
        await Previewed(export, ["Renamed.esp", Tweaks]).ConfigureAwait(true);
        export.SelectedOutput!.Path.ShouldBe(Tweaks);

        export.ShowPreview = false;
        await Ui.Until(() => !export.HasOutput, "the preview to close").ConfigureAwait(true);
        export.SelectedOutput.ShouldBeNull();
    });

    private static Task Previewed(ExportViewModel export, string[] paths) =>
        Ui.Until(() => export.Output.Select(o => o.Path).Order(StringComparer.Ordinal).SequenceEqual(paths.Append("meta.ini").Order(StringComparer.Ordinal)), "the preview",
            () => string.Join(" | ", export.Output.Select(o => o.Path)));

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
        export.ShowPreview = true;
        await Previewed(export, ["SKSE/Plugins/SkyPatcher/armor/Vanilla/Armory.esp.ini"]).ConfigureAwait(true);

        session.Formats.ShouldBe(new Dictionary<EditType, string> { [new EditType(nameof(AddKeyword), "Armor")] = "skypatcher" });
        var reopened = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out") { ToPatcherConfig = true };
        await Ui.Until(() => reopened.HasChoices, "the format choices again").ConfigureAwait(true);
        reopened.Choices.ShouldHaveSingleItem().Selected.Writer.ShouldBe("skypatcher");
    });

    [Fact]
    public Task LoadingLastStartsTheNamesOfConfigFilesNamedForTheExportWithZzAndLeavesOtherNamesAlone() => Headless.Run(async () =>
    {
        const string Kid = "Vanilla - Armory.esp_KID.ini";
        const string SkyPatcher = "SKSE/Plugins/SkyPatcher/armor/Vanilla/Armory.esp.ini";
        using var game = new SkyrimMo2("ArmorHeavy");
        var plate = Plate(game);
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", [plate.FormKey])]);
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out") { ToPatcherConfig = true, ShowPreview = true };
        await Ui.Until(() => export.HasChoices, "the format choices").ConfigureAwait(true);
        var choice = export.Choices.ShouldHaveSingleItem();
        choice.Selected = choice.Options.Single(o => o.Writer == "kid");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        export.LoadLast.ShouldBeFalse();
        ExportViewModel.LoadLastHint.ShouldBe(Formats.Format(Formats.ExportLoadLastHint, "zz_"));
        await Previewed(export, [Kid]).ConfigureAwait(true);
        export.LoadLast = true;
        await Previewed(export, ["zz_" + Kid]).ConfigureAwait(true);
        await Ui.Until(() => canExport && !export.Working, "export to be ready").ConfigureAwait(true);
        await export.Export.Execute().ToTask().ConfigureAwait(true);
        export.Problems.ShouldBeEmpty();
        (await File.ReadAllLinesAsync(game.Tree.Path("out/zz_" + Kid)).ConfigureAwait(true)).ShouldContain(l => l.StartsWith("Keyword = ArmorHeavy", StringComparison.Ordinal));
        File.Exists(game.Tree.Path("out/" + Kid)).ShouldBeFalse();

        export.Choices.ShouldHaveSingleItem().Selected = export.Choices[0].Options.Single(o => o.Writer == "skypatcher");
        await Previewed(export, [SkyPatcher]).ConfigureAwait(true);
        export.ToPatcherConfig = false;
        await Previewed(export, ["Out.esp"]).ConfigureAwait(true);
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
        group.Header.ShouldBe(Punctuation.Qualified("SkyPatcher", 1));
        var rule = group.Rules.ShouldHaveSingleItem();
        rule.Header.ShouldBe(Punctuation.List("SkyPatcher", "SKSE/Plugins/SkyPatcher/armor/a.ini:1"));
        rule.Changes.ShouldBe([Punctuation.Labeled("Plate Cuirass", "keyword ArmorHeavy")]);
    });

    [Fact]
    public Task APluginExportOverTheMasterLimitSaysHowManyPluginsItNeedsAndWritesThemLightByDefault() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var armors = Enumerable.Range(1, 260).Select(i => game.Mod($"Mod{i:D3}").Armors.AddNew($"Armor{i:D3}").FormKey).ToList();
        var session = Open(game);
        session.Do([new ApplyTrait("vanilla:ArmorHeavy", armors)]);
        var export = new ExportViewModel(session, session.ChooseFormat, game.Tree.Path("out"), "Out");
        var canExport = false;
        using var watch = export.Export.CanExecute.Subscribe(c => canExport = c);

        await Ui.Until(() => canExport && export.SplitText is not null, "the plan to say a split is needed").ConfigureAwait(true);
        export.SplitText.ShouldBe(Formats.Format(Formats.ExportNeedsPlugins, 2, 261, PluginLayout.MasterLimit));
        (export.SplitPlugins, export.LightPlugins, export.AskSpread).ShouldBe((true, true, false));
        await export.Export.Execute().ToTask().ConfigureAwait(true);

        export.Problems.ShouldBeEmpty();
        using var first = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out.esp"), SkyrimRelease.SkyrimSE);
        using var second = SkyrimMod.CreateFromBinaryOverlay(game.Tree.Path("out/Out 2.esp"), SkyrimRelease.SkyrimSE);
        foreach (var part in new[] { first, second })
        {
            part.ModHeader.Flags.HasFlag(SkyrimModHeader.HeaderFlag.Small).ShouldBeTrue();
            part.ModHeader.MasterReferences.Count.ShouldBeLessThanOrEqualTo(PluginLayout.MasterLimit);
            part.Armors.ShouldAllBe(a => a.Keywords!.Single().FormKey == game.Keyword("ArmorHeavy"));
        }
        first.Armors.Concat(second.Armors).Select(a => a.FormKey).Order().ShouldBe(armors.Order());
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
