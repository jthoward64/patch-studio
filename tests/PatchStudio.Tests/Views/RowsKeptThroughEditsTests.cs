// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using System.Windows.Input;
using Avalonia.Controls;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;
using PatchStudio.Resources;
using PatchStudio.Tests.Projects;
using PatchStudio.Tests.Traits;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Projects.Filters;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Records the Editor changes stay listed and selected though the filters no longer match them.</summary>
public sealed class RowsKeptThroughEditsTests
{
    [Fact]
    public Task RecordsWhoseFilteredTraitIsTakenOffCanBeGivenAnotherWithoutSelectingThemAgain() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        await bench.Open().ConfigureAwait(true);
        bench.Select("Amulet", "Bracers");

        await bench.Toggle("cloth", on: false).ConfigureAwait(true);

        await bench.Kept("Amulet", "Bracers").ConfigureAwait(true);
        bench.Listed.ShouldBe(["Amulet", "Bracers", "Cuirass"]);
        bench.Grid.SelectedItems.Count.ShouldBe(2);
        bench.Row("Amulet").NameTip!.ShouldContain(Strings.RecordsKept);

        await bench.Toggle("leather", on: true).ConfigureAwait(true);

        bench.Applied("Amulet").ShouldBe(["p:leather"]);
        bench.Applied("Bracers").ShouldBe(["p:leather"]);
        bench.Applied("Cuirass").ShouldBe(["p:cloth"]);
        await bench.Kept("Amulet", "Bracers").ConfigureAwait(true);
    });

    [Fact]
    public Task EachRecordKeptLeavesOnceDeselectedWhileOnesSelectedAlongsideStay() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        await bench.Open().ConfigureAwait(true);
        bench.Select("Amulet", "Bracers");
        await bench.Toggle("cloth", on: false).ConfigureAwait(true);
        await bench.Kept("Amulet", "Bracers").ConfigureAwait(true);

        // as Ctrl+click does
        bench.Grid.SelectedItems.Add(bench.Row("Cuirass"));
        Dispatcher.UIThread.RunJobs();
        bench.Listed.ShouldBe(["Amulet", "Bracers", "Cuirass"]);

        bench.Grid.SelectedItems.Remove(bench.Row("Bracers"));
        await bench.Lists("Amulet", "Cuirass").ConfigureAwait(true);
        bench.Selected.ShouldBe(["Amulet", "Cuirass"]);

        bench.Grid.SelectedItem = bench.Row("Cuirass");
        await bench.Lists("Cuirass").ConfigureAwait(true);
        bench.Selected.ShouldBe(["Cuirass"]);
        bench.Grid.SelectedItem.ShouldBe(bench.Row("Cuirass"));
    });

    [Fact]
    public Task ARecordKeptMatchesAgainOnceItsTraitIsPutBack() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        await bench.Open().ConfigureAwait(true);
        bench.Select("Amulet");
        await bench.Toggle("cloth", on: false).ConfigureAwait(true);
        await bench.Kept("Amulet").ConfigureAwait(true);

        await bench.Project.Undo.Execute().ToTask().ConfigureAwait(true);

        await bench.Kept().ConfigureAwait(true);
        bench.Select("Cuirass");
        Dispatcher.UIThread.RunJobs();
        bench.Listed.ShouldBe(["Amulet", "Bracers", "Cuirass"]);
    });

    [Fact]
    public Task RecordsKeptLeaveWhenFlagged() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        await bench.Open().ConfigureAwait(true);
        bench.Select("Amulet", "Bracers");
        await bench.Toggle("cloth", on: false).ConfigureAwait(true);
        await bench.Kept("Amulet", "Bracers").ConfigureAwait(true);

        bench.List.Flag(FlagKind.Done, [bench.Row("Amulet")]);

        await bench.Lists("Bracers", "Cuirass").ConfigureAwait(true);
    });

    [Fact]
    public Task RecordsKeptLeaveWhenTheFiltersOrTheSearchChange() => Headless.Run(async () =>
    {
        using var bench = new Bench();
        await bench.Open().ConfigureAwait(true);
        bench.Select("Amulet", "Bracers");
        await bench.Toggle("cloth", on: false).ConfigureAwait(true);
        await bench.Kept("Amulet", "Bracers").ConfigureAwait(true);
        bench.List.Search = "r";
        await bench.Lists("Cuirass").ConfigureAwait(true);

        bench.List.Search = "";
        bench.Select("Cuirass");
        await bench.Toggle("cloth", on: false).ConfigureAwait(true);
        await bench.Kept("Cuirass").ConfigureAwait(true);
        await Chips.Add(bench.List, FilterKinds.Flag, Strings.FlagUnflagged).ConfigureAwait(true);
        await bench.Lists().ConfigureAwait(true);
    });

    /// <summary>Four armors, all but the last given a cloth Trait and filtered by it, in a grid beside the Editor.</summary>
    private sealed class Bench : IDisposable
    {
        private readonly SkyrimMo2 _game = new();
        private readonly Window _window;
        private IReadOnlyList<RecordRowViewModel> _all = [];

        public Bench()
        {
            var armory = _game.Mod("Armory");
            foreach (var name in new[] { "Amulet", "Bracers", "Cuirass", "Dress" })
            {
                armory.Armors.AddNew(name).Name = name;
            }
            static FakeTrait Material(string name) => new(name, r => [new Edit(r.FormKey, new AddNameTag(NameTagPosition.Suffix, ""))], exclusiveGroup: "material");
            Project = ProjectSetup.Open(_game.Write(), patchers: [new FakePatcher("p", [Material("cloth"), Material("leather")])]);
            _window = new Window { Width = 1000, Height = 600, Content = new RecordListView { DataContext = Project.Records } };
            _window.Show();
            Grid = _window.GetVisualDescendants().OfType<DataGrid>().Single(g => g.Name == "Records");
        }

        public ProjectViewModel Project { get; }

        public DataGrid Grid { get; }

        public RecordListViewModel List => Project.Records!;

        public IEnumerable<string> Listed => List.Rows.Select(r => r.Record.EditorId!).Order();

        public IEnumerable<string> Selected => List.SelectedRows.Select(r => r.Record.EditorId!).Order();

        public async Task Open()
        {
            await Ui.Until(() => Project.Session is not null && List.Rows.Count == 4, "the armors listed").ConfigureAwait(true);
            _all = [.. List.Rows];
            await Project.Act.Execute([new ApplyTrait("p:cloth", [.. _all.Where(r => r.Record.EditorId != "Dress").Select(r => r.Record.FormKey)])]).ToTask().ConfigureAwait(true);
            await Chips.Add(List, FilterKinds.Trait, "cloth").ConfigureAwait(true);
            await Lists("Amulet", "Bracers", "Cuirass").ConfigureAwait(true);
        }

        public RecordRowViewModel Row(string name) => _all.Single(r => r.Record.EditorId == name);

        public void Select(params string[] names) => ProjectSetup.Select(Project, [.. names.Select(Row)]);

        /// <summary>Clicks the Trait's row in the Editor once it shows the selection.</summary>
        public async Task Toggle(string trait, bool on)
        {
            await Ui.Until(() => TraitTree.Row(Project.Traits!, trait) is { } row && !Project.Traits!.Working && row.State.Records.Count == List.SelectedRows.Count, $"{trait} in the Editor").ConfigureAwait(true);
            ((ICommand)TraitTree.Row(Project.Traits!, trait)!.Toggle).Execute(null);
            await Ui.Until(() => List.SelectedRows.All(r => Applied(r.Record.EditorId!).Contains("p:" + trait) == on), $"{trait} turned").ConfigureAwait(true);
        }

        public IEnumerable<string> Applied(string name) => Project.Session!.Replay.Traits.TryGetValue(Row(name).Record.FormKey, out var traits) ? traits.Keys : [];

        public Task Lists(params string[] names) => Ui.Until(() => Listed.SequenceEqual(names), string.Join(", ", names) + " listed", () => string.Join(", ", Listed));

        /// <summary>Waits until just these are listed only for being kept, still selected.</summary>
        public async Task Kept(params string[] names)
        {
            IEnumerable<string> Now() => List.Rows.Where(r => r.IsKept).Select(r => r.Record.EditorId!).Order();
            await Ui.Until(() => Now().SequenceEqual(names), string.Join(", ", names) + " kept", () => string.Join(", ", Now())).ConfigureAwait(true);
            if (names.Length > 0)
            {
                Selected.ShouldBe(names);
            }
        }

        public void Dispose()
        {
            _window.Close();
            Project.Dispose();
            _game.Dispose();
        }
    }
}
