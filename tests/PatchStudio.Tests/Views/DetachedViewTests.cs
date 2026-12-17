// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Linq;
using Avalonia.Controls;
using Mutagen.Bethesda;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tests.Projects;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Views;

/// <summary>Views taken out of their window let go of their view model, and catch up with it when put back.</summary>
public sealed class DetachedViewTests
{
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
    public Task TheEditsViewAnswersItsListsQuestionsOnlyWhileInAWindow() => Headless.Run(async () =>
    {
        using var act = ReactiveCommand.Create<IReadOnlyList<ProjectAction>>(_ => { });
        using var edits = new EditsViewModel(() => new TaskCompletionSource<ProjectSession>().Task, Observable.Never<EditsSource>(), Observable.Return(false), act, _ => { });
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
