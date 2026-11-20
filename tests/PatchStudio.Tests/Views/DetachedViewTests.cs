// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia.Controls;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Core.Inspection;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Inspection;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Inspection;
using PatchStudio.Views.Projects;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Views taken out of their window let go of their view model, and catch up with it when put back.</summary>
public sealed class DetachedViewTests
{
    [Fact]
    public Task TheInspectorOutOfItsWindowLeavesItsColumnsAloneThenShowsTheLatestPluginsAndKeepsColumnsThatStillFit() => Headless.Run(async () =>
    {
        var cuirass = new RecordSummary(new FormKey(ModKey.FromFileName("Armory.esp"), 0x800), "Cuirass", "Cuirass", [ModKey.FromFileName("Armory.esp")]);
        IReadOnlyList<string> chain = ["Armory.esp", "Patch.esp"];
        using var inspector = new InspectorViewModel((_, record) => Task.FromResult(new InspectedRecord(
            record.FormKey, [.. chain], [new InspectedField("Weight", [.. chain.Select(_ => "30")], [.. chain.Select(_ => (Contract.Problem?)null)], 0, [])])));
        inspector.IsShown = true;
        var view = new InspectorView { DataContext = inspector };
        var window = new Window { Width = 800, Height = 400, Content = view };
        window.Show();
        var columns = view.FindControl<DataGrid>("Fields")!.Columns;
        var always = columns.Count;
        inspector.Show(new RecordKind(typeof(IArmorGetter), "Armor", "ARMO"), cuirass);
        await Ui.Until(() => columns.Count == always + 2, "a column for each plugin").ConfigureAwait(true);
        var patch = columns[^1];

        window.Content = null;
        window.Content = view;
        columns[^1].ShouldBeSameAs(patch);

        window.Content = null;
        chain = ["Armory.esp"];
        inspector.Show(new RecordKind(typeof(IArmorGetter), "Armor", "ARMO"), cuirass);
        await Ui.Until(() => inspector.Plugins.Count == 1, "the shorter chain").ConfigureAwait(true);
        columns.Count.ShouldBe(always + 2);

        window.Content = view;
        columns.Count.ShouldBe(always + 1);
        window.Close();
    });

    [Fact]
    public Task TheRecordListOutOfItsWindowLeavesItsColumnsAloneThenShowsThoseOfTheTypeListed() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 1400, Height = 600, Content = view };
        window.Show();
        var slots = view.FindControl<DataGrid>("Records")!.Columns.Single(c => (string)c.Tag! == "Slots");
        await Ui.Until(() => slots.IsVisible, "the armors' slots column").ConfigureAwait(true);

        window.Content = null;
        records.Kind = records.Kinds.First(k => !k.Slotted);
        slots.IsVisible.ShouldBeTrue();

        window.Content = view;
        slots.IsVisible.ShouldBeFalse();
        window.Close();
    });

    [Fact]
    public Task TheRecordListOutOfItsWindowMeasuresItsFiltersAgainWhenPutBackShowingAnotherType() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2("ArmorHeavy");
        game.Mod("Armory").Armors.AddNew("Cuirass").Name = "Cuirass";
        using var project = ProjectSetup.Open(game.Write());
        var records = project.Records!;
        await Ui.Until(() => project.Session is not null && records.Rows.Count == 1, "the armor to be listed").ConfigureAwait(true);
        var armor = records.Kind!;
        var other = records.Kinds.First(k => !k.Slotted);
        var view = new RecordListView { DataContext = records };
        var window = new Window { Width = 2400, Height = 600, Content = view };
        var filters = view.FindControl<Button>("FiltersButton")!;
        WrapPanel[] lines = [view.FindControl<WrapPanel>("FilterDropdowns")!, view.FindControl<WrapPanel>("FilterButtons")!];
        double Line() => lines.Max(l => l.Children.Where(c => c.IsVisible).Sum(c => c.Bounds.Width + l.ItemSpacing));
        window.Show();
        await Ui.Until(() => view.Bounds.Width > 0 && Line() > 0, "the list laid out").ConfigureAwait(true);
        var armorLine = Line();
        records.Kind = other;
        await Ui.Until(() => Line() < armorLine, "the other type's shorter filter line", () => $"{Line()} of {armorLine}").ConfigureAwait(true);
        var between = (Line() + armorLine) / 2;
        records.Kind = armor;
        await Ui.Until(() => Line() == armorLine, "the armor's filter line again").ConfigureAwait(true);
        window.Width = between;
        await Ui.Until(() => filters.IsVisible, "the armor's filters collapsed").ConfigureAwait(true);

        window.Content = null;
        records.Kind = other;
        window.Content = view;

        await Ui.Until(() => !filters.IsVisible, "the other type's filters back inline").ConfigureAwait(true);
        window.Close();
    });

    [Fact]
    public Task TheEditsViewAnswersItsListsQuestionsOnlyWhileInAWindow() => Headless.Run(async () =>
    {
        using var act = ReactiveCommand.Create<IReadOnlyList<ProjectAction>>(_ => { });
        using var edits = new EditsViewModel(new TaskCompletionSource<ProjectSession>().Task, Observable.Never<TraitsTarget>(), Observable.Return(false), act, _ => { });
        var view = new EditsView { DataContext = edits };
        var window = new Window { Width = 800, Height = 400, Content = view };
        window.Show();
        var question = new EditValueViewModel("Weight", EditValueKind.Typed, []);
        async Task<bool> AskAsync() => await edits.AskValue.Handle(question).ConfigureAwait(true);

        var asked = AskAsync();
        await Ui.Until(() => window.OwnedWindows.Count == 1, "the question to be shown").ConfigureAwait(true);
        window.OwnedWindows[0].Close();
        (await asked.ConfigureAwait(true)).ShouldBeFalse();

        window.Content = null;
        await Should.ThrowAsync<UnhandledInteractionException<EditValueViewModel, bool>>(AskAsync).ConfigureAwait(true);
        window.Close();
    });
}
