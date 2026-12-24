// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;
using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits.Entries;
using PatchStudio.Views.Controls;
using PatchStudio.Views.Traits;
using ReactiveUI.Reactive;
using Shouldly;
using BindingErrors = PatchStudio.Tests.Views.BindingErrors;

namespace PatchStudio.Tests.Traits;

public sealed class NpcEntriesTests
{
    private const string Rules = "SKSE/Plugins/SkyPatcher/npc/a.ini";

    [Fact]
    public Task AnNpcShowsItsPluginsAFrameworksAndTheProjectsEntriesEachWithItsSourceAndChangesThemAsProjectEditsThatSurviveSaving() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var npc = Guards(game);
        game.Files("SkyPatcher", "SKSE/Plugins/SkyPatcher.ini", "[Patcher]\niEnableNPCPatching=1\n");
        game.Files("SkyPatcher", Rules, $"filterByNpcs={Pipe(npc.Guard)}:factionsToAdd={Pipe(npc.Watch)}=1:objectsToAdd={Pipe(npc.Bread)}=2:outfitDefault={Pipe(npc.Plate)}\n");
        var modlist = game.Write();
        using var project = ProjectSetup.Open(modlist, kind: "Npc");
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the guard to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        var entries = project.Traits!.Entries;
        var (factions, perks, spells, inventory) = (List(entries, NpcEntryKind.Faction), List(entries, NpcEntryKind.Perk), List(entries, NpcEntryKind.Spell), List(entries, NpcEntryKind.Item));
        await Ui.Until(() => entries.Applies && factions.Rows.Count == 2, "the guard's factions").ConfigureAwait(true);

        var line = $"SkyPatcher, SkyPatcher, {Rules}:1";
        Shown(factions).ShouldBe([("Town Faction (TownFaction)", Rank(2), "Guards.esp", false, false), ("Watch Faction (WatchFaction)", Rank(1), "SkyPatcher", false, false)]);
        factions.Rows[1].SourceTip.ShouldBe(line);
        Shown(spells).ShouldBe([("Fire (Flames)", null, "Guards.esp", false, false)]);
        Shown(inventory).ShouldBe([("Gold (Gold001)", Count(5), "Guards.esp", false, false), ("Bread (BreadLoaf)", Count(2), "SkyPatcher", false, false)]);
        perks.Rows.ShouldBeEmpty();
        var (outfit, sleep) = (entries.Outfits[0], entries.Outfits[1]);
        outfit.Link.Selected.ShouldNotBeNull().Form.ShouldBe(npc.Plate);
        (outfit.Source, outfit.SourceTip, sleep.Link.Selected?.Form, sleep.Source).ShouldBe(("SkyPatcher", line, null, "Guards.esp"));
        spells.Choices.Select(c => c.Label).ShouldBe(["Fire (Flames)", "Ward (WardSpell)"]);

        await factions.Change.Execute(factions.Rows[1].Remove).ToTask().ConfigureAwait(true);
        spells.Adding = spells.Choices.Single(c => c.Form == npc.Ward);
        await Ui.Until(() => spells.Rows.Count == 2, "the ward given").ConfigureAwait(true);
        await inventory.Change.Execute(inventory.Rows[0].Remove).ToTask().ConfigureAwait(true);
        sleep.Link.Selected = sleep.Link.Choices.Single(c => c.Form == npc.Plate);
        await Ui.Until(() => sleep.Source == Strings.RulesProject && inventory.Rows[0].IsRemoved, "the project's changes shown").ConfigureAwait(true);

        var removed = Formats.Format(Formats.EntryRemovedBy, Strings.RulesProject);
        // SkyPatcher gives the faction after every plugin, the project's own included, so taking it off in a Plugin layer does not hold
        Shown(factions).ShouldBe([("Town Faction (TownFaction)", Rank(2), "Guards.esp", false, false), ("Watch Faction (WatchFaction)", Rank(1), "SkyPatcher", false, false)]);
        Shown(spells).ShouldBe([("Fire (Flames)", null, "Guards.esp", false, false), ("Ward (WardSpell)", null, Strings.RulesProject, false, true)]);
        Shown(inventory).ShouldBe([("Gold (Gold001)", null, removed, true, false), ("Bread (BreadLoaf)", Count(2), "SkyPatcher", false, false)]);
        Edits(project.Session!).ShouldBe(
        [
            new RemoveEntry(RecordList.Factions, npc.Watch),
            new AddEntry(RecordList.Spells, npc.Ward),
            new RemoveItem(npc.Gold),
            new SetLink(RecordLink.SleepOutfit, npc.Plate),
        ]);

        await inventory.Change.Execute(inventory.Rows[0].Fill).ToTask().ConfigureAwait(true);
        await Ui.Until(() => !inventory.Rows[0].IsRemoved, "the gold put back").ConfigureAwait(true);
        Edits(project.Session!).ShouldNotContain(new RemoveItem(npc.Gold));
        var file = game.Tree.Path("Guards");
        ProjectFolder.Create(file, project.Session!.Project);
        var reopened = SkyrimMo2.Open(modlist, ProjectFolder.Load(file).Unwrap().Project);
        var guard = reopened.Contexts(reopened.Records.Kind("Npc"), reopened.Catalog(reopened.Records.Kind("Npc")).Records).Single();
        var saved = reopened.Entries(guard).ShouldNotBeNull();
        saved.Entries.Where(e => e.Held).Select(e => (e.Form, e.By is ProjectOrigin)).ShouldBe(
            [(npc.Town, false), (npc.Watch, false), (npc.Flames, false), (npc.Gold, false), (npc.Bread, false), (npc.Ward, true)], ignoreOrder: true);
        saved.Entries.Single(e => e.Form == npc.Watch).By.ShouldBeOfType<RuntimeOrigin>().Framework.ShouldBe("SkyPatcher");
        saved.Outfits.Single(o => o.Link == RecordLink.SleepOutfit).ShouldBe(new NpcOutfit(RecordLink.SleepOutfit, npc.Plate, saved.Outfits[1].By));
        saved.Outfits[1].By.ShouldBeOfType<ProjectOrigin>();
    });

    [Fact]
    public Task SelectingArmorsLeavesTheSectionOut() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        Guards(game);
        using var project = ProjectSetup.Open(game.Write());
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 1, "the plate to be listed").ConfigureAwait(true);
        ProjectSetup.Select(project, project.Records!.Rows[0]);
        await Ui.Until(() => project.Traits!.Record.HasSelection, "the plate selected").ConfigureAwait(true);

        project.Traits!.Entries.Applies.ShouldBeFalse();
        project.Traits.Entries.Lists.ShouldAllBe(l => l.Rows.Count == 0);
    });

    [Fact]
    public Task TheSectionShowsEachEntryAsAChipWithItsSourceAndItsCrossTakesItOut() => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        using var game = new SkyrimMo2();
        var npc = Guards(game);
        var modlist = game.Write();
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), game.Tree.Path("project"), BuiltPatchers.All)).ConfigureAwait(true);
        var kind = session.Records.Kind("Npc");
        var row = new RecordRowViewModel(kind, session.Records.Catalog(kind).Records.Single(), new Dictionary<int, string>());
        List<ProjectAction> acted = [];
        using var act = ReactiveCommand.Create<IReadOnlyList<ProjectAction>>(acted.AddRange);
        using var plan = ReactiveCommand.Create<Func<ProjectSession, IReadOnlyList<ProjectAction>>>(p => acted.AddRange(p(session)));
        using var targets = new BehaviorSubject<TraitsTarget>(new([row]));
        var icons = new IconFiles(_ => Task.FromResult<Core.Assets.Swf.SwfMovie?>(null), _ => Task.FromResult<Svg.SvgPicture?>(null));
        using var tab = new TraitsTab("Traits", () => Task.FromResult(session), targets, act, plan, icons, _ => { }, new ViewModels.Traits.Folds(), Projects.TestFilters.Presets());
        var window = new Window { Width = 900, Height = 900, Content = new TraitsView { DataContext = tab.Traits } };
        window.Show();

        await Ui.Until(() => Chips(window).Count == 3, "the guard's entries on screen").ConfigureAwait(true);
        Chips(window).Select(c => string.Join(" ", c.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsVisible && t.Text is { Length: > 1 }).Select(t => t.Text)))
            .ShouldBe([$"Town Faction (TownFaction) {Rank(2)} Guards.esp", "Fire (Flames) Guards.esp", $"Gold (Gold001) {Count(5)} Guards.esp"]);
        var remove = Chips(window)[0].GetVisualDescendants().OfType<Button>().Single(b => b.Name == "PART_Remove");
        remove.Command.ShouldNotBeNull().Execute(remove.CommandParameter);
        await Ui.Until(() => acted.Count > 0, "the cross to act").ConfigureAwait(true);
        acted.ShouldBe([new AddRule(new Edit(npc.Guard, new RemoveEntry(RecordList.Factions, npc.Town)))]);
        window.Close();
        errors.Logged.ShouldBeEmpty();
    });

    private static List<Chip> Chips(Window window) => [.. window.GetVisualDescendants().OfType<Chip>().Where(c => c.DataContext is EntryRow)];

    private static EntryListViewModel List(NpcEntriesViewModel entries, NpcEntryKind kind) => entries.Lists.Single(l => l.Kind == kind);

    // label, detail, source, removed, the project's own
    private static List<(string, string?, string, bool, bool)> Shown(EntryListViewModel list) => [.. list.Rows.Select(r => (r.Label, r.Detail, r.Source, r.IsRemoved, r.IsOwn))];

    private static string Rank(int rank) => Formats.Format(Formats.EntryRank, rank.ToString(System.Globalization.CultureInfo.CurrentCulture));

    private static string Count(int count) => Formats.Format(Formats.EntryCount, count.ToString(System.Globalization.CultureInfo.CurrentCulture));

    private static List<Change> Edits(ProjectSession session) => [.. session.Replay.Edits.Select(e => e.Edit.Change)];

    private static string Pipe(FormKey form) => $"{form.ModKey.FileName}|{form.ID:X}";

    private sealed record Npcs(FormKey Guard, FormKey Town, FormKey Watch, FormKey Flames, FormKey Ward, FormKey Gold, FormKey Bread, FormKey Plate);

    // a guard in the town faction at rank 2 with Flames and 5 gold, and a plate cuirass worn as an outfit
    private static Npcs Guards(SkyrimMo2 game)
    {
        var mod = game.Mod("Guards");
        var town = mod.Factions.AddNew("TownFaction");
        town.Name = "Town Faction";
        var watch = mod.Factions.AddNew("WatchFaction");
        watch.Name = "Watch Faction";
        var flames = mod.Spells.AddNew("Flames");
        flames.Name = "Fire";
        var ward = mod.Spells.AddNew("WardSpell");
        ward.Name = "Ward";
        var gold = mod.MiscItems.AddNew("Gold001");
        gold.Name = "Gold";
        var bread = mod.Ingestibles.AddNew("BreadLoaf");
        bread.Name = "Bread";
        var plate = mod.Armors.AddNew("PlateCuirass");
        plate.Name = "Plate Cuirass";
        var outfit = mod.Outfits.AddNew("PlateOutfit");
        outfit.Items = [new FormLink<IOutfitTargetGetter>(plate)];
        var guard = mod.Npcs.AddNew("Guard");
        guard.Name = "Guard";
        guard.Factions.Add(new RankPlacement { Faction = new FormLink<IFactionGetter>(town), Rank = 2 });
        guard.ActorEffect = [new FormLink<ISpellRecordGetter>(flames)];
        guard.Items = [new ContainerEntry { Item = new ContainerItem { Item = new FormLink<IItemGetter>(gold), Count = 5 } }];
        return new Npcs(guard.FormKey, town.FormKey, watch.FormKey, flames.FormKey, ward.FormKey, gold.FormKey, bread.FormKey, outfit.FormKey);
    }
}
