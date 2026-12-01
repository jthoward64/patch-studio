// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Settings;

/// <summary>The settings page that applies, saves, deletes and picks the default of the panel layouts, each at once, so it never holds changes.</summary>
internal sealed class LayoutsViewModel : ReactiveObject, ISettingsPage
{
    private readonly LayoutLibrary _layouts;

    /// <param name="project">The open project, whose view lays its panels out.</param>
    public LayoutsViewModel(ProjectViewModel project)
    {
        _layouts = project.Layouts;
        Layouts = Read();
        var selected = this.WhenAnyValue(l => l.Selected);
        ApplyLayout = ReactiveCommand.CreateFromTask(async () => await project.ApplyLayout.Execute(Selected!.Choice), selected.Select(s => s is not null));
        MakeDefault = ReactiveCommand.Create(
            () =>
            {
                _layouts.Default = Selected!.Choice;
                Refresh();
            },
            selected.Select(s => s is { IsDefault: false }));
        Delete = ReactiveCommand.Create(
            () =>
            {
                _layouts.Delete(Selected!.Choice.Name);
                Refresh();
            },
            selected.Select(s => s is { Choice.Preset: false }));
        Save = ReactiveCommand.CreateFromTask(
            async () =>
            {
                var name = SaveName.Trim();
                await project.SaveLayout.Handle(name).ConfigureAwait(true);
                Refresh(name);
                NewName = "";
            },
            this.WhenAnyValue(l => l.NewName, l => l.Selected, (_, _) => _layouts.PathOf(SaveName) is not null));
        this.WhenAnyValue(l => l.Selected).Subscribe(_ => this.RaisePropertyChanged(nameof(NamePlaceholder)));
        Observable.Merge(ApplyLayout.ThrownExceptions, MakeDefault.ThrownExceptions, Delete.ThrownExceptions, Save.ThrownExceptions)
            .Subscribe(e => Error = ProblemText.Of(e));
    }

    public string Title => Strings.LayoutsTitle;

    public bool IsDirty => false;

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

    /// <summary>What the name box says while empty: the saved layout selected, which saving then overwrites.</summary>
    public string NamePlaceholder => Selected is { Choice.Preset: false } saved ? saved.Name : Strings.LayoutsNewName;

    // the name typed, or with none the saved layout selected
    private string SaveName => NewName.Trim().Length > 0 ? NewName : Selected is { Choice.Preset: false } saved ? saved.Choice.Name : "";

    /// <summary>Lays the project's panels out as the layout selected.</summary>
    public ReactiveCommand<Unit, LayoutChoice> ApplyLayout { get; }

    public ReactiveCommand<Unit, Unit> MakeDefault { get; }

    public ReactiveCommand<Unit, Unit> Delete { get; }

    public ReactiveCommand<Unit, Unit> Save { get; }

    public string? Apply() => null;

    private List<LayoutEntry> Read()
    {
        var chosen = _layouts.Default;
        return
        [
            .. LayoutLibrary.Presets.Select(id => new LayoutEntry(new LayoutChoice(true, id), LayoutLibrary.PresetName(id), chosen == new LayoutChoice(true, id))),
            .. _layouts.Saved().Select(name => new LayoutEntry(new LayoutChoice(false, name), name, chosen == new LayoutChoice(false, name))),
        ];
    }

    private void Refresh(string? select = null)
    {
        var keep = select is null ? Selected?.Choice : new LayoutChoice(false, select);
        Layouts = Read();
        Selected = Layouts.FirstOrDefault(l => l.Choice == keep);
    }
}
