// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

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
        var outfit = new OutfitViewModel(_ => { });
        var map = new OutfitFactMap([new FactKeywords([new FactIs("bra", "bra")], ["p:Bra"])]);

        outfit.Show(map, new FactReading(new Dictionary<string, string>(), new HashSet<string> { "bra" }), new HashSet<string> { "p:Bra" });

        Question(outfit, "bra").IsMixed.ShouldBeTrue();
        Question(outfit, "bra").IsShown.ShouldBeTrue();
        outfit.Questions.Where(q => q.Id != "bra").ShouldAllBe(q => !q.IsShown);

        outfit.Show(map, new FactReading(new Dictionary<string, string>(), new HashSet<string>()), new HashSet<string>());
        outfit.Unsayable.ShouldBeTrue();
        outfit.Questions.ShouldAllBe(q => !q.IsShown);
    }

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
