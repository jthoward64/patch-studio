// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Applies, saves, deletes and picks the default of the panel layouts.</summary>
internal sealed class LayoutsViewModel : ReactiveObject
{
    /// <param name="project">The open project, whose view lays its panels out.</param>
    public LayoutsViewModel(ProjectViewModel project)
    {
        Layouts = Read();
        var selected = this.WhenAnyValue(l => l.Selected);
        Apply = ReactiveCommand.CreateFromTask(async () => await project.ApplyLayout.Execute(Selected!.Choice), selected.Select(s => s is not null));
        MakeDefault = ReactiveCommand.Create(
            () =>
            {
                LayoutLibrary.Default = Selected!.Choice;
                Refresh();
            },
            selected.Select(s => s is { IsDefault: false }));
        Delete = ReactiveCommand.Create(
            () =>
            {
                LayoutLibrary.Delete(Selected!.Choice.Name);
                Refresh();
            },
            selected.Select(s => s is { Choice.Preset: false }));
        Save = ReactiveCommand.CreateFromTask(
            async () =>
            {
                var name = NewName.Trim();
                await project.SaveLayout.Handle(name).ConfigureAwait(true);
                Refresh(name);
                NewName = "";
            },
            this.WhenAnyValue(l => l.NewName, n => LayoutLibrary.PathOf(n) is not null));
        Close = ReactiveCommand.Create(() => { });
        Observable.Merge(Apply.ThrownExceptions, MakeDefault.ThrownExceptions, Delete.ThrownExceptions, Save.ThrownExceptions)
            .Subscribe(e => Error = e.Message);
    }

    /// <summary>Why the last action failed.</summary>
    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The layouts that ship, then the saved ones.</summary>
    public IReadOnlyList<LayoutEntry> Layouts
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public LayoutEntry? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The name to save the current layout under.</summary>
    public string NewName
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public ReactiveCommand<Unit, LayoutChoice> Apply { get; }

    public ReactiveCommand<Unit, Unit> MakeDefault { get; }

    public ReactiveCommand<Unit, Unit> Delete { get; }

    public ReactiveCommand<Unit, Unit> Save { get; }

    public ReactiveCommand<Unit, Unit> Close { get; }

    private static List<LayoutEntry> Read()
    {
        var chosen = LayoutLibrary.Default;
        return
        [
            .. LayoutLibrary.Presets.Select(id => new LayoutEntry(new LayoutChoice(true, id), LayoutLibrary.PresetName(id), chosen == new LayoutChoice(true, id))),
            .. LayoutLibrary.Saved().Select(name => new LayoutEntry(new LayoutChoice(false, name), name, chosen == new LayoutChoice(false, name))),
        ];
    }

    private void Refresh(string? select = null)
    {
        var keep = select is null ? Selected?.Choice : new LayoutChoice(false, select);
        Layouts = Read();
        Selected = Layouts.FirstOrDefault(l => l.Choice == keep);
    }
}
