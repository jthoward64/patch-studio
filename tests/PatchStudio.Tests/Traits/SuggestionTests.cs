// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class SuggestionTests
{
    [Fact]
    public Task AcceptingDismissingAndAcceptingTheRestEachRecordTheirActionAndLeaveTheList() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy", "ArmorCuirass", "ArmorMaterialIronBanded", "VendorItemArmor");
        var cuirass = game.Mod("Armory").Armors.AddNew("BandedCuirass");
        cuirass.Name = "Iron Banded Cuirass";
        cuirass.BodyTemplate = new BodyTemplate { ArmorType = ArmorType.HeavyArmor, FirstPersonFlags = BipedObjectFlag.Body };
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        await Ui.Until(() => Suggested(project).Order().SequenceEqual(["Armor", "Armor Cuirass", "Heavy", "Iron Banded"]), "vanilla's suggestions", () => string.Join(", ", Suggested(project))).ConfigureAwait(true);

        await Row(project, "Armor Cuirass").Accept.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Suggested(project).Contains("Armor Cuirass"), "the accepted suggestion to leave").ConfigureAwait(true);
        await Row(project, "Armor").Dismiss.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => !Suggested(project).Contains("Armor"), "the dismissed suggestion to leave").ConfigureAwait(true);
        await project.Traits!.Suggestions.Single().AcceptAll.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => Suggested(project).Count == 0, "the rest to be accepted").ConfigureAwait(true);

        project.Project.Actions.ShouldBe(
        [
            new ApplyTrait("vanilla:ArmorCuirass", [cuirass.FormKey], "vanilla:suggest"),
            new DismissSuggestion("vanilla:suggest", "vanilla:VendorItemArmor", [cuirass.FormKey]),
            new ApplyTrait("vanilla:ArmorHeavy", [cuirass.FormKey], "vanilla:suggest"),
            new ApplyTrait("vanilla:ArmorMaterialIronBanded", [cuirass.FormKey], "vanilla:suggest"),
        ], Actions.Comparer);
        project.Session!.Replay.Traits[cuirass.FormKey].Keys.Order().ShouldBe(["vanilla:ArmorCuirass", "vanilla:ArmorHeavy", "vanilla:ArmorMaterialIronBanded"]);
    });

    [Fact]
    public Task SelectingOtherRecordsStopsWorkingOutSuggestionsForTheLastOnes() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        string[] first = ["First1", "First2", "First3", "First4"];
        foreach (var id in first.Append("Second"))
        {
            armory.Armors.AddNew(id);
        }
        using var busy = new SemaphoreSlim(0);
        using var release = new ManualResetEventSlim();
        var asked = new ConcurrentQueue<string>();
        var recipe = new FakeRecipe("gated", r =>
        {
            asked.Enqueue(r.EditorId!);
            if (r.EditorId == "First1")
            {
                busy.Release();
                release.Wait(TestContext.Current.CancellationToken);
            }
            return ["p:tag"];
        });
        var modlist = game.Write();
        var session = Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), [new FakePatcher("p", [new FakeTrait("tag", _ => [])], [recipe])]));
        var armor = (await session.ConfigureAwait(true)).Records.Kinds.Single(k => k.Name == "Armor");
        var rows = (await session.ConfigureAwait(true)).Records.Catalog(armor).Records.ToDictionary(r => r.EditorId!, r => new RecordRowViewModel(r, new Dictionary<int, string>()));
        using var targets = new Subject<TraitsTarget>();
        var act = ReactiveCommand.Create<IReadOnlyList<ProjectAction>>(_ => { });
        using var tab = new TraitsTab("Traits", session, targets, act, new IconFiles(_ => Task.FromResult<Core.Assets.Swf.SwfMovie?>(null), _ => Task.FromResult<string?>(null)), _ => { });

        targets.OnNext(new TraitsTarget(armor, [.. first.Select(id => rows[id])]));
        (await busy.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken).ConfigureAwait(true)).ShouldBeTrue("the first selection's suggestions to start");
        targets.OnNext(new TraitsTarget(armor, [rows["Second"]]));
        await Ui.Until(() => asked.Contains("Second"), "the second selection's suggestions to start").ConfigureAwait(true);
        release.Set();
        await Ui.Until(() => tab.Traits.Suggestions.SelectMany(g => g.Rows).Any(r => r.Records == Formats.Format(Formats.SuggestionRecords, 1)), "the second selection's suggestion").ConfigureAwait(true);

        asked.ShouldBe(["First1", "Second"], ignoreOrder: true);
    });

    private static List<string> Suggested(ProjectViewModel project) => [.. project.Traits!.Suggestions.SelectMany(g => g.Rows).Select(r => r.DisplayName)];

    private static ViewModels.Traits.SuggestionRowViewModel Row(ProjectViewModel project, string name) =>
        project.Traits!.Suggestions.SelectMany(g => g.Rows).Single(r => r.DisplayName == name);
}
