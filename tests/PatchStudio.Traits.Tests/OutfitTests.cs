// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Facts;
using PatchStudio.Core.Facts;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Logging;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>The Outfit mode asks what the selected records are, fact by fact, and writes each answer to every outfit vocabulary at once.</summary>
public sealed class OutfitTests
{
    private static readonly SessionOptions Offering = SessionOptions.Default with { OffersMissing = true };

    private static readonly string[] Covering = ["top", "bra", "bottom", "panties"];

    [Fact]
    public Task SyncSetByHandStandsThoughWhetherTheMeshesDifferWasJustRead() => Headless.Run(async () =>
    {
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"])]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups());
        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra") });
        outfit.Sync.ShouldBeTrue();

        outfit.IsShown = true;
        outfit.Sync = false;
        await Pump().ConfigureAwait(true);

        outfit.Sync.ShouldBeFalse();
    });

    [Fact]
    public Task SyncSetByHandStandsAsTheSameRecordsAreShownInAnotherOrder() => Headless.Run(async () =>
    {
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"])]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups());
        var armory = ModKey.FromFileName("Armory.esp");
        FormKey[] records = [new(armory, 1), new(armory, 2), new(armory, 3)];
        static Dictionary<string, TraitState> Of(params FormKey[] shown) => new() { ["p:Bra"] = State("Bra", of: shown.Length) with { Records = shown } };
        outfit.Show(map, Of(records));
        outfit.IsShown = true;
        outfit.Sync = false;

        outfit.Show(map, Of(records[0], records[2], records[1]));
        await Pump().ConfigureAwait(true);
        outfit.Sync.ShouldBeFalse();

        outfit.Show(map, Of(records[0], records[1]));
        outfit.Sync.ShouldBeTrue();
    });

    [Fact]
    public Task AFailedReadOfTheRecordsMeshesOrSuggestionsIsShownAndTheViewStaysUsable() => Headless.Run(async () =>
    {
        var states = new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra") };
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"])]);
        static Task<T> Fails<T>(string what) => Task.FromException<T>(new InvalidOperationException(what));
        using var outfit = new OutfitViewModel(_ => { }, new OutfitLookups(
            (_, _) => Fails<IReadOnlyDictionary<string, string>?>("suggestions"), _ => Fails<bool>("sexes"), MenWearNothing: _ => Fails<bool>("men"))
        {
            Piece = _ => Fails<string?>("piece"),
        });
        List<string> shown = [];
        UnwatchedFailures.Handler.Show = shown.Add;
        try
        {
            outfit.IsShown = true;
            outfit.Show(map, states);
            await Ui.Until(() => shown.Distinct().Count() == 4, "each failure shown", () => string.Join(", ", shown)).ConfigureAwait(true);
        }
        finally
        {
            UnwatchedFailures.Handler.Show = null;
        }

        shown.Distinct().ShouldBe(["men", "piece", "sexes", "suggestions"], ignoreOrder: true);
        outfit.Suggesting.ShouldBeFalse();
        outfit.Unsayable.ShouldBeFalse();
    });

    [Fact]
    public Task AsksWhatTheAnswersSoFarCallForReadingWhatTheKeywordsSay() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        Chosen(outfit, "bra").ShouldBe("bra");
        Chosen(outfit, "braSheer").ShouldBe("opaque");
        // the outfit patcher alone cannot say a piece, so nothing waits for one
        Question(outfit, "piece").IsShown.ShouldBeFalse();
        Question(outfit, "top").IsShown.ShouldBeTrue();
        Chosen(outfit, "top").ShouldBeNull();
        Question(outfit, "skirt").IsShown.ShouldBeTrue();
        Question(outfit, "skirtSheer").IsShown.ShouldBeFalse();
        Question(outfit, "chestFlashRisk").IsShown.ShouldBeFalse();
        Question(outfit, "bra").Answers.Select(a => a.Label).ShouldBe(
            [$"{PresetText.State("bra")} / {PresetText.State("bikini")} / {PresetText.State("microBikini")}", PresetText.State("pasties"), PresetText.State("noCover")]);
        outfit.Unsayable.ShouldBeFalse();
    });

    [Fact]
    public Task AnAnswerGoesOnInEveryVocabularyAndNoneTakesOffWhatTheProjectPutOn() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra", "outfit:SLA_Brabikini"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        Question(outfit, "skirt").Answers.Single(a => a.State == "short").IsChosen = true;
        await Ui.Until(() => panel.Acted.Count > 0, "the skirt said").ConfigureAwait(true);
        // a short skirt is ANDD's miniskirt, its flash risk low
        Said(panel).ShouldBe(["+outfit:AND_Miniskirt", "+outfit:AND_PelvicFlashRiskLow", "+outfit:AND_AssFlashRiskLow", "+outfit:SLA_MiniSkirt", "+outfit:ORF_ShortSkirt"], ignoreOrder: true);

        panel.Acted.Clear();
        Question(outfit, "bra").Answers.Single(a => a.State == "bra").IsChosen = false;
        await Ui.Until(() => panel.Acted.Count > 0, "the bra taken off").ConfigureAwait(true);
        Said(panel).ShouldBe(["-outfit:AND_Bra", "-outfit:SLA_Brabikini"], ignoreOrder: true);
    });

    [Fact]
    public Task EachAnswerSaysTheKeywordsItAppliesChosenOrNotWithTheOtherAnswersAsTheyStand() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_ArmorBottom_NoCover"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        var longSkirt = Applied(Question(outfit, "skirt").Answers.Single(a => a.State == "long"));
        var noCover = Question(outfit, "bottom").Answers.Single(a => a.State == "noCover");

        // a long skirt is an opaque bottom to ANDD while nothing says it sheer
        longSkirt.ShouldContain("AND_ArmorBottom");
        longSkirt.ShouldContain("SLA_FullSkirt");
        longSkirt.ShouldNotContain("AND_ArmorBottom_NoCover");
        longSkirt.ShouldNotContain("AND_ArmorBottomT");
        noCover.IsChosen.ShouldBeTrue();
        Applied(noCover).ShouldBe(["AND_ArmorBottom_NoCover"]);
        Question(outfit, "skirt").Answers.Single(a => a.State == "long").Tip!.ShouldStartWith(PresetText.StateTip("skirt", "long")!);
    });

    [Fact]
    public Task FlashRiskAndSeeThroughAnswersSayAdvancedNudityDetectionsDefaultOdds() => Headless.Run(async () =>
    {
        using var curtained = await Shown(["outfit:AND_PelvicCurtain", "outfit:AND_PelvicFlashRiskLow", "outfit:AND_Bra"]).ConfigureAwait(true);
        var outfit = curtained.Traits.Outfit;

        Tip(outfit, "pelvicFlashRisk", "low").ShouldContain($"{Odds(Formats.OutfitOddsNormal, 0.2)}\n{Odds(Formats.OutfitOddsTransparent, 0.55)}");
        Tip(outfit, "pelvicFlashRisk", "ultra").ShouldContain($"{Odds(Formats.OutfitOddsNormal, 0.8)}\n{Odds(Formats.OutfitOddsTransparent, 0.95)}");
        Tip(outfit, "braSheer", "high").ShouldContain(Odds(Formats.OutfitOddsShows, 0.7));
        Tip(outfit, "braSheer", "opaque").ShouldNotContain(Formats.Format(Formats.OutfitOddsShows, string.Empty));

        using var cString = await Shown(["outfit:AND_CString"]).ConfigureAwait(true);
        Tip(cString.Traits.Outfit, "pantiesSheer", "opaque").ShouldContain(Odds(Formats.OutfitOddsNothingWorn, 0.6));
        Tip(cString.Traits.Outfit, "pantiesSheer", "high").ShouldContain(Odds(Formats.OutfitOddsNothingWorn, 0.9));
    });

    [Fact]
    public Task ASuggestedAnswerShowsChosenWhenChosenAndTintedOnlyWhenNot() => Headless.Run(async () =>
    {
        var states = new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra", presentOn: 1), ["p:Mini"] = State("Mini") };
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"]), new FactKeywords([new FactIs("skirt", "mini")], ["p:Mini"])]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups((_, _) => Task.FromResult<IReadOnlyDictionary<string, string>?>(new Dictionary<string, string> { ["p:Bra"] = "Bra seen", ["p:Mini"] = "Mini seen" })));
        outfit.Show(map, states);
        outfit.IsShown = true;
        await Ui.Until(() => outfit.Suggested is not null, "mesh shape's answers").ConfigureAwait(true);
        var window = new Avalonia.Controls.Window { Width = 900, Height = 700, Content = new PatchStudio.Views.Traits.OutfitView { DataContext = outfit } };
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        Avalonia.Controls.Primitives.ToggleButton Button(string label) =>
            window.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ToggleButton>().Single(b => Equals(b.Content, label));
        object? Brush(string key) => window.TryFindResource(key, window.ActualThemeVariant, out var found) ? found : null;

        var chosen = Button(PresetText.State("bra"));
        var offered = Button(PresetText.State("mini"));

        (chosen.IsChecked, chosen.Classes.Contains("suggested")).ShouldBe((true, true));
        chosen.Background.ShouldBe(Brush("ButtonSolidPrimaryBackground"));
        (offered.IsChecked, offered.Classes.Contains("suggested")).ShouldBe((false, true));
        offered.Background.ShouldBe(Brush("SemiColorPrimaryLight"));
        window.Close();
    });

    [Fact]
    public Task TheWomenAndMenSwitchAsksForOneSexAtATimeAndFollowsSyncAndWhetherMenAreAsked() => Headless.Run(() =>
    {
        using var outfit = new OutfitViewModel(_ => { }, Lookups());
        var window = new Avalonia.Controls.Window { Width = 900, Height = 700, Content = new PatchStudio.Views.Traits.OutfitView { DataContext = outfit } };
        window.Show();
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        PatchStudio.Views.Controls.Segment Segment(string label) =>
            window.GetVisualDescendants().OfType<PatchStudio.Views.Controls.Segment>().Single(s => Equals(s.Content, label));
        var (women, men) = (Segment(Strings.OutfitWomen), Segment(Strings.OutfitMen));

        (women.IsChecked, men.IsChecked).ShouldBe((true, false));
        (women.IsEnabled, men.IsEnabled).ShouldBe((!outfit.Sync, outfit.MenEnabled));
        outfit.ForMen = true;
        Avalonia.Threading.Dispatcher.UIThread.RunJobs();
        (women.IsChecked, men.IsChecked).ShouldBe((false, true));
        women.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Avalonia.Controls.Button.ClickEvent));
        (outfit.ForMen, women.IsChecked, men.IsChecked).ShouldBe((false, true, false));
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public void StyleJoinsHarnessAndLeatherToBondageWhileWholeLookAndWealthStandApart()
    {
        using var outfit = new OutfitViewModel(_ => { }, Lookups());
        var rows = outfit.Cards.SelectMany(c => c.Rows).ToList();

        rows.Single(r => r.Id == "bondage").Joined.Select(j => j.Id).ShouldBe(["harness", "leather"]);
        rows.Where(r => r.Id is "whole" or "look" or "wealth").Select(r => (r.Id, r.Joined.Count)).ShouldBe([("whole", 0), ("look", 0), ("wealth", 0)]);
    }

    [Fact]
    public Task ResetAsksToTakeBackEveryOutfitTraitOfEitherSexOnlyWhileTheProjectChangesOne() => Headless.Run(async () =>
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("sex", "female"), new FactIs("bra", "bra")], ["p:Bra"]),
            new FactKeywords([new FactIs("sex", "male"), new FactIs("bra", "bra")], ["p:BraM"]),
        ]);
        List<IReadOnlySet<string>> reset = [];
        using var outfit = new OutfitViewModel(_ => { }, new OutfitLookups((_, _) => Task.FromResult<IReadOnlyDictionary<string, string>?>(null), _ => Task.FromResult(false), Reset: reset.Add));
        bool? can = null;
        using var watch = outfit.Reset.CanExecute.Subscribe(c => can = c);

        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra"), ["p:BraM"] = State("BraM") });
        can.ShouldBe(false);
        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra", presentOn: 1), ["p:BraM"] = State("BraM") });
        can.ShouldBe(true);
        await outfit.Reset.Execute().ToTask().ConfigureAwait(true);

        reset.ShouldHaveSingleItem().ShouldBe(["p:Bra", "p:BraM"], ignoreOrder: true);
    });

    [Fact]
    public Task WhereNothingShowsOnMenOnlyWomenAreAskedAndSyncStaysOffThoughTheirKeywordsMatch() => Headless.Run(async () =>
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("sex", "female"), new FactIs("bra", "bra")], ["p:Bra"]),
            new FactKeywords([new FactIs("sex", "male"), new FactIs("bra", "bra")], ["p:BraM"]),
        ]);
        var menNothing = true;
        using var outfit = new OutfitViewModel(_ => { }, new OutfitLookups((_, _) => Task.FromResult<IReadOnlyDictionary<string, string>?>(null), _ => Task.FromResult(false), MenWearNothing: _ => Task.FromResult(menNothing)))
        {
            IsShown = true,
        };
        outfit.ForMen = true;

        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = Held("Bra", new FormKey(ModKey.FromFileName("Armory.esp"), 1)), ["p:BraM"] = Held("BraM", new FormKey(ModKey.FromFileName("Armory.esp"), 1)) });

        await Ui.Until(() => !outfit.CanMen, "men not asked").ConfigureAwait(true);
        await Pump().ConfigureAwait(true);
        (outfit.ForMen, outfit.Sync, outfit.MenEnabled, outfit.MenTip).ShouldBe((false, false, false, Strings.OutfitMenNothing));

        menNothing = false;
        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = Held("Bra", new FormKey(ModKey.FromFileName("Armory.esp"), 2)), ["p:BraM"] = Held("BraM", new FormKey(ModKey.FromFileName("Armory.esp"), 2)) });
        await Ui.Until(() => outfit.CanMen && outfit.Sync, "men asked again, synced as their keywords match").ConfigureAwait(true);
        outfit.MenTip.ShouldBe(Strings.OutfitMenTip);
    });

    [Fact]
    public Task OutOfSightARecordsMeshesAreReadOnlyOnceTheOutfitViewIsShown() => Headless.Run(async () =>
    {
        var map = new OutfitFactMap([new FactKeywords([new FactIs("piece", "armorBody", "clothingBody")], ["p:Chest"])]);
        var reads = 0;
        using var outfit = new OutfitViewModel(_ => { }, Lookups() with
        {
            SexesDiffer = _ => Task.FromResult(Interlocked.Increment(ref reads) > 0),
            MenWearNothing = _ => Task.FromResult(Interlocked.Increment(ref reads) < 0),
            Piece = _ => Task.FromResult<string?>(Interlocked.Increment(ref reads) > 0 ? "armorBody" : null),
        });

        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Chest"] = State("Chest") });
        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Chest"] = State("Chest", of: 2) });
        await Pump().ConfigureAwait(true);
        reads.ShouldBe(0);
        outfit.IsShown = true;

        await Ui.Until(() => reads == 3, "the meshes read once in sight", () => $"{reads} reads").ConfigureAwait(true);
        await Pump().ConfigureAwait(true);
        reads.ShouldBe(3);
    });

    [Theory]
    [InlineData("female", false)]
    [InlineData("male", true)]
    [InlineData("both", true)]
    public Task MenAreAskedOfAnOutfitOnlyWhereSomethingShowsOnThemAsAManWearsAMansMeshAndAWomanFallsBackToIt(string meshes, bool canMen) => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var mod = game.Mod("Armory");
        var addon = mod.ArmorAddons.AddNew("TopAA");
        addon.Race.SetTo(new FormKey(ModKey.FromFileName("Skyrim.esm"), 0x013746));
        addon.WorldModel = new GenderedItem<Model?>(meshes == "female" ? null : new Model { File = "armory/top_m.nif" }, meshes == "male" ? null : new Model { File = "armory/top_f.nif" });
        var top = mod.Armors.AddNew("Top");
        top.Name = "Top";
        top.Armature.Add(addon.ToLink());
        // the outfit keywords offered though no mod of theirs is installed, as the Outfit view asks only what they can say
        using var project = ProjectSetup.Open(game.Write(), options: Offering);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);

        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => project.Document!.OffersOutfit, "the Outfit view offered").ConfigureAwait(true);
        project.Document!.ShowsOutfit = true;
        await Ui.Until(() => project.Traits!.Outfit.CanMen == canMen, $"men asked: {canMen}").ConfigureAwait(true);
        await Pump().ConfigureAwait(true);

        project.Traits!.Outfit.CanMen.ShouldBe(canMen);
    });

    [Fact]
    public void CoveringNothingSaysForEachPieceWhetherItShowsAsUnderwear()
    {
        string?[] tips = [.. Covering.Select(f => PresetText.StateTip(f, OutfitFacts.Of(f)!.States.Single(s => s == "noCover")))];

        tips.ShouldAllBe(t => !string.IsNullOrEmpty(t));
        tips.Distinct().Count().ShouldBe(4);
        (tips[0], tips[1], tips[2], tips[3]).ShouldBe((Strings.PresetStateTipTopNoCover, Strings.PresetStateTipBraNoCover, Strings.PresetStateTipBottomNoCover, Strings.PresetStateTipPantiesNoCover));
    }

    [Fact]
    public void AFactTheRecordsDisagreeOnIsMarkedMixedAndOneNoVocabularySaysIsNotAsked()
    {
        using var outfit = new OutfitViewModel(_ => { }, Lookups());
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"])]);

        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra", presentOn: 1, of: 2) });

        Question(outfit, "bra").Answers.Single(a => a.State == "bra").IsPartial.ShouldBeTrue();
        Question(outfit, "bra").IsShown.ShouldBeTrue();
        outfit.Questions.Where(q => q.Id != "bra").ShouldAllBe(q => !q.IsShown);

        outfit.Show(map, new Dictionary<string, TraitState>());
        outfit.Unsayable.ShouldBeTrue();
        outfit.Questions.ShouldAllBe(q => !q.IsShown);
    }

    [Fact]
    public Task MeshShapeMarksItsAnswersWhileTheViewIsShownAndTakingThemWritesThemAsOneStep() => Headless.Run(async () =>
    {
        var states = new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra"), ["p:Mini"] = State("Mini") };
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"]), new FactKeywords([new FactIs("skirt", "mini")], ["p:Mini"])]);
        List<MaleFemaleGender> asked = [];
        List<IReadOnlyList<ProjectAction>> planned = [];
        using var outfit = new OutfitViewModel(
            change => planned.Add(change(states)),
            Lookups((sex, _) =>
            {
                asked.Add(sex);
                return Task.FromResult<IReadOnlyDictionary<string, string>?>(new Dictionary<string, string> { ["p:Bra"] = "Bra seen" });
            }));

        outfit.Show(map, states);
        asked.ShouldBeEmpty();
        outfit.IsShown = true;
        await Ui.Until(() => outfit.Suggested is not null, "mesh shape's answers").ConfigureAwait(true);

        asked.ShouldBe([MaleFemaleGender.Female]);
        Question(outfit, "bra").Answers.Single(a => a.IsSuggested).State.ShouldBe("bra");
        Tip(outfit, "bra", "bra").Split('\n')[^1].ShouldBe("Bra seen");
        Question(outfit, "skirt").Answers.ShouldAllBe(a => !a.IsSuggested);
        await outfit.TakeSuggested.Execute().ToTask().ConfigureAwait(true);
        planned.ShouldHaveSingleItem().Select(a => ((ApplyTrait)a).Trait).ShouldBe(["p:Bra"]);

        // answering leaves the records shown as they were, so mesh shape is not asked again and its answers stay
        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra", presentOn: 1), ["p:Mini"] = State("Mini") });
        outfit.Sync = !outfit.Sync;
        asked.Count.ShouldBe(1);
        Question(outfit, "bra").Answers.Single(a => a.IsSuggested).State.ShouldBe("bra");

        outfit.ForMen = true;
        await Ui.Until(() => asked.Count == 2, "mesh shape asked of men's meshes").ConfigureAwait(true);
        asked[1].ShouldBe(MaleFemaleGender.Male);
        outfit.IsShown = false;
        outfit.Show(map, states);
        asked.Count.ShouldBe(2);
    });

    [Fact]
    public void APieceForTheFeetAsksOnlyShoesAndLegsAndOneForTheHeadNeither()
    {
        var map = new OutfitFactMap([.. OutfitFacts.All.Select(f => new FactKeywords([new FactIs(f.Id, [.. f.States])], [$"p:{f.Id}"]))]);
        var states = OutfitFacts.All.ToDictionary(f => $"p:{f.Id}", f => State(f.Id));
        using var outfit = new OutfitViewModel(_ => { }, Lookups());
        string[] clothes = ["whole", "top", "bra", "bottom", "skirt", "panties", "chestCurtain", "cape", "nipples", "modesty"];

        outfit.Show(map, states);
        clothes.Concat(["shoes", "legs"]).ShouldAllBe(f => !Question(outfit, f).IsShown);
        Question(outfit, "piece").IsShown.ShouldBeTrue();

        states["p:piece"] = State("piece", presentOn: 1, of: 1);
        outfit.Show(new OutfitFactMap([.. map.Entries.Select(e => e.When[0].Fact == "piece" ? e with { When = [new FactIs("piece", "armorBody")] } : e)]), states);
        clothes.Concat(["shoes", "legs"]).ShouldAllBe(f => Question(outfit, f).IsShown);

        var feet = new OutfitFactMap([.. map.Entries.Select(e => e.When[0].Fact == "piece" ? e with { When = [new FactIs("piece", "clothingFeet")] } : e)]);
        outfit.Show(feet, states);
        clothes.ShouldAllBe(f => !Question(outfit, f).IsShown);
        Question(outfit, "shoes").IsShown.ShouldBeTrue();

        outfit.Show(new OutfitFactMap([.. map.Entries.Select(e => e.When[0].Fact == "piece" ? e with { When = [new FactIs("piece", "helmet")] } : e)]), states);
        Question(outfit, "shoes").IsShown.ShouldBeFalse();
        Question(outfit, "piece").IsShown.ShouldBeTrue();
    }

    [Fact]
    public Task WithMeshShapeOffTheSlotStillSuggestsThePieceSayingWhyAndTakingItWritesItsKeyword() => Headless.Run(async () =>
    {
        using var panel = await TraitsWindow.Show(
            [BuiltPatchers.Get("outfit"), BuiltPatchers.Get("vanilla")], Offering,
            shape: a => a.BodyTemplate = new BodyTemplate { FirstPersonFlags = (BipedObjectFlag)Contract.BipedSlotFlags.Of([32]), ArmorType = ArmorType.LightArmor },
            keywords: ["ArmorCuirass", "ClothingBody"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;
        await Ui.Until(() => Question(outfit, "piece").IsShown, "the piece question").ConfigureAwait(true);

        outfit.IsShown = true;
        await Ui.Until(() => outfit.Suggested is not null, "the suggestions").ConfigureAwait(true);

        Chosen(outfit, "piece").ShouldBeNull();
        Question(outfit, "piece").Answers.Single(a => a.IsSuggested).State.ShouldBe("armorBody");
        Tip(outfit, "piece", "armorBody").Split('\n')[^1].ShouldBe("Covers the Body slot");
        await outfit.TakeSuggested.Execute().ToTask().ConfigureAwait(true);
        Said(panel).ShouldContain("+vanilla:ArmorCuirass");
    });

    [Fact]
    public Task TheOutfitViewIsOfferedForArmorAloneAndLeavingArmorGoesBackToTraits() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Plate");
        armory.Weapons.AddNew("Sword");
        using var project = Projects.ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor listed").ConfigureAwait(true);
        Projects.ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => project.Document!.OffersOutfit, "the Outfit view offered").ConfigureAwait(true);
        project.Document!.ShowsOutfit = true;

        project.Records.Kind = project.Records.Kinds.Single(k => k.Name == "Weapon");
        await Ui.Until(() => project.Records.Rows.Count == 1 && project.Records.Rows[0].Kind.Name == "Weapon", "the sword listed").ConfigureAwait(true);
        Projects.ProjectSetup.Select(project, project.Records.Rows.Single());

        await Ui.Until(() => !project.Document.OffersOutfit, "the Outfit view no longer offered").ConfigureAwait(true);
        project.Document.ShowsTraits.ShouldBeTrue();
    });

    [Fact]
    public Task CoveringAllTakesOffWhatIsUnderneathAndSaysEveryAreaCovered() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra", "outfit:SLA_Brabikini"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        Question(outfit, "whole").Answers.Single(a => a.State == "coversAll").IsChosen = true;
        await Ui.Until(() => panel.Acted.Count > 0, "covers all said").ConfigureAwait(true);

        Said(panel).ShouldContain("+outfit:AND_CoversAll");
        Said(panel).ShouldContain("-outfit:AND_Bra");
        Said(panel).ShouldContain("-outfit:SLA_Brabikini");
        Said(panel).ShouldContain("+outfit:CoveredNipples");
        Said(panel).ShouldContain("+outfit:CoveredGenitals");
        Said(panel).ShouldNotContain("+outfit:CoveredNipplesM");
    });

    [Fact]
    public Task MensAnswersReadAndWriteMensKeywordsAndThoseOfNoSexLeavingWomensAlone() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        outfit.ForMen = true;
        Chosen(outfit, "bra").ShouldBeNull();
        Question(outfit, "skirt").Answers.Single(a => a.State == "short").IsChosen = true;
        await Ui.Until(() => panel.Acted.Count > 0, "the skirt said").ConfigureAwait(true);

        var said = Said(panel);
        said.ShouldNotBeEmpty();
        said.ShouldAllBe(t => t.StartsWith('+'));
        said.ShouldContain("+outfit:ORF_ShortSkirt");
        said.ShouldContain("+outfit:AND_Miniskirt_Male");
        said.ShouldNotContain("+outfit:SLA_MiniSkirt");
        said.ShouldNotContain("+outfit:AND_Miniskirt");
    });

    [Fact]
    public void EveryQuestionHasOneCardAndACardShowsWhileAnyOfItsQuestionsDoes()
    {
        var map = new OutfitFactMap([new FactKeywords([new FactIs("shoes", "heels")], ["p:Heels"])]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups());

        // a detail asked beside two rows, as flash risk beside a short skirt or its curtain, is in either's card
        outfit.Cards.SelectMany(c => c.Questions).Distinct().ShouldBe(outfit.Questions, ignoreOrder: true);
        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Heels"] = State("Heels") });

        outfit.Cards.Where(c => c.IsShown).Select(c => c.Title).ShouldBe([Strings.OutfitCardLegs]);
    }

    [Theory]
    [InlineData(new[] { "outfit:AND_Bra", "outfit:AND_Bra_Male" }, true)]
    [InlineData(new[] { "outfit:AND_Bra" }, false)]
    [InlineData(new[] { "outfit:ORF_ShortSkirt" }, true)]
    public Task SyncStartsOnWhereWomensAndMensKeywordsAgreeAndOffWhereTheyDiffer(string[] applied, bool synced) => Headless.Run(async () =>
    {
        using var panel = await Shown(applied).ConfigureAwait(true);

        await Ui.Until(() => panel.Traits.Outfit.Sync == synced, $"sync {synced}").ConfigureAwait(true);
    });

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public Task WithNothingSaidOfEitherSexSyncFollowsWhetherTheMeshesDiffer(bool meshesDiffer, bool synced) => Headless.Run(async () =>
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("sex", "female", "both"), new FactIs("bra", "bra")], ["p:Bra"]),
            new FactKeywords([new FactIs("piece", "armorBody")], ["p:Cuirass"]),
        ]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups(sexesDiffer: meshesDiffer)) { IsShown = true };

        // a keyword of no sex says nothing of whether the sexes differ
        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra"), ["p:Cuirass"] = State("Cuirass", presentOn: 1) });

        await Ui.Until(() => outfit.Sync == synced, $"sync {synced}").ConfigureAwait(true);
    });

    [Theory]
    [InlineData(true, false, new[] { "p:Bra" })]
    [InlineData(false, true, new[] { "p:Bra", "p:BraM" })]
    public Task AutoTakesMeshShapesAnswersForBothSexesOnlyWhereTheirMeshesAreAlikeUnsyncingOtherwise(bool meshesDiffer, bool synced, string[] applied) => Headless.Run(async () =>
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("sex", "female"), new FactIs("bra", "bra")], ["p:Bra"]),
            new FactKeywords([new FactIs("sex", "male"), new FactIs("bra", "bra")], ["p:BraM"]),
        ]);
        var states = new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra"), ["p:BraM"] = State("BraM") };
        List<IReadOnlyList<ProjectAction>> planned = [];
        using var outfit = new OutfitViewModel(change => planned.Add(change(states)), Lookups((_, _) => Task.FromResult<IReadOnlyDictionary<string, string>?>(new Dictionary<string, string> { ["p:Bra"] = "Bra seen" }), meshesDiffer));
        outfit.Show(map, states);
        outfit.Sync = true;
        outfit.IsShown = true;
        await Ui.Until(() => outfit.Suggested is not null, "mesh shape's answers").ConfigureAwait(true);

        await outfit.TakeSuggested.Execute().ToTask().ConfigureAwait(true);

        outfit.Sync.ShouldBe(synced);
        planned.ShouldHaveSingleItem().Select(a => ((ApplyTrait)a).Trait).ShouldBe(applied, ignoreOrder: true);
    });

    [Fact]
    public Task WithSyncNotLetTurnItselfOnNewRecordsOnlyTurnItOffAndTheUsersOnStandsWhereTheyMatch() => Headless.Run(async () =>
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("sex", "female"), new FactIs("bra", "bra")], ["p:Bra"]),
            new FactKeywords([new FactIs("sex", "male"), new FactIs("bra", "bra")], ["p:BraM"]),
        ]);
        using var outfit = new OutfitViewModel(_ => { }, new OutfitLookups((_, _) => Task.FromResult<IReadOnlyDictionary<string, string>?>(null), _ => Task.FromResult(false), () => false));
        var record = new FormKey(ModKey.FromFileName("Armory.esp"), 1);
        var other = new FormKey(ModKey.FromFileName("Armory.esp"), 2);
        static Dictionary<string, TraitState> Alike(FormKey on) => new() { ["p:Bra"] = Held("Bra", on), ["p:BraM"] = Held("BraM", on) };

        outfit.Show(map, Alike(record));
        await Pump().ConfigureAwait(true);
        outfit.Sync.ShouldBeFalse();

        outfit.Sync = true;
        outfit.Show(map, Alike(other));
        await Pump().ConfigureAwait(true);
        outfit.Sync.ShouldBeTrue();

        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = Held("Bra", record), ["p:BraM"] = Held("BraM", record, on: false) });
        await Ui.Until(() => !outfit.Sync, "unsynced where the sexes' keywords differ").ConfigureAwait(true);
    });

    [Theory]
    [InlineData(false, "+p:BraM")]
    [InlineData(true, "-p:Bra")]
    public Task SyncingByHandGivesTheOtherSexTheAnswersOfTheSexAsked(bool men, string written) => Headless.Run(async () =>
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("sex", "female"), new FactIs("bra", "bra")], ["p:Bra"]),
            new FactKeywords([new FactIs("sex", "male"), new FactIs("bra", "bra")], ["p:BraM"]),
        ]);
        var states = new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra", presentOn: 1), ["p:BraM"] = State("BraM") };
        List<IReadOnlyList<ProjectAction>> planned = [];
        using var outfit = new OutfitViewModel(change => planned.Add(change(states)), Lookups());
        outfit.Show(map, states);
        await Ui.Until(() => !outfit.Sync, "unsynced where the sexes differ").ConfigureAwait(true);
        outfit.ForMen = men;

        outfit.Sync = true;

        planned.ShouldHaveSingleItem().Select(a => a switch { ApplyTrait t => "+" + t.Trait, RemoveTrait t => "-" + t.Trait, _ => "?" }).ShouldBe([written]);
    });

    [Fact]
    public Task SyncIsSetForNewRecordsAloneSoTheUsersChoiceStandsAsTheirAnswersComeBack() => Headless.Run(async () =>
    {
        var map = new OutfitFactMap([new FactKeywords([new FactIs("sex", "female", "both"), new FactIs("bra", "bra")], ["p:Bra"])]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups(sexesDiffer: false));
        var states = new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra") };
        outfit.Show(map, states);
        await Ui.Until(() => outfit.Sync, "synced").ConfigureAwait(true);

        outfit.Sync = false;
        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra", presentOn: 1) });
        outfit.Sync.ShouldBeFalse();

        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra", of: 2) });
        await Ui.Until(() => outfit.Sync, "synced for the new records").ConfigureAwait(true);
    });

    [Fact]
    public Task SyncedAnAnswerGoesOnForWomenAndMenAlikeAndWhereTheyDifferTheFactIsMixed() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        outfit.Sync = true;
        Question(outfit, "bra").Answers.Single(a => a.State == "bra").IsPartial.ShouldBeTrue();
        Question(outfit, "skirt").Answers.Single(a => a.State == "short").IsChosen = true;
        await Ui.Until(() => panel.Acted.Count > 0, "the skirt said").ConfigureAwait(true);

        Said(panel).ShouldContain("+outfit:AND_Miniskirt");
        Said(panel).ShouldContain("+outfit:AND_Miniskirt_Male");
        Said(panel).ShouldContain("+outfit:SLA_MiniSkirt");
        Said(panel).ShouldContain("+outfit:ORF_ShortSkirt");
    });

    [Fact]
    public Task OnlyModestyAnswersChangingWhatThePieceCountsAsCoveringAreOffered() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra"]).ConfigureAwait(true);

        // a piece in none of the slots DFFMA reads takes only the keywords for any slot
        Question(panel.Traits.Outfit, "modesty").Answers.Select(a => a.State).ShouldBe(["noModestyTop", "noModestyBottom", "noModestyAll"]);
    });

    [Fact]
    public Task AStateNoInstalledKeywordTellsApartIsNotOffered() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        // only SAKR says low-cut apart from cleavage
        Question(outfit, "top").Answers.Select(a => a.State).ShouldBe(["covered", "cleavage", "noCover"]);
        Question(outfit, "top").Answers.Single(a => a.State == "cleavage").IsChosen = true;
        await Ui.Until(() => panel.Acted.Count > 0, "cleavage said").ConfigureAwait(true);
        Said(panel).ShouldContain("+outfit:ORF_Cleavage");
    });

    [Fact]
    public Task EachQuestionIsARowOfItsAnswersWithNoNoneAndItsSeeThroughAsAList() => Headless.Run(() =>
    {
        using var errors = PatchStudio.Tests.Views.BindingErrors.Capture();
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("bra", "bra"), new FactIs("braSheer", "opaque")], ["p:Bra"]),
            new FactKeywords([new FactIs("bra", "bra"), new FactIs("braSheer", "high")], ["p:BraT"]),
            new FactKeywords([new FactIs("bra", "pasties")], ["p:Pasties"]),
        ]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups());
        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra", presentOn: 1), ["p:BraT"] = State("BraT"), ["p:Pasties"] = State("Pasties") });
        var window = new Avalonia.Controls.Window { Width = 900, Height = 600, Content = new PatchStudio.Views.Traits.OutfitView { DataContext = outfit } };
        window.Show();
        window.UpdateLayout();
        var toggles = window.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ToggleButton>().Where(b => b.DataContext is OutfitAnswer).ToList();
        var label = window.GetVisualDescendants().OfType<Avalonia.Controls.TextBlock>()
            .Single(t => t.Text == PresetText.Fact("bra") && t.FindAncestorOfType<Avalonia.Controls.Primitives.ToggleButton>() is null);

        toggles.Select(t => ((OutfitAnswer)t.DataContext!).State).ShouldBe(["bra", "pasties"]);
        // synced, whose answers are asked is not a choice
        outfit.Sync = true;
        window.UpdateLayout();
        var sides = window.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ToggleButton>()
            .Where(b => b.Content is string text && (text == Strings.OutfitWomen || text == Strings.OutfitMen)).ToList();
        sides.Count.ShouldBe(2);
        sides.ShouldAllBe(b => !b.IsEffectivelyEnabled);
        outfit.Sync = false;
        window.UpdateLayout();
        var rows = outfit.Cards.SelectMany(c => c.Rows).ToHashSet();
        window.GetVisualDescendants().OfType<Avalonia.Controls.Presenters.ContentPresenter>().Where(p => p.DataContext is OutfitQuestion { IsRowShown: false } q && rows.Contains(q))
            .ShouldAllBe(p => !p.IsVisible);
        var see = window.GetVisualDescendants().OfType<Avalonia.Controls.ComboBox>().ShouldHaveSingleItem();
        see.IsEffectivelyVisible.ShouldBeTrue();
        ((OutfitAnswer)see.SelectedItem!).State.ShouldBe("opaque");
        // the label above its answers, both from the card's left edge
        var (labelAt, answersAt) = (Avalonia.VisualExtensions.TranslatePoint(label, default, window)!.Value, Avalonia.VisualExtensions.TranslatePoint(toggles[0], default, window)!.Value);
        answersAt.Y.ShouldBeGreaterThan(labelAt.Y + label.Bounds.Height - 1);
        answersAt.X.ShouldBe(labelAt.X, 1);
        // the strip's ends are rounded and the last button ends inside it, so its rounded end is not clipped
        var strip = toggles[^1].FindAncestorOfType<Avalonia.Controls.ItemsControl>()!;
        (toggles[0].CornerRadius.TopLeft, toggles[^1].CornerRadius.TopRight).ShouldBe((3, 3));
        (Avalonia.VisualExtensions.TranslatePoint(toggles[^1], default, strip)!.Value.X + toggles[^1].Bounds.Width).ShouldBeLessThanOrEqualTo(strip.Bounds.Width);
        errors.Logged.ShouldBeEmpty();
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public void UnpressingTheChosenAnswerSaysNoneAndTakesItsKeywordOff()
    {
        var states = new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra", presentOn: 1) };
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"])]);
        List<IReadOnlyList<ProjectAction>> planned = [];
        using var outfit = new OutfitViewModel(change => planned.Add(change(states)), Lookups());
        outfit.Show(map, states);

        Question(outfit, "bra").Answers.Single(a => a.State == "bra").IsChosen = false;

        planned.ShouldHaveSingleItem().ShouldBe([new RemoveTrait("p:Bra", states["p:Bra"].Records)]);
    }

    [Fact]
    public void BeforeThePieceIsSaidWhatTheKeywordsAlreadySayIsStillShown()
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("piece", "armorBody")], ["p:Cuirass"]),
            new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"]),
            new FactKeywords([new FactIs("top", "covered")], ["p:Top"]),
        ]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups());

        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Cuirass"] = State("Cuirass"), ["p:Bra"] = State("Bra", presentOn: 1), ["p:Top"] = State("Top") });

        Question(outfit, "piece").IsShown.ShouldBeTrue();
        Question(outfit, "bra").IsShown.ShouldBeTrue();
        Question(outfit, "top").IsShown.ShouldBeFalse();
    }

    [Fact]
    public Task UnderwearSaysItIsBeneathOnceThereIsASkirt() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:SLA_MiniSkirt"]).ConfigureAwait(true);

        Question(panel.Traits.Outfit, "panties").Label.ShouldBe(Strings.OutfitUnderwearBeneath);
        Question(panel.Traits.Outfit, "panties").LabelTip.ShouldBe(Strings.OutfitUnderwearTip);
    });

    [Fact]
    public Task ADetailWithOneAnswerIsAButtonBesideItsRow() => Headless.Run(() =>
    {
        using var errors = PatchStudio.Tests.Views.BindingErrors.Capture();
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("top", "covered")], ["p:Top"]),
            new FactKeywords([new FactIs("topTight", "tight")], ["p:Tight"]),
        ]);
        var states = new Dictionary<string, TraitState> { ["p:Top"] = State("Top", presentOn: 1), ["p:Tight"] = State("Tight") };
        List<IReadOnlyList<ProjectAction>> planned = [];
        using var outfit = new OutfitViewModel(change => planned.Add(change(states)), Lookups());
        outfit.Show(map, states);
        var window = new Avalonia.Controls.Window { Width = 900, Height = 600, Content = new PatchStudio.Views.Traits.OutfitView { DataContext = outfit } };
        window.Show();
        window.UpdateLayout();

        window.GetVisualDescendants().OfType<Avalonia.Controls.ComboBox>().Where(c => c.IsEffectivelyVisible).ShouldBeEmpty();
        var tight = window.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ToggleButton>().Single(b => b.DataContext is OutfitAnswer { State: "tight" });
        tight.IsEffectivelyVisible.ShouldBeTrue();
        tight.IsChecked = true;
        planned.ShouldHaveSingleItem().ShouldBe([new ApplyTrait("p:Tight", states["p:Tight"].Records)]);
        errors.Logged.ShouldBeEmpty();
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public void BondageHarnessAndLeatherAreOneStyleRowOfTogglesEachSayingItsOwn()
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("bondage", "bondage")], ["p:Bondage"]),
            new FactKeywords([new FactIs("harness", "harness")], ["p:Harness"]),
            new FactKeywords([new FactIs("leather", "leather")], ["p:Leather"]),
        ]);
        var states = new Dictionary<string, TraitState> { ["p:Bondage"] = State("Bondage", presentOn: 1), ["p:Harness"] = State("Harness"), ["p:Leather"] = State("Leather") };
        List<IReadOnlyList<ProjectAction>> planned = [];
        using var outfit = new OutfitViewModel(change => planned.Add(change(states)), Lookups());
        outfit.Show(map, states);
        var row = outfit.Cards[0].Rows.Single(r => r.Id == "bondage");

        (row.Label, row.IsRowShown).ShouldBe((Strings.OutfitStyle, true));
        row.Strip.Select(a => (a.State, a.IsChosen)).ShouldBe([("bondage", true), ("harness", false), ("leather", false)]);
        outfit.Cards[0].Rows.ShouldNotContain(r => r.Id == "harness" || r.Id == "leather");
        row.Strip.Single(a => a.State == "harness").IsChosen = true;
        planned.ShouldHaveSingleItem().ShouldBe([new ApplyTrait("p:Harness", states["p:Harness"].Records)]);
    }

    [Fact]
    public Task ShowingTheRecordsAgainLeavesEveryListAsItWasAndWritesNothing() => Headless.Run(() =>
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("bra", "bra"), new FactIs("braSheer", "opaque")], ["p:Bra"]),
            new FactKeywords([new FactIs("bra", "bra"), new FactIs("braSheer", "high")], ["p:BraT"]),
            new FactKeywords([new FactIs("skirt", "mini"), new FactIs("skirtSheer", "opaque")], ["p:Mini"]),
            new FactKeywords([new FactIs("skirt", "mini"), new FactIs("skirtSheer", "medium")], ["p:MiniT"]),
            new FactKeywords([new FactIs("top", "covered"), new FactIs("topSheer", "opaque")], ["p:Top"]),
            new FactKeywords([new FactIs("top", "covered"), new FactIs("topSheer", "high")], ["p:TopT"]),
            new FactKeywords([new FactIs("top", "covered")], ["p:TopAny"]),
        ]);
        var states = new Dictionary<string, TraitState>
        {
            ["p:Bra"] = State("Bra", presentOn: 1),
            ["p:BraT"] = State("BraT"),
            ["p:Mini"] = State("Mini"),
            ["p:MiniT"] = State("MiniT", presentOn: 1),
            ["p:Top"] = State("Top"),
            ["p:TopT"] = State("TopT"),
            ["p:TopAny"] = State("TopAny", presentOn: 1),
        };
        List<IReadOnlyList<ProjectAction>> planned = [];
        using var outfit = new OutfitViewModel(change => planned.Add(change(states)), Lookups());
        outfit.Show(map, states);
        var window = new Avalonia.Controls.Window { Width = 1200, Height = 800, Content = new PatchStudio.Views.Traits.OutfitView { DataContext = outfit } };
        window.Show();
        window.UpdateLayout();
        string?[] Picked() => [.. window.GetVisualDescendants().OfType<Avalonia.Controls.ComboBox>().Where(c => c.IsEffectivelyVisible).Select(c => (c.SelectedItem as OutfitAnswer)?.State)];
        // the top's see-through says nothing, so its list shows what saying it would take
        Picked().ShouldBe(["opaque", "opaque", "medium"]);

        for (var i = 0; i < 4; i++)
        {
            outfit.Show(map, states);
            window.UpdateLayout();
            Picked().ShouldBe(["opaque", "opaque", "medium"], $"render {i}");
        }
        planned.ShouldBeEmpty();
        window.Close();
        return Task.CompletedTask;
    });

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public Task CoveringAllLeavesOutAnswersOnlyVocabulariesReadingItAsCoveringCouldGive(bool men, bool covered) => Headless.Run(async () =>
    {
        using var panel = await TraitsWindow.Show([BuiltPatchers.Get("outfit")], Offering, applied: [men ? "outfit:AND_CoversAll_Male" : "outfit:AND_CoversAll"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;
        await Ui.Until(() => Question(outfit, "whole").IsShown, "the outfit questions").ConfigureAwait(true);
        outfit.Sync = false;
        outfit.ForMen = men;

        await Ui.Until(() => Chosen(outfit, "whole") == "coversAll", "covering all read").ConfigureAwait(true);
        Question(outfit, "top").Answers.Any(a => a.State == "covered").ShouldBe(covered);
        Question(outfit, "top").Answers.ShouldContain(a => a.State == "cleavage");
    });

    [Fact]
    public void FlashRiskIsAskedBesideAShortSkirtInPlaceOfItsCurtainsAndElseBesideItsCurtain()
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("skirt", "short", "mini")], ["p:Mini"]),
            new FactKeywords([new FactIs("pelvicCurtain", "curtain")], ["p:Front"]),
            new FactKeywords([new FactIs("assCurtain", "curtain")], ["p:Rear"]),
            new FactKeywords([new FactIs("pelvicFlashRisk", "low")], ["p:FrontLow"]),
            new FactKeywords([new FactIs("assFlashRisk", "low")], ["p:RearLow"]),
        ]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups());
        var hips = outfit.Cards.Single(c => c.Rows.Any(r => r.Id == "skirt"));
        OutfitQuestion Row(string id) => outfit.Cards.SelectMany(c => c.Rows).Single(r => r.Id == id);
        Dictionary<string, TraitState> States(params string[] present) =>
            CurtainTraits.ToDictionary(n => $"p:{n}", n => State(n, presentOn: present.Contains(n) ? 1 : 0));

        outfit.Show(map, States("Mini"));
        Row("pelvicCurtain").IsRowShown.ShouldBeFalse();
        Row("assCurtain").IsRowShown.ShouldBeFalse();
        Row("skirt").ShownDetails.Select(d => d.Id).ShouldBe(["pelvicFlashRisk", "assFlashRisk"]);

        outfit.Show(map, States("Front"));
        Row("skirt").ShownDetails.ShouldBeEmpty();
        Row("pelvicCurtain").ShownDetails.Select(d => d.Id).ShouldBe(["pelvicFlashRisk"]);
        hips.Questions.Count(q => q.Id == "pelvicFlashRisk").ShouldBe(1);
    }

    [Fact]
    public void ASheerKeywordWithoutGradesIsOneSeeThroughToggleNamingTheGradesItStandsFor()
    {
        var map = new OutfitFactMap([new FactKeywords([new FactIs("top", "covered")], ["p:Top"]), new FactKeywords([new FactIs("topSheer", "low", "medium", "high")], ["p:Sheer"])]);
        using var outfit = new OutfitViewModel(_ => { }, Lookups());

        outfit.Show(map, new Dictionary<string, TraitState> { ["p:Top"] = State("Top", presentOn: 1), ["p:Sheer"] = State("Sheer") });

        var sheer = Question(outfit, "topSheer");
        sheer.IsShown.ShouldBeTrue();
        sheer.Switch.ShouldNotBeNull().Label.ShouldBe(Strings.OutfitDetailSheer);
        sheer.Switch.Tip!.ShouldStartWith($"{PresetText.State("low")} / {PresetText.State("medium")} / {PresetText.State("high")}\n{Strings.OutfitMergedTip}");
    }

    [Fact]
    public Task APieceTheSlotsSayIsTakenAsSaidSoTheBodyIsAskedWithoutWritingIt() => Headless.Run(async () =>
    {
        var map = new OutfitFactMap(
        [
            new FactKeywords([new FactIs("piece", "armorBody", "clothingBody")], ["p:Chest"]),
            new FactKeywords([new FactIs("piece", "helmet", "hat")], ["p:Head"]),
            new FactKeywords([new FactIs("top", "covered")], ["p:Top"]),
        ]);
        var states = new Dictionary<string, TraitState> { ["p:Chest"] = State("Chest"), ["p:Head"] = State("Head"), ["p:Top"] = State("Top") };
        List<IReadOnlyList<ProjectAction>> planned = [];
        var slots = "armorBody";
        using var outfit = new OutfitViewModel(change => planned.Add(change(states)), Lookups() with { Piece = _ => Task.FromResult<string?>(slots) }) { IsShown = true };

        outfit.Show(map, states);
        await Ui.Until(() => Question(outfit, "top").IsShown, "the body asked").ConfigureAwait(true);

        var piece = Question(outfit, "piece");
        Chosen(outfit, "piece").ShouldBeNull();
        var body = piece.Answers.Single(a => a.IsSuggested);
        body.State.ShouldBe("armorBody");
        body.Tip!.Split('\n')[^1].ShouldBe(Strings.OutfitPieceFromSlots);
        planned.ShouldBeEmpty();

        // a piece a keyword says wins over the slots
        var said = new Dictionary<string, TraitState>(states) { ["p:Head"] = State("Head", presentOn: 1) };
        outfit.Show(map, said);
        Question(outfit, "top").IsShown.ShouldBeFalse();
    });

    private static readonly string[] CurtainTraits = ["Mini", "Front", "Rear", "FrontLow", "RearLow"];

    private static OutfitLookups Lookups(Func<MaleFemaleGender, CancellationToken, Task<IReadOnlyDictionary<string, string>?>>? suggestions = null, bool sexesDiffer = false) =>
        new(suggestions ?? ((_, _) => Task.FromResult<IReadOnlyDictionary<string, string>?>(null)), _ => Task.FromResult(sexesDiffer));

    // a Trait of one record, on it or not
    private static TraitState Held(string name, FormKey record, bool on = true)
    {
        var patcher = new Contract.PatcherManifest("p", "p", new Version(1, 0), Contract.HostContract.Version);
        HashSet<FormKey> present = on ? [record] : [];
        return new(new SessionTrait($"p:{name}", patcher, new FakeTrait(name, _ => [])), [record], present, present, new HashSet<FormKey>());
    }

    // lets a sync the records call for settle
    private static async Task Pump()
    {
        for (var i = 0; i < 10; i++)
        {
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
    }

    private static TraitState State(string name, int presentOn = 0, int of = 1)
    {
        List<FormKey> records = [.. Enumerable.Range(1, of).Select(i => new FormKey(ModKey.FromFileName("Armory.esp"), (uint)i))];
        HashSet<FormKey> present = [.. records.Take(presentOn)];
        var patcher = new Contract.PatcherManifest("p", "p", new Version(1, 0), Contract.HostContract.Version);
        return new(new SessionTrait($"p:{name}", patcher, new FakeTrait(name, _ => [])), records, present, present, new HashSet<FormKey>());
    }

    private static async Task<TraitsWindow> Shown(string[] applied)
    {
        var panel = await TraitsWindow.Show([BuiltPatchers.Get("outfit")], Offering, applied: applied).ConfigureAwait(true);
        await Ui.Until(() => Question(panel.Traits.Outfit, "bra").IsShown, "the outfit questions").ConfigureAwait(true);
        return panel;
    }

    private static OutfitQuestion Question(OutfitViewModel outfit, string fact) => outfit.Questions.Single(q => q.Id == fact);

    private static string Tip(OutfitViewModel outfit, string fact, string state) => Question(outfit, fact).Answers.Single(a => a.State == state).Tip!;

    private static string Odds(System.Text.CompositeFormat format, double odds) => Formats.Format(format, odds.ToString("P0", System.Globalization.CultureInfo.CurrentCulture));

    // the keywords an answer's tip says it applies
    private static string[] Applied(OutfitAnswer answer)
    {
        var prefix = Formats.Format(Formats.OutfitAppliesTip, string.Empty);
        var line = answer.Tip!.Split('\n').Single(l => l.StartsWith(prefix, StringComparison.Ordinal));
        return line[prefix.Length..].Split(Strings.ListSeparator);
    }

    private static string? Chosen(OutfitViewModel outfit, string fact) => Question(outfit, fact).Answers.SingleOrDefault(a => a.IsChosen)?.State;

    private static List<string> Said(TraitsWindow panel) =>
    [
        .. panel.Acted.Select(a => a switch
        {
            ApplyTrait apply => $"+{apply.Trait}",
            RemoveTrait remove => $"-{remove.Trait}",
            _ => a.ToString() ?? "",
        }),
    ];
}
