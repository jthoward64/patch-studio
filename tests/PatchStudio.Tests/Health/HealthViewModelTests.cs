// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Health;
using PatchStudio.Core.Export;
using PatchStudio.Core.Health;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Pandora;
using PatchStudio.Tests.Projects;
using PatchStudio.Tests.Traits;
using PatchStudio.ViewModels.Health;
using PatchStudio.ViewModels.RestoredFields;
using Shouldly;

namespace PatchStudio.Tests.Health;

/// <summary>The health checks of an open project: what they found, acknowledging, running and fixing.</summary>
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

        health.Checks.Select(c => (c.Name, c.Glyph, c.Text, c.CanRun)).ShouldBe([("p:live", "✕", "Two things", false), ("p:asked", "○", Strings.HealthNotRun, true)]);
        health.Checks[0].Findings.Select(f => (f.Finding.Code, f.Glyph, f.Text, f.SubjectList, f.ActionText)).ShouldBe(
            [("worn", "✕", "Worn wrong", "Plain", Strings.HealthActionOpenRecord), ("slots", "⚠", "Slots", "Armory.esp", null)]);
        health.Empty.ShouldBeNull();
        (health.Glyph, health.IsProblem, health.Summary, health.IsFlashing).ShouldBe(
            ("✕", true, Punctuation.Labeled(Strings.HealthTitle, Strings.HealthLevelProblem), true));

        await health.Acknowledge.Execute(Row("worn")).ToTask().ConfigureAwait(true);
        await Level(HealthLevel.Warning).ConfigureAwait(true);
        health.Checks[0].Findings.Select(f => (f.Finding.Code, f.IsAcknowledged)).ShouldBe([("worn", true), ("slots", false)]);
        await health.IgnoreKind.Execute(Row("slots").Ignoring).ToTask().ConfigureAwait(true);
        await Level(HealthLevel.Ok).ConfigureAwait(true);
        (health.Glyph, health.IsOk).ShouldBe(("✓", true));
        await Ui.Until(() => !health.IsFlashing, "the flash over").ConfigureAwait(true);
        project.Session!.Project.Acknowledged.Count.ShouldBe(2);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Level(HealthLevel.Warning).ConfigureAwait(true);
        await health.Restore.Execute(Row("worn")).ToTask().ConfigureAwait(true);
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
    public Task AFindingsSubjectsCopyOneToALineByName() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plain = game.Mod("Armory").Armors.AddNew("Plain");
        plain.Name = "Plain";
        var onLayer = new Finding(HealthLevel.Warning, "layer", new PatcherText("On the layer"), [new LayerSubject(Project.FirstLayer), new ModSubject("Their Mod")]);
        var elsewhere = new Finding(HealthLevel.Problem, "other", new PatcherText("Elsewhere"), [new RecordSubject(plain.FormKey, "Armor")]);
        var check = new FakeCheck("live", live: true, _ => new HealthResult("Two", [onLayer, elsewhere]));
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [], checks: [check])]);
        var health = project.Health;
        await Ui.Until(() => health.Checks.Count == 1, "the check listed", () => health.Message ?? "").ConfigureAwait(true);
        health.Checks[0].Findings.Select(f => f.SubjectList).ShouldBe(["Plain", $"{project.Session!.Project.Layers[0].Name}\nTheir Mod"], ignoreOrder: true);
    });

    [Fact]
    public Task AnAcknowledgedFindingStaysSoWhenOnlyItsDetailsChange() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plain = game.Mod("Armory").Armors.AddNew("Plain");
        var about = new RecordSubject(plain.FormKey, "Armor");
        var plugin = ModKey.FromFileName("First.esp");
        var check = new FakeCheck("asked", live: false, _ => new HealthResult("One", [
            new Finding(HealthLevel.Warning, "lost", new PatcherText("Lost"), [about]) { Details = [new EntryDropped(about, plain.FormKey, plugin)] }]));
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [], checks: [check])]);
        var health = project.Health;
        await Ui.Until(() => health.Checks.Count == 1, "the check listed", () => health.Message ?? "").ConfigureAwait(true);
        async Task<FindingRowViewModel> RunAsync(string listed)
        {
            await health.Run.Execute(health.Checks[0]).ToTask().ConfigureAwait(true);
            await Ui.Until(() => health.Checks[0].Findings is [{ SubjectList: var list }] && list == listed, listed, () => health.Message ?? "").ConfigureAwait(true);
            return health.Checks[0].Findings[0];
        }
        await health.Acknowledge.Execute(await RunAsync("Plain\n  + Plain from First.esp").ConfigureAwait(true)).ToTask().ConfigureAwait(true);
        await Ui.Until(() => health.Checks[0].Findings[0].IsAcknowledged, "the finding acknowledged").ConfigureAwait(true);

        plugin = ModKey.FromFileName("Second.esp");

        (await RunAsync("Plain\n  + Plain from Second.esp").ConfigureAwait(true)).IsAcknowledged.ShouldBeTrue();
    });

    [Fact]
    public Task RulesAFrameworkSkipsAreListedUnderTheReasonEachWithItsFileLineAndText() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plain");
        game.Files("Rules", "A_DISTR.ini", "Keyword = PS_A|NONE\nKeyword = PS_B|NONE|NONE|high\nKeywrd = PS_C|NONE\n");
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Rules() => health.Checks.FirstOrDefault(c => c.Name == "health:frameworks");
        await Ui.Until(() => Rules()?.Findings.Count == 1, "the skipped rules", () => health.Message ?? "").ConfigureAwait(true);

        var row = Rules()!.Findings[0];
        (row.Finding.Code, row.Kind, row.Label, row.Covered).ShouldBe(("FrameworkLinesUnread.Skipped", "Skipped Rules", "A_DISTR.ini", null));
        row.Text.ShouldEndWith("skips some rules (2).");
        var reason = row.Rows.ShouldHaveSingleItem();
        reason.Name.ShouldEndWith("(2)");
        char.IsUpper(reason.Name[0]).ShouldBeTrue(reason.Name);
        row.SubjectList.ShouldBe($"{reason.Name}\n  • A_DISTR.ini:2: Keyword = PS_B|NONE|NONE|high\n  • A_DISTR.ini:3: Keywrd = PS_C|NONE");
        await health.Open.Execute(null).ToTask().ConfigureAwait(true);
        health.List.Search = "ps_c";
        health.List.Items.OfType<FindingItem>().ShouldHaveSingleItem().Row.ShouldBe(row);
    });

    [Fact]
    public Task ARuleNamingARecordTheModlistLacksIsARulesFindingWhoseFixTakesTheRuleOut() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plain");
        using var project = ProjectSetup.Open(game.Write());
        var gone = FormKey.Factory("000ABC:Missing.esp");
        var health = project.Health;
        await Ui.Until(() => health.Checks.Any(c => c.Name == "health:rules"), "the rules check", () => health.Message ?? "").ConfigureAwait(true);
        CheckRowViewModel Rules() => health.Checks.Single(c => c.Name == "health:rules");
        health.Checks.Select(c => c.Name).ShouldBe(["health:plugins", "health:archives", "health:installed", "health:extender", "health:light", "health:links", "health:dirty", "health:stale", "health:outside", "health:tools", "health:merges", "health:regressions", "health:facegen", "health:bodyslide", "health:poorfit", "health:defender", "health:voices", "health:patchers", "health:frameworks", "health:output", "health:layers", "health:rules", "health:records"], ignoreOrder: true);
        var ok = Rules().Text;
        Rules().IsOk.ShouldBeTrue();

        await project.Act.Execute([new AddRule(new Edit(gone, new SetName("X")))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Rules().Findings.Count == 1, "the rule's finding", () => health.Message ?? "").ConfigureAwait(true);

        var row = Rules().Findings[0];
        (Rules().Glyph, row.Text, row.ActionText, row.Place, row.SubjectList).ShouldBe(("⚠", ProblemText.Of(new RecordGone(gone)), Strings.ProblemsRemoveRule, null, null));
        Rules().Text.ShouldNotBe(ok);
        project.Problems.ShouldBeEmpty();
        await health.CarryOut.Execute(row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Rules().Findings.Count == 0, "the rule taken out", () => health.Message ?? "").ConfigureAwait(true);
        project.Session!.Project.Layers.SelectMany(l => l.Rules).ShouldBeEmpty();
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Rules().Findings.Count == 1, "the finding back on undo").ConfigureAwait(true);
    });

    [Fact]
    public Task AnEnabledPluginLoadedBeforeItsMasterIsAProblemAndOneNotInstalledAWarningEachNamingItsPlugins() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plain = game.Mod("Armory").Armors.AddNew("Plain");
        game.Mod("Patch").Armors.GetOrAddAsOverride(plain);
        var modlist = game.Write();
        game.Tree.File("MO2/profiles/P/plugins.txt", "*Patch.esp\n*Armory.esp\n*Orphan.esp\n");
        using var project = ProjectSetup.Open(modlist);
        var health = project.Health;
        CheckRowViewModel? Plugins() => health.Checks.FirstOrDefault(c => c.Name == "health:plugins");
        await Ui.Until(() => Plugins()?.Findings.Count == 2, "the plugins' findings", () => health.Message ?? "").ConfigureAwait(true);

        Plugins()!.Glyph.ShouldBe("✕");
        Plugins()!.Findings.Select(f => (f.Finding.Level, f.Finding.Code, f.Text, f.SubjectList)).ShouldBe([
            (HealthLevel.Problem, "MasterLater", "Patch.esp needs Armory.esp, which loads after it. Move Armory.esp above Patch.esp.", "Patch.esp\nArmory.esp"),
            (HealthLevel.Warning, "Missing", "Orphan.esp is enabled but not installed; the game skips it.", "Orphan.esp")]);
    });

    [Fact]
    public Task TheLinksCheckRunsWhenAskedAndListsTheWinningRecordsLinkingToFormsNoPluginGivesByTheirPlugin() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        var gone = new FormKey(game.Master.ModKey, 0xABC);
        var plain = game.Mod("Armory").Armors.AddNew("Plain");
        plain.Keywords = [game.Keyword("ArmorHeavy").ToLink<IKeywordGetter>(), gone.ToLink<IKeywordGetter>()];
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Links() => health.Checks.FirstOrDefault(c => c.Name == "health:links");
        await Ui.Until(() => Links() is not null, "the links check", () => health.Message ?? "").ConfigureAwait(true);
        (Links()!.CanRun, Links()!.Text).ShouldBe((true, Strings.HealthNotRun));

        await health.Run.Execute(Links()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Links()!.Findings.Count == 1, "the record's finding", () => health.Message ?? "").ConfigureAwait(true);

        var row = Links()!.Findings[0];
        (Links()!.Glyph, row.Text, row.SubjectList).ShouldBe(("⚠", "Records reference records from Skyrim.esm that don't exist in the load order (1).", $"Skyrim.esm\nPlain\n  • Missing: {gone}"));
        row.Finding.Action.ShouldBeNull();
    });

    [Fact]
    public Task PluginsShowTheirSlotsAndAnOldFormVersionAndTheLightCheckFindsOnePastFffWhateverItsHeaderAndOnesThatCouldBeLight() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plain");
        game.Mod("Old").ModHeader.FormVersion = 43;
        var small = game.Mod("Small");
        small.ModHeader.Flags |= SkyrimModHeader.HeaderFlag.Small;
        small.Armors.Add(new Armor(new FormKey(small.ModKey, 0x1000), SkyrimRelease.SkyrimSE) { EditorID = "Far" });
        var low = game.Mod("Low");
        (low.ModHeader.Flags, low.ModHeader.Stats.Version) = (low.ModHeader.Flags | SkyrimModHeader.HeaderFlag.Small, 1.7f);
        low.Armors.Add(new Armor(new FormKey(low.ModKey, 0x600), SkyrimRelease.SkyrimSE) { EditorID = "Low" });
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Check(string name) => health.Checks.FirstOrDefault(c => c.Name == $"health:{name}");
        await Ui.Until(() => Check("plugins")?.Findings.Count == 1 && Check("light") is not null, "the plugins' finding", () => health.Message ?? "").ConfigureAwait(true);

        (Check("plugins")!.Glyph, Check("plugins")!.Text).ShouldBe(("⚠", "Some plugins need a look. 3 of 254 full and 2 of 4096 light plugin slots used."));
        Check("plugins")!.Findings.Select(f => (f.Finding.Code, f.Text, f.SubjectList)).ShouldBe([
            ("OldFormVersion", "Old.esp is saved with form version 43, older than the game's 44; resaving it in the Creation Kit brings it up to date.", "Old.esp")]);

        await health.Run.Execute(Check("light")!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Check("light")!.Findings.Count == 3, "the light plugins' findings", () => health.Message ?? "").ConfigureAwait(true);
        Check("light")!.Findings.Select(f => (f.Finding.Level, f.Finding.Code, f.Text)).ShouldBe([
            (HealthLevel.Problem, "OutOfRange", "Small.esp is light but its new records' form IDs run from 001000 to 001000; a light plugin's must fall between 000 and FFF, so some of its records collide with other plugins'."),
            (HealthLevel.Warning, "CouldBeLight", "Armory.esp could be flagged light to free a full slot. New records: 1, all within a light plugin's form IDs."),
            (HealthLevel.Warning, "CouldBeLight", "Old.esp could be flagged light to free a full slot. New records: 0, all within a light plugin's form IDs.")]);
    });

    [Fact]
    public Task TheDirtyEditsCheckRunsWhenAskedAndNamesEachPluginThatDeletesItsMastersRecordsWithThem() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var plain = game.Mod("Armory").Armors.AddNew("Plain");
        game.Mod("Patch").Armors.GetOrAddAsOverride(plain).IsDeleted = true;
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Dirty() => health.Checks.FirstOrDefault(c => c.Name == "health:dirty");
        await Ui.Until(() => Dirty() is not null, "the dirty edits check", () => health.Message ?? "").ConfigureAwait(true);

        await health.Run.Execute(Dirty()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Dirty()!.Findings.Count == 1, "the plugin's finding", () => health.Message ?? "").ConfigureAwait(true);

        var row = Dirty()!.Findings[0];
        (Dirty()!.Glyph, row.Finding.Code, row.SubjectList).ShouldBe(("⚠", "DeletedRecords", $"Patch.esp\n{plain.FormKey}"));
        row.Text.ShouldStartWith("Patch.esp deletes records of its masters (1).", Case.Sensitive);
        row.Finding.Subjects.ShouldContain(new RecordSubject(plain.FormKey, "Armor"));
    });

    [Fact]
    public Task AnArchiveNamedAfterNoActivePluginIsAWarningNamingIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plain");
        game.Files("Orphans", "Orphan.bsa", "not read");
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Archives() => health.Checks.FirstOrDefault(c => c.Name == "health:archives");
        await Ui.Until(() => Archives()?.Findings.Count == 1, "the archive's finding", () => health.Message ?? "").ConfigureAwait(true);

        (Archives()!.Glyph, Archives()!.Text).ShouldBe(("⚠", "0 archives load; some in the data folder do not."));
        Archives()!.Findings.Select(f => (f.Finding.Code, f.Text, f.SubjectList)).ShouldBe([
            ("NoPlugin", "Orphan.bsa is not loaded: no active plugin is named after it and no INI lists it, so the game never reads its files.", "Orphan.bsa")]);
    });

    [Fact]
    public Task DirtyEditsCompareWithEachRecordsOriginAndRunFullComparesWithTheLastMasterThatHasIt() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        var fix = game.Mod("Fix");
        var tweak = game.Mod("Tweak");
        var patch = game.Mod("Patch");
        var plain = armory.Armors.AddNew("Plain");
        var fancy = armory.Armors.AddNew("Fancy");
        fancy.Value = 10;
        tweak.Armors.GetOrAddAsOverride(fancy).Value = 20;
        patch.Armors.GetOrAddAsOverride(armory.Armors.AddNew("Quiet"));
        fix.Armors.GetOrAddAsOverride(plain).Value = 5;
        var fixKeyword = fix.Keywords.AddNew("FixKeyword");
        patch.Armors.GetOrAddAsOverride(plain);
        var sameFancy = patch.Armors.GetOrAddAsOverride(fancy);
        (sameFancy.VersionControl, sameFancy.FormVersion) = (7, 43);
        patch.Armors.GetOrAddAsOverride(armory.Armors.AddNew("Changed")).Value = 3;
        patch.Armors.AddNew("Own").Keywords = [fixKeyword.ToLink()];
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Dirty() => health.Checks.FirstOrDefault(c => c.Name == "health:dirty");
        await Ui.Until(() => Dirty() is not null, "the dirty edits check", () => health.Message ?? "").ConfigureAwait(true);
        (Dirty()!.CanRun, Dirty()!.CanRunFull).ShouldBe((true, true));

        await health.Run.Execute(Dirty()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Dirty()!.Findings.Count == 1, "the origin comparison", () => health.Message ?? "").ConfigureAwait(true);
        var origin = Dirty()!.Findings[0];
        (origin.Finding.Code, origin.SubjectList).ShouldBe(("SameAsOrigin", "Patch.esp\nPlain\nFancy"));
        origin.Text.ShouldStartWith("Patch.esp carries records unchanged from the plugins that add them (2)", Case.Sensitive);
        origin.Records.ShouldBe([plain.FormKey, fancy.FormKey]);
        await health.ChooseRecords.Execute(origin).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Records!.SelectedRows.Count == 2, "the finding's records selected").ConfigureAwait(true);
        project.Records!.SelectedRows.Select(r => r.Record.FormKey).ShouldBe([plain.FormKey, fancy.FormKey], ignoreOrder: true);
        Dirty()!.Text.ShouldEndWith("Records were compared with the plugin that adds them; Run Full compares them with each plugin's masters.", Case.Sensitive);

        await health.RunFull.Execute(Dirty()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Dirty()!.Findings is [{ Finding.Code: "SameAsMaster" }], "the full comparison", () => health.Message ?? "").ConfigureAwait(true);
        var full = Dirty()!.Findings.ShouldHaveSingleItem();
        (full.SubjectList, full.Text).ShouldBe(("Patch.esp\nFancy",
            "Patch.esp carries records unchanged from its masters (1), undoing changes to them by plugins loading between it and those masters. Cleaning the plugin in xEdit removes them."));
        Dirty()!.Text.ShouldBe("Some plugins delete records of their masters or carry them unchanged. Records were compared with each plugin's last master that has them.");
    });

    [Fact]
    public Task KeywordItemDistributorRulesWithoutItsDllAreAWarningListingTheirFiles() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        game.Mod("Armory").Armors.AddNew("Plain");
        game.Files("Rules", "Armory_KID.ini", "Keyword = ArmorHeavy|Armor");
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Frameworks() => health.Checks.FirstOrDefault(c => c.Name == "health:installed");
        await Ui.Until(() => Frameworks()?.Findings.Count > 0, "the frameworks finding", () => health.Message ?? "").ConfigureAwait(true);

        var row = Frameworks()!.Findings.ShouldHaveSingleItem();
        (row.Finding.Code, row.SubjectList).ShouldBe(("RulesWithoutFramework", "Armory_KID.ini"));
        row.Text.ShouldEndWith("rules are installed (1), but SKSE/Plugins/po3_KeywordItemDistributor.dll is not, so the game never applies them.", Case.Sensitive);
    });

    [Fact]
    public Task ADllBuiltForAnotherGameVersionIsAProblemReadFromTheDllItself() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Tree.File("game/SkyrimSE.exe", TestDll.Executable(new Version(1, 6, 1170, 0)));
        game.Tree.File("game/skse64_loader.exe", TestDll.Executable(new Version(0, 2, 2, 6)));
        game.Tree.File("game/skse64_1_6_1170.dll", "runtime");
        game.Files("Address Library", "SKSE/Plugins/versionlib-1-6-1170-0.bin", "ids");
        game.Files("Old Tweaks", "SKSE/Plugins/OldTweaks.dll", TestDll.Plugin("SKSE", TestDll.SkseData(0, 0, [new(1, 6, 640, 0)])));
        game.Files("Tweaks", "SKSE/Plugins/Tweaks.dll", TestDll.Plugin("SKSE", TestDll.SkseData(5, 2, [])));
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Extender() => health.Checks.FirstOrDefault(c => c.Name == "health:extender");
        await Ui.Until(() => Extender()?.Findings.Count > 0, "the extender finding", () => health.Message ?? "").ConfigureAwait(true);

        var row = Extender()!.Findings.ShouldHaveSingleItem();
        (row.Finding.Code, row.SubjectList, row.Text).ShouldBe(("DllGameVersion", "SKSE/Plugins/OldTweaks.dll",
            "OldTweaks.dll is built for game versions 1.6.640, not 1.6.1170, so SKSE does not load it."));
        Extender()!.Text.ShouldBe("2 DLL plugins in SKSE/Plugins; some do not load or are missing something they need.");
    });

    [Fact]
    public Task AGeneratedLayerGoneStaleIsAWarningWhoseBuildActionBringsItUpToDate() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = RecipeRunFixture.Add(game);
        using var project = ProjectSetup.Open(game.Write(), patchers: [fixture.Patcher, BuiltPatchers.Get("health")]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var session = project.Session!;
        using var asked = project.AskRunRecipes.RegisterHandler(context => context.SetOutput(true));
        await project.CarryOut.Execute(new RunRecipes("a:armor", [fixture.Plain])).ToTask().ConfigureAwait(true);
        await Ui.Until(() => session.Project.Layers.Count == 2, "the run's layer", () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        var run = session.Project.Layers.Single(l => l.Run is not null);
        fixture.TakeAsked().ShouldBe([fixture.Plain]);
        var health = project.Health;
        CheckRowViewModel? Stale() => health.Checks.FirstOrDefault(c => c.Name == "health:stale");
        await Ui.Until(() => Stale() is { Findings.Count: 0 }, "the fresh layer read", () => $"{health.Message}; {Stale()?.Text}").ConfigureAwait(true);
        Stale()!.Text.ShouldBe("Every layer a generator or tool made is up to date.");

        var plugin = game.Tree.Path("MO2/mods/Armory/Armory.esp");
        File.SetLastWriteTimeUtc(plugin, File.GetLastWriteTimeUtc(plugin).AddMinutes(1));
        await health.Run.Execute(Stale()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Stale()!.Findings.Count == 1, "the stale layer", () => health.Message ?? "").ConfigureAwait(true);
        var row = Stale()!.Findings[0];
        (row.Finding.Code, row.Finding.Level, row.Finding.Action, row.ActionText).ShouldBe(("LayerStale", HealthLevel.Warning, new RerunLayer(run.Id), Strings.LayersBuild));
        row.Text.ShouldStartWith($"{run.Name} is out of date: ", Case.Sensitive);

        await health.CarryOut.Execute(row).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Stale()!.Findings.Count == 0, "the layer built again", () => health.Message ?? string.Join("; ", project.Problems)).ConfigureAwait(true);
        fixture.TakeAsked().ShouldBe([fixture.Plain]);
    });

    [Fact]
    public Task PandoraOutputMadeBeforeABehaviorPatchWasInstalledOrWithOneSinceRemovedIsAWarningOfferingAPandoraLayer() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        PandoraMods.Patch(game, "one", "One", "bFromOne");
        PandoraMods.Patch(game, "two", "Two", "bFromTwo");
        game.Files("Pandora Output", "Pandora_Engine/ActiveMods.json", """{"one": {"Priority": 1, "Active": true}, "old": {"Priority": 2, "Active": false}}""");
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Outside() => health.Checks.FirstOrDefault(c => c.Name == "health:outside");
        await Ui.Until(() => Outside()?.Findings.Count > 0, "the outside output findings", () => health.Message ?? "").ConfigureAwait(true);

        Outside()!.Findings.Select(f => (f.Finding.Code, f.SubjectList, f.Text, f.Finding.Action)).ShouldBe([
            ("OutsideAdded", "Pandora Output\nMoves", "Pandora's output in Pandora Output was made before these behavior patches were installed, so it leaves them out: Two.",
                new AddToolLayer(Contract.Projects.ToolKind.Pandora)),
            ("OutsideGone", "Pandora Output", "Pandora's output in Pandora Output was made with behavior patches that are no longer installed: old.",
                new AddToolLayer(Contract.Projects.ToolKind.Pandora))]);
    });

    [Fact]
    public Task BuildWithBodySlideAddsALayerChoosingTheOutfitsAndThenChoosesMoreInThatLayer() => Headless.Run(async () =>
    {
        using var game = BodySlide.BodySlideGame.Make();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        FindingActionText.Of(new ChooseOutfits([])).ShouldBe("Build with BodySlide");

        await project.CarryOut.Execute(new ChooseOutfits([new("boots.osp", "Boots")])).ToTask().ConfigureAwait(true);
        var layer = project.Session!.Project.Layers.Where(l => l.Settings is OutfitChoices).ShouldHaveSingleItem();
        ((OutfitChoices)layer.Settings!).Outfits.ShouldBe([new OutfitId("boots.osp", "Boots")]);

        await project.CarryOut.Execute(new ChooseOutfits([new("later.osp", "Dress")])).ToTask().ConfigureAwait(true);
        var chosen = project.Session!.Project.Layers.Where(l => l.Settings is OutfitChoices).ShouldHaveSingleItem();
        (chosen.Id, project.Session.ActiveLayer).ShouldBe((layer.Id, layer.Id));
        ((OutfitChoices)chosen.Settings!).Outfits.ShouldBe([new OutfitId("boots.osp", "Boots"), new OutfitId("later.osp", "Dress")], ignoreOrder: true);
    });

    [Fact]
    public Task ABodySlideLayerWithOutfitsNotBuiltIsAWarningOfTheStaleCheckInItsRowsWords() => Headless.Run(async () =>
    {
        using var game = BodySlide.BodySlideGame.Make();
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null, "the project").ConfigureAwait(true);
        await project.Layers.AddBodySlide.Execute().ToTask().ConfigureAwait(true);
        var editor = project.Workspaces!.Current.Editor.ShouldBeOfType<ViewModels.BodySlide.LayerOutfitsViewModel>();
        await Ui.Until(() => editor.CanChange, "the outfits read").ConfigureAwait(true);
        editor.Groups.Single(g => g.Name == "All").IsChosen = true;
        editor.Preset = editor.Presets.Single(p => p.Label == "Slim");
        var health = project.Health;
        CheckRowViewModel? Stale() => health.Checks.FirstOrDefault(c => c.Name == "health:stale");
        await Ui.Until(() => Stale()?.Findings.Any(f => f.Finding.Code == "LayerUnbuilt") == true, "the unbuilt layer", () => health.Message ?? "").ConfigureAwait(true);

        var finding = Stale()!.Findings.Single(f => f.Finding.Code == "LayerUnbuilt");
        var layer = project.Session!.Project.Layers.Single(l => l.Settings is OutfitChoices);
        finding.Finding.Action.ShouldBe(new RerunLayer(layer.Id));
        finding.Text.ShouldStartWith($"{layer.Name} needs building: ");
        finding.Text.ShouldContain(Formats.Format(Formats.BodySlideTied, "meshes/dress", 2));
    });

    [Fact]
    public Task BodySlideOutfitsWhoseMeshesNoModGivesAreAWarningOfferingABodySlideLayer() => Headless.Run(async () =>
    {
        using var game = BodySlide.BodySlideGame.Make();
        game.Files("Output", "meshes/dress_0.nif", "thin");
        game.Files("Output", "meshes/dress_1.nif", "fat");
        game.Files("Output", "meshes/old_0.nif", "built long ago");
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Built() => health.Checks.FirstOrDefault(c => c.Name == "health:bodyslide");
        await Ui.Until(() => Built()?.Findings.Count > 0, "the BodySlide findings", () => health.Message ?? "").ConfigureAwait(true);

        Built()!.Findings.Select(f => (f.Finding.Code, f.SubjectList, f.Text, f.Finding.Action)).ShouldBe([
            ("MeshMissing", "Output", "No mod gives the meshes of 1 BodySlide outfits, so the game draws nothing for them: Boots.", new AddToolLayer(Contract.Projects.ToolKind.BodySlide)),
            ("Leftovers", "Output\nmeshes/old_0.nif", "1 meshes in Output are built by no BodySlide outfit: meshes/old_0.nif.", null)]);
    });

    [Fact]
    public Task ADynDolodLayerWhoseInstalledPresetHasGrassOffOverAGrassCacheIsAWarningOpeningItsSettingsAtGrass() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Files("Grass Cache", "grass/Tamriel_0_0.cgid", "g");
        var program = FakeDynDolod.Write(game.Tree);
        FakeDynDolod.Preset(game.Tree, "[DynDOLOD]\nDoGrass=0\n");
        var modlist = game.Write();
        var run = new LayerRun(ToolGenerator.Of(Contract.Projects.ToolKind.DynDolod), "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch);
        var layered = new Project("Test", ModlistIdentity.Of(modlist, modlist.Source.ReadGame()!.Value, "Test"),
            [new RulesLayer("d", "Detail", EspWriter.Id) { Settings = Contract.Projects.LodSettings.Default, Run = run }], [new LayerItem("d")]);
        using var project = ProjectSetup.Open(modlist, project: layered);
        project.DynDolod = new([]) { Programs = new(() => program, _ => { }) };
        var health = project.Health;
        CheckRowViewModel? Tools() => health.Checks.FirstOrDefault(c => c.Name == "health:tools");
        await Ui.Until(() => Tools() is not null, "the tool layers check", () => health.Message ?? "").ConfigureAwait(true);
        await health.Run.Execute(Tools()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Tools()!.Findings.Count == 1, "grass off read from the preset", () => health.Message ?? "").ConfigureAwait(true);

        Tools()!.Findings.Select(f => (f.Finding.Code, f.Text, f.Finding.Action)).ShouldBe([
            ("LodGrassOff", "The DynDOLOD layer Detail has grass off, so it makes no grass LOD from the grass cache below it.", new OpenLayerSettings("d", "DoGrass"))]);
        List<string?> highlighted = [];
        using var setting = project.AskDynDolod.Settings.RegisterHandler(context =>
        {
            highlighted.Add(context.Input.Saving.Highlight);
            context.SetOutput(false);
        });
        await health.CarryOut.Execute(Tools()!.Findings.Single()).ToTask().ConfigureAwait(true);
        highlighted.ShouldBe(["DoGrass"]);

        FakeDynDolod.Preset(game.Tree, "[DynDOLOD]\nDoGrass=1\n");
        await health.Run.Execute(Tools()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Tools()!.Findings.Count == 0, "grass on read from the preset", () => health.Message ?? "").ConfigureAwait(true);
    });

    [Fact]
    public Task AListTheWinnerLeavesWithoutWhatALowerPluginAddedIsAWarningWhoseFixAddsAMergedListsLayerExportingTheEntryWhole() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var (a, b, c, d) = (game.Master.MiscItems.AddNew("A"), game.Master.MiscItems.AddNew("B"), game.Master.MiscItems.AddNew("C"), game.Master.MiscItems.AddNew("D"));
        var guild = game.Master.Factions.AddNew("Guild");
        static LeveledItemEntry Entry(MiscItem item) => new() { Data = new LeveledItemEntryData { Level = 1, Count = 1, Reference = item.ToLink<IItemGetter>() } };
        var owned = Entry(c);
        owned.ExtraData = new ExtraData { Owner = new FactionOwner { Faction = guild.ToLink(), RequiredRank = 2 }, ItemCondition = 1 };
        var list = game.Master.LeveledItems.AddNew("Loot");
        list.Entries = [Entry(a), Entry(b)];
        game.Mod("Lower").LeveledItems.GetOrAddAsOverride(list).Entries = [Entry(a), Entry(b), owned];
        var winner = game.Mod("Winner");
        winner.LeveledItems.GetOrAddAsOverride(list).Entries = [Entry(a), Entry(b), Entry(d)];
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Merges() => health.Checks.FirstOrDefault(r => r.Name == "health:merges");
        await Ui.Until(() => Merges() is not null, "the merged lists check", () => health.Message ?? "").ConfigureAwait(true);
        await health.Run.Execute(Merges()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Merges()!.Findings.Count == 1, "the list Winner.esp leaves short", () => health.Message ?? "").ConfigureAwait(true);

        var finding = Merges()!.Findings.Single().Finding;
        (finding.Code, finding.Action).ShouldBe(("ListsUnmerged", new AddGeneratedLayer(Contract.Projects.GeneratorKind.MergedLists)));
        finding.Subjects.ShouldBe([new PluginSubject(winner.ModKey), new RecordSubject(list.FormKey, "LeveledItem")]);
        Merges()!.Findings.Single().SubjectList.ShouldBe("Winner.esp\nLoot\n  + C from Lower.esp");
        await health.CarryOut.Execute(Merges()!.Findings.Single()).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Project.Layers.Any(l => l.Settings is DerivedSettings { Kind: DerivedLayer.MergedLists } && l.Run is not null), "the Merged Lists layer built", () => string.Join("; ", project.Problems)).ConfigureAwait(true);

        await health.Run.Execute(Merges()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Merges()!.Findings.Count == 0, "the check quiet over the layer", () => health.Message ?? "").ConfigureAwait(true);
        var output = Path.Combine(game.Tree.Root, "out");
        project.Session!.ExportAs(Core.Export.ExportFormat.Plugin, output, "Out").Problems.ShouldBeEmpty();
        using var esp = SkyrimMod.CreateFromBinaryOverlay(Path.Combine(output, "Out.esp"), SkyrimRelease.SkyrimSE);
        var written = esp.LeveledItems.ShouldHaveSingleItem();
        written.Entries!.Select(e => e.Data!.Reference.FormKey).ShouldBe([a.FormKey, b.FormKey, c.FormKey, d.FormKey]);
        var kept = written.Entries![2].ExtraData.ShouldNotBeNull();
        var owner = kept.Owner.ShouldBeAssignableTo<IUntypedOwnerGetter>()!;
        (owner.OwnerData.FormKey, owner.VariableData.FormKey.ID).ShouldBe((guild.FormKey, 2u));
    });

    [Fact]
    public Task ACellWhoseWinnerPutsBackAnUntaggedPluginsMusicIsInformationWhoseFixAddsARestoredFieldsLayerExportingTheMusic() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var tune = game.Master.MusicTypes.AddNew("Tune");
        var hall = new Cell(game.Master.GetNextFormKey(), SkyrimRelease.SkyrimSE) { EditorID = "Hall", Flags = Cell.Flag.IsInteriorCell };
        static void Place(SkyrimMod mod, Cell cell) => mod.Cells.Records.Add(
            new CellBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellBlock, SubBlocks = [new CellSubBlock { BlockNumber = 0, GroupType = GroupTypeEnum.InteriorCellSubBlock, Cells = [cell] }] });
        Place(game.Master, hall);
        var lowered = hall.DeepCopy();
        lowered.Music.SetTo(tune);
        Place(game.Mod("Lower"), lowered);
        var renamed = hall.DeepCopy();
        renamed.Name = "Great Hall";
        var winner = game.Mod("Winner");
        Place(winner, renamed);
        using var project = ProjectSetup.Open(game.Write());
        var health = project.Health;
        CheckRowViewModel? Regressions() => health.Checks.FirstOrDefault(r => r.Name == "health:regressions");
        await Ui.Until(() => Regressions() is not null, "the regressions check", () => health.Message ?? "").ConfigureAwait(true);
        await health.Run.Execute(Regressions()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Regressions()!.Findings.Count == 1, "the cell Winner.esp reverts", () => health.Message ?? "").ConfigureAwait(true);

        var finding = Regressions()!.Findings.Single().Finding;
        (finding.Code, finding.Level, finding.Action).ShouldBe(("FieldsRegressed", HealthLevel.Info, new AddGeneratedLayer(Contract.Projects.GeneratorKind.RestoredFields)));
        (Regressions()!.Glyph, health.Worst, health.IsOk).ShouldBe(("ℹ", HealthLevel.Ok, true));
        finding.Subjects.ShouldBe([new PluginSubject(winner.ModKey), new RecordSubject(hall.FormKey, "Cell")]);
        Regressions()!.Findings.Single().SubjectList.ShouldBe("Winner.esp\nGreat Hall\n  • Music: none, was Tune in Lower.esp");
        List<(bool? On, string Glyph, string Now, string Restored)> offered = [];
        using var picking = project.AskRestoredFields.RegisterHandler(context =>
        {
            var field = (FieldPickNode)((GroupPickNode)context.Input.Winners.Single().Children.Single()).Children.Single();
            offered.Add((field.IsOn, field.Glyph, field.Now, field.Restored));
            context.Input.Winners.Single().IsOn = true;
            context.Input.Saving.Build = true;
            context.SetOutput(true);
        });
        await health.CarryOut.Execute(Regressions()!.Findings.Single()).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Project.Layers.Any(l => l.Settings is DerivedSettings { Kind: DerivedLayer.RestoredFields } && l.Run is not null), "the Restored Fields layer built",
            () => string.Join("; ", project.Problems)).ConfigureAwait(true);
        offered.ShouldBe([(false, "ℹ", "Now: none", $"Lower.esp gave: {tune.FormKey}")]);
        var layer = project.Session!.Project.Layers.Single(l => l.Settings is DerivedSettings { Kind: DerivedLayer.RestoredFields });
        (((DerivedSettings)layer.Settings!).Picks.On.Single(), ((DerivedSettings)layer.Settings!).Picks.Off.Count).ShouldBe((new FieldPick(hall.FormKey, "Music"), 0));

        await health.Run.Execute(Regressions()!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => Regressions()!.Findings.Count == 0, "the check quiet over the layer", () => health.Message ?? "").ConfigureAwait(true);
        var output = Path.Combine(game.Tree.Root, "out");
        project.Session!.ExportAs(Core.Export.ExportFormat.Plugin, output, "Out").Problems.ShouldBeEmpty();
        using var esp = SkyrimMod.CreateFromBinaryOverlay(Path.Combine(output, "Out.esp"), SkyrimRelease.SkyrimSE);
        var written = esp.EnumerateMajorRecords<ICellGetter>().ShouldHaveSingleItem();
        (written.Music.FormKey, written.Name?.String).ShouldBe((tune.FormKey, "Great Hall"));

        picking.Dispose();
        using var unpicking = project.AskRestoredFields.RegisterHandler(context =>
        {
            context.Input.Winners.Single().IsOn = false;
            context.SetOutput(true);
        });
        await project.Layers.PickFields.Execute(project.Layers.Row(layer.Id)!).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Project.Layers.Single(l => l.Id == layer.Id).Settings is DerivedSettings { Picks: var left } && left.Equals(Core.Projects.FieldPicks.Default), "the field left out").ConfigureAwait(true);
        project.Session!.StalenessOf(layer.Id).ShouldNotBe(Contract.Projects.Staleness.Fresh);
    });

    [Fact]
    public Task SaysWhenNoPatcherHasChecks() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        using var project = ProjectSetup.Open(game.Write(), patchers: [new FakePatcher("p", [])]);
        await Ui.Until(() => project.Health.Empty is not null, "the checks read").ConfigureAwait(true);
        (project.Health.Empty, project.Health.Worst, project.Health.Checks.Count).ShouldBe((Strings.HealthNoChecks, HealthLevel.Ok, 0));
    });
}
