// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using PatchStudio.Contract.Facts;
using PatchStudio.Core.Facts;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>The Outfit mode asks what the selected records are, fact by fact, and writes each answer to every outfit vocabulary at once.</summary>
public sealed class OutfitTests
{
    private static readonly SessionOptions Offering = SessionOptions.Default with { OffersMissing = true };

    [Fact]
    public Task AsksWhatTheAnswersSoFarCallForReadingWhatTheKeywordsSay() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        Chosen(outfit, "sex").ShouldBe("female");
        Chosen(outfit, "bra").ShouldBe("bra");
        Chosen(outfit, "braSheer").ShouldBe("opaque");
        Question(outfit, "top").IsShown.ShouldBeTrue();
        Chosen(outfit, "top").ShouldBeNull();
        Question(outfit, "skirt").IsShown.ShouldBeTrue();
        Question(outfit, "skirtSheer").IsShown.ShouldBeFalse();
        Question(outfit, "chestFlashRisk").IsShown.ShouldBeFalse();
        Question(outfit, "bra").Answers.Select(a => a.Label).ShouldBe(
            [Strings.PresetNone, PresetText.State("bra"), PresetText.State("bikini"), PresetText.State("microBikini"), PresetText.State("pasties"), PresetText.State("noCover")]);
        outfit.Unsayable.ShouldBeFalse();
    });

    [Fact]
    public Task AnAnswerGoesOnInEveryVocabularyAndNoneTakesOffWhatTheProjectPutOn() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra", "outfit:SLA_Brabikini"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        Question(outfit, "skirt").Answers.Single(a => a.State == "mini").IsChosen = true;
        await Ui.Until(() => panel.Acted.Count > 0, "the skirt said").ConfigureAwait(true);
        // a miniskirt asks how far it flashes, ANDD's default medium
        Said(panel).ShouldBe(["+outfit:AND_Miniskirt", "+outfit:AND_PelvicFlashRisk", "+outfit:AND_AssFlashRisk", "+outfit:SLA_MiniSkirt", "+outfit:ORF_ShortSkirt"], ignoreOrder: true);

        panel.Acted.Clear();
        Question(outfit, "bra").Answers.Single(a => a.State == OutfitFacts.None).IsChosen = true;
        await Ui.Until(() => panel.Acted.Count > 0, "the bra taken off").ConfigureAwait(true);
        Said(panel).ShouldBe(["-outfit:AND_Bra", "-outfit:SLA_Brabikini"], ignoreOrder: true);
    });

    [Fact]
    public void AFactTheRecordsDisagreeOnIsMarkedMixedAndOneNoVocabularySaysIsNotAsked()
    {
        using var outfit = new OutfitViewModel(_ => { }, _ => Task.FromResult<FactReading?>(null));
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"])]);

        outfit.Show(map, new FactReading(new Dictionary<string, string>(), new HashSet<string> { "bra" }), new HashSet<string> { "p:Bra" });

        Question(outfit, "bra").IsMixed.ShouldBeTrue();
        Question(outfit, "bra").IsShown.ShouldBeTrue();
        outfit.Questions.Where(q => q.Id != "bra").ShouldAllBe(q => !q.IsShown);

        outfit.Show(map, new FactReading(new Dictionary<string, string>(), new HashSet<string>()), new HashSet<string>());
        outfit.Unsayable.ShouldBeTrue();
        outfit.Questions.ShouldAllBe(q => !q.IsShown);
    }

    [Fact]
    public Task CoverageMarksItsAnswersWhileTheViewIsShownAndTakingThemWritesThemAsOneStep() => Headless.Run(async () =>
    {
        var record = new Mutagen.Bethesda.Plugins.FormKey(Mutagen.Bethesda.Plugins.ModKey.FromFileName("Armory.esp"), 1);
        var patcher = new Contract.PatcherManifest("p", "p", new Version(1, 0), Contract.HostContract.Version);
        TraitState State(string name) => new(new SessionTrait($"p:{name}", patcher, new FakeTrait(name, _ => [])), [record], new HashSet<Mutagen.Bethesda.Plugins.FormKey>(),
            new HashSet<Mutagen.Bethesda.Plugins.FormKey>(), new HashSet<Mutagen.Bethesda.Plugins.FormKey>());
        var states = new Dictionary<string, TraitState> { ["p:Bra"] = State("Bra"), ["p:Mini"] = State("Mini") };
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"]), new FactKeywords([new FactIs("skirt", "mini")], ["p:Mini"])]);
        var asked = 0;
        List<IReadOnlyList<ProjectAction>> planned = [];
        using var outfit = new OutfitViewModel(
            change => planned.Add(change(states)),
            _ =>
            {
                asked++;
                return Task.FromResult<FactReading?>(new FactReading(new Dictionary<string, string> { ["bra"] = "bra" }, new HashSet<string>()));
            });

        outfit.Show(map, new FactReading(new Dictionary<string, string>(), new HashSet<string>()), states.Keys.ToHashSet());
        asked.ShouldBe(0);
        outfit.IsShown = true;
        await Ui.Until(() => outfit.Suggested is not null, "coverage's answers").ConfigureAwait(true);

        asked.ShouldBe(1);
        Question(outfit, "bra").Answers.Single(a => a.IsSuggested).State.ShouldBe("bra");
        Question(outfit, "skirt").Answers.ShouldAllBe(a => !a.IsSuggested);
        await outfit.TakeSuggested.Execute().ToTask().ConfigureAwait(true);
        planned.ShouldHaveSingleItem().Select(a => ((ApplyTrait)a).Trait).ShouldBe(["p:Bra"]);
        outfit.IsShown = false;
        outfit.Show(map, new FactReading(new Dictionary<string, string>(), new HashSet<string>()), states.Keys.ToHashSet());
        asked.ShouldBe(1);
    });

    [Fact]
    public Task WithCoverageOffTheFormIsFilledFromTheKeywordsAloneAndNothingIsSuggested() => Headless.Run(async () =>
    {
        using var panel = await Shown(["outfit:AND_Bra"]).ConfigureAwait(true);
        var outfit = panel.Traits.Outfit;

        outfit.IsShown = true;
        await Ui.Until(() => !outfit.Suggesting, "the reading to end").ConfigureAwait(true);

        outfit.Suggested.ShouldBeNull();
        outfit.Questions.SelectMany(q => q.Answers).ShouldAllBe(a => !a.IsSuggested);
        Chosen(outfit, "bra").ShouldBe("bra");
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

    private static async Task<TraitsWindow> Shown(string[] applied)
    {
        var panel = await TraitsWindow.Show([BuiltPatchers.Get("outfit")], Offering, applied: applied).ConfigureAwait(true);
        await Ui.Until(() => Question(panel.Traits.Outfit, "bra").IsShown, "the outfit questions").ConfigureAwait(true);
        return panel;
    }

    private static OutfitQuestion Question(OutfitViewModel outfit, string fact) => outfit.Questions.Single(q => q.Id == fact);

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
