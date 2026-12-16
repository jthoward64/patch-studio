// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Traits;

/// <summary>A run asking pass by pass which Trait groups its follow-ons reach to apply.</summary>
public sealed class FollowOnsTests
{
    [Fact]
    public Task AsksOncePerPassAndAppliesTheWholeChainWhenEverythingStaysTicked() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        List<string[]> asked = [];
        var once = 0;
        using var followOns = project.AskFollowOns.RegisterHandler(context =>
        {
            asked.Add([.. context.Input.Groups.Select(g => g.Label)]);
            once = once == 0 ? fixture.Asked : once;
            context.Input.Groups.ShouldAllBe(g => g.IsChecked);
            context.SetOutput(true);
        });

        await RunChain(project).ConfigureAwait(true);

        await Ui.Until(() => project.Session!.Replay.Traits.GetValueOrDefault(fixture.Armor)?.Count == 3, "the chain applied").ConfigureAwait(true);
        asked.ShouldBe([[Group("Sturdiness")], [Group("Toughness")]]);
        fixture.Asked.ShouldBe(once);
        project.Session!.Project.Active!.Run!.Unfollowed.ShouldBeEmpty();
    });

    [Fact]
    public Task AnUntickedGroupRunsAgainWithoutItOrWhatFollowsFromItAndIsKeptOnTheLayer() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        List<string[]> asked = [];
        var once = 0;
        using var followOns = project.AskFollowOns.RegisterHandler(context =>
        {
            asked.Add([.. context.Input.Groups.Select(g => g.Label)]);
            once = fixture.Asked;
            context.Input.Groups.Single().IsChecked = false;
            context.SetOutput(true);
        });

        await RunChain(project).ConfigureAwait(true);

        await Ui.Until(() => project.Session!.Replay.Traits.ContainsKey(fixture.Armor), "the run's Trait").ConfigureAwait(true);
        project.Session!.Replay.Traits[fixture.Armor].Keys.ShouldBe(["c:heavy"]);
        asked.ShouldBe([[Group("Sturdiness")]]);
        fixture.Asked.ShouldBeGreaterThan(once);
        project.Session.Project.Active!.Run!.Unfollowed.ShouldBe(["Sturdiness"]);
    });

    [Fact]
    public Task CancellingAPromptDropsTheRun() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var layers = project.Session!.Project.Layers.Count;
        using var followOns = project.AskFollowOns.RegisterHandler(context => context.SetOutput(false));

        await RunChain(project).ConfigureAwait(true);

        project.Project.Actions(TestOrder.Plain).ShouldBeEmpty();
        project.Session.Project.Layers.Count.ShouldBe(layers);
    });

    [Fact]
    public Task RunningALayerAgainAsksWithItsUnfollowedGroupsUntickedAndTickingOneAppliesWhatFollows() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var fixture = Fixture.Add(game);
        using var project = await Opened(game, fixture).ConfigureAwait(true);
        var session = project.Session!;
        var untick = true;
        List<(string Label, bool Ticked)[]> asked = [];
        using var followOns = project.AskFollowOns.RegisterHandler(context =>
        {
            asked.Add([.. context.Input.Groups.Select(g => (g.Label, g.IsChecked))]);
            if (untick)
            {
                context.Input.Groups.Single().IsChecked = false;
            }
            else
            {
                foreach (var group in context.Input.Groups)
                {
                    group.IsChecked = true;
                }
            }
            context.SetOutput(true);
        });
        await RunChain(project).ConfigureAwait(true);
        await Ui.Until(() => session.Replay.Traits.ContainsKey(fixture.Armor), "the run's Trait").ConfigureAwait(true);
        var made = session.Project.Active!;
        await Ui.Until(() => project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Any(r => r.Id == made.Id && r.Reruns), "the run's row").ConfigureAwait(true);
        var row = project.Layers.Sections.SelectMany(s => s.Children).OfType<LayerRow>().Single(r => r.Id == made.Id);
        asked.Clear();
        untick = false;

        using (Picking(project))
        {
            await project.Layers.Rerun.Execute(row).ToTask().ConfigureAwait(true);
        }

        await Ui.Until(() => session.Replay.Traits[fixture.Armor].Count == 3, "the chain applied",
            () => $"asked {string.Join(" | ", asked.Select(a => string.Join(",", a)))}; traits {string.Join(",", session.Replay.Traits[fixture.Armor].Keys)}; layers {session.Project.Layers.Count}").ConfigureAwait(true);
        asked.ShouldBe([[(Group("Sturdiness"), false)], [(Group("Toughness"), true)]]);
        session.Project.Layers.Single(l => l.Id == made.Id).Run!.Unfollowed.ShouldBeEmpty();
    });

    private static string Group(string name) => Formats.Format(Formats.FollowOnsGroup, name, 1);

    private static async Task RunChain(ProjectViewModel project)
    {
        using var picking = Picking(project);
        await project.RunRecipesFor.Execute([.. project.Records!.Rows]).ToTask().ConfigureAwait(true);
    }

    private static IDisposable Picking(ProjectViewModel project) =>
        project.AskRunRecipes.RegisterHandler(context =>
        {
            context.Input.Selected = context.Input.Types.Single(t => t.Id == "c:chain");
            context.SetOutput(true);
        });

    private static async Task<ProjectViewModel> Opened(SkyrimMo2 game, Fixture fixture)
    {
        var project = ProjectSetup.Open(game.Write(), patchers: [fixture.Patcher]);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows.Single());
        return project;
    }

    // one armor; c's run-only Recipe (type Chain) suggests heavy, sturdy once heavy's keyword is there and tough once sturdy's is, each Trait in a group of its own
    private sealed class Fixture
    {
        private int _asked;

        private Fixture(FormKey armor, FormKey heavy, FormKey sturdy, FormKey tough)
        {
            Armor = armor;
            Patcher = new FakePatcher("c",
            [
                new FakeKeywordTrait("heavy", heavy, group: "Class"),
                new FakeKeywordTrait("sturdy", sturdy, group: "Sturdiness"),
                new FakeKeywordTrait("tough", tough, group: "Toughness"),
            ],
            [
                new FakeRecipe("chain", r =>
                {
                    Interlocked.Increment(ref _asked);
                    return
                    [
                        "c:heavy",
                        .. r.Keywords.Contains(heavy) ? ["c:sturdy"] : Array.Empty<string>(),
                        .. r.Keywords.Contains(sturdy) ? ["c:tough"] : Array.Empty<string>(),
                    ];
                }, new HashSet<string> { "c:heavy", "c:sturdy", "c:tough" }, runOnly: true, type: new RecipeType("c:chain", "Chain")),
            ]);
        }

        public FormKey Armor { get; }

        public FakePatcher Patcher { get; }

        /// <summary>How many times the Recipe was asked about the armor while being run.</summary>
        public int Asked => _asked;

        public static Fixture Add(SkyrimMo2 game)
        {
            var armory = game.Mod("Armory");
            var (heavy, sturdy, tough) = (armory.Keywords.AddNew("Heavy"), armory.Keywords.AddNew("Sturdy"), armory.Keywords.AddNew("Tough"));
            var armor = armory.Armors.AddNew("Plate");
            armor.Name = "Plate";
            return new Fixture(armor.FormKey, heavy.FormKey, sturdy.FormKey, tough.FormKey);
        }
    }
}
