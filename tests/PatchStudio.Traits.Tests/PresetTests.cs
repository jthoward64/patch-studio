// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract.Facts;
using PatchStudio.Core.Facts;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Presets;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>Presets set common keywords at once across vocabularies: picked by name, made by the user, kept for every project.</summary>
public sealed class PresetTests
{
    private static readonly SessionOptions Offering = SessionOptions.Default with { OffersMissing = true };

    [Fact]
    public Task SavingAPresetUnderAnothersNameAsksBeforeReplacingItAndCancellingKeepsBoth() => Headless.Run(async () =>
    {
        var user = UserPresets.Load(Path.Combine(TestTemp.Path("presets"), "presets.xml"));
        user.Save(new Preset("One", new Dictionary<string, string> { ["bra"] = "bra" }));
        user.Save(new Preset("Two", new Dictionary<string, string> { ["shoes"] = "heels" }));
        using var editor = new PresetEditorViewModel(user, () => new Dictionary<string, TraitState>(), () => new OutfitFactMap([]));
        var (asked, answer) = (0, false);
        editor.AskReplace.RegisterHandler(context =>
        {
            asked++;
            context.Input.Text.ShouldBe(Formats.Format(Formats.PresetReplaceIntro, "Two", "One"));
            context.SetOutput(answer);
        });
        editor.Selected = editor.Presets[0];
        editor.Name = " Two ";

        await editor.Save.Execute().ToTask().ConfigureAwait(true);
        user.All.Select(p => (p.Id, p.Settings.Keys.Single())).ShouldBe([("One", "bra"), ("Two", "shoes")]);
        (asked, editor.Selected!.Id, editor.Name).ShouldBe((1, "One", " Two "));

        answer = true;
        await editor.Save.Execute().ToTask().ConfigureAwait(true);
        user.All.Select(p => (p.Id, p.Settings.Keys.Single())).ShouldBe([("Two", "bra")]);
        await editor.Save.Execute().ToTask().ConfigureAwait(true);
        (asked, editor.Selected!.Id).ShouldBe((2, "Two"));
    });

    [Fact]
    public Task TheBraPresetTakesOffTheTopTheProjectPutOnAndPutsOnEveryVocabularysBraAndCoversTheNipples() => Headless.Run(async () =>
    {
        using var panel = await TraitsWindow.Show([BuiltPatchers.Get("outfit")], Offering, applied: ["outfit:AND_ArmorTop"]).ConfigureAwait(true);
        var presets = panel.Traits.Presets;
        await Ui.Until(() => TraitTree.SelectNamed(panel.Traits, "Bra") is not null, "the outfit Traits").ConfigureAwait(true);

        presets.Picked = presets.Choices.Single(c => c.Label == Strings.PresetBra);
        await Ui.Until(() => panel.Acted.Count > 0, "the preset applied").ConfigureAwait(true);

        Said(panel).ShouldBe(["-outfit:AND_ArmorTop", "+outfit:AND_Bra", "+outfit:SLA_Brabikini", "+outfit:SLA_ArmorPartTop", "+outfit:ORF_Bra", "+outfit:CoveredNipples"], ignoreOrder: true);
        presets.Picked.ShouldBeNull();
    });

    [Fact]
    public Task APresetIsWrittenForTheSexTheOutfitViewAsksOrBothWhileSynced() => Headless.Run(async () =>
    {
        using var panel = await TraitsWindow.Show([BuiltPatchers.Get("outfit")], Offering).ConfigureAwait(true);
        await Ui.Until(() => TraitTree.SelectNamed(panel.Traits, "Bra") is not null, "the outfit Traits").ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;
        (outfit.Sync, outfit.ForMen) = (false, true);

        panel.Traits.Presets.Apply(new Dictionary<string, string> { ["top"] = "covered" });
        await Ui.Until(() => panel.Acted.Count > 0, "men's top").ConfigureAwait(true);
        Said(panel).ShouldContain("+outfit:AND_ArmorTop_Male");
        Said(panel).ShouldNotContain("+outfit:AND_ArmorTop");

        panel.Acted.Clear();
        outfit.Sync = true;
        panel.Traits.Presets.Apply(new Dictionary<string, string> { ["bra"] = "bra" });
        await Ui.Until(() => panel.Acted.Count > 0, "both sexes' bra").ConfigureAwait(true);
        Said(panel).ShouldContain("+outfit:AND_Bra");
        Said(panel).ShouldContain("+outfit:AND_Bra_Male");
    });

    [Fact]
    public Task SayingNoBraTakesOffASeeThroughOneAsItsGradeIsNoLongerAsked() => Headless.Run(async () =>
    {
        using var panel = await TraitsWindow.Show([BuiltPatchers.Get("outfit")], Offering, applied: ["outfit:AND_BraT_High"]).ConfigureAwait(true);
        await Ui.Until(() => TraitTree.SelectNamed(panel.Traits, "Bra") is not null, "the outfit Traits").ConfigureAwait(true);

        panel.Traits.Presets.Apply(new Dictionary<string, string> { ["bra"] = OutfitFacts.None });
        await Ui.Until(() => panel.Acted.Count > 0, "the answer applied").ConfigureAwait(true);

        Said(panel).ShouldBe(["-outfit:AND_BraT_High"]);
    });

    [Fact]
    public Task APresetMadeFromTheSelectionSaysWhatEveryRecordsKeywordsSay() => Headless.Run(async () =>
    {
        using var panel = await TraitsWindow.Show([BuiltPatchers.Get("outfit")], Offering, applied: ["outfit:AND_Bra", "outfit:SLA_Brabikini"]).ConfigureAwait(true);
        await Ui.Until(() => TraitTree.SelectNamed(panel.Traits, "Bra") is not null, "the outfit Traits").ConfigureAwait(true);
        PresetEditorViewModel? editor = null;
        using var handler = panel.Traits.Presets.ShowEditor.RegisterHandler(context =>
        {
            editor = context.Input;
            context.SetOutput(System.Reactive.Unit.Default);
        });
        await panel.Traits.Presets.Edit.Execute().ToTask().ConfigureAwait(true);

        await editor!.FromSelection.Execute().ToTask().ConfigureAwait(true);

        editor.Selected!.Settings.ShouldBe(new Dictionary<string, string> { ["sex"] = "female", ["bra"] = "bra", ["braSheer"] = "opaque" }, ignoreOrder: true);
        editor.Groups.Single(g => g.Id == "top").Chosen.Label.ShouldBe(Strings.PresetLeave);
        editor.Name = "Just a bra";
        editor.Groups.Single(g => g.Id == "top").Chosen = editor.Groups.Single(g => g.Id == "top").Options.Single(o => o.State == OutfitFacts.None);
        await editor.Save.Execute().ToTask().ConfigureAwait(true);
        var mine = panel.Traits.Presets.Choices[^1];
        mine.Label.ShouldBe("Just a bra");
        mine.Settings["top"].ShouldBe(OutfitFacts.None);
        editor.Dispose();
    });

    [Fact]
    public void UserPresetsAreKeptInTheirFileRenamedInPlaceAndDeleted()
    {
        var path = Path.Combine(TestTemp.Path("presets"), "presets.xml");
        var store = UserPresets.Load(path);
        store.Save(new Preset("One", new Dictionary<string, string> { ["bra"] = "bra" }));
        store.Save(new Preset("Two", new Dictionary<string, string> { ["shoes"] = "heels" }));

        store.Save(new Preset("First", new Dictionary<string, string> { ["bra"] = OutfitFacts.None }), "One");

        UserPresets.Load(path).All.Select(p => (p.Id, string.Join(",", p.Settings.Select(s => $"{s.Key}={s.Value}")))).ShouldBe([("First", "bra=none"), ("Two", "shoes=heels")]);
        store.Delete("First");
        UserPresets.Load(path).All.Select(p => p.Id).ShouldBe(["Two"]);
    }

    [Fact]
    public void EveryFactStateAndShippedPresetHasTextOfItsOwn()
    {
        OutfitFacts.All.Where(f => PresetText.Fact(f.Id) == f.Id).Select(f => f.Id).ShouldBeEmpty();
        OutfitFacts.All.SelectMany(f => f.States).Distinct().Where(s => PresetText.State(s) == s).ShouldBeEmpty();
        PresetCatalog.Shipped.Presets.Where(p => PresetText.Preset(p.Id) == p.Id).Select(p => p.Id).ShouldBeEmpty();
    }

    private static List<string> Said(TraitsWindow panel) =>
    [
        .. panel.Acted.Select(a => a switch
        {
            ApplyTrait apply => $"+{apply.Trait}",
            RemoveTrait remove => $"-{remove.Trait}",
            _ => a.ToString() ?? "",
        }),
    ];

    [Fact]
    public Task TheShortcutListsThePresetsOfTheTraitsTabShown() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Plate");
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Traits is not null, "the project").ConfigureAwait(true);

        await project.OpenPresets.Execute().ToTask().ConfigureAwait(true);

        project.Traits!.Presets.IsOpen.ShouldBeTrue();
    });
}
