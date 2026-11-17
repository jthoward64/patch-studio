// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Core.Modlists.Discovery;
using PatchStudio.Core.Modlists.Storage;
using PatchStudio.Core.Patchers;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Modlists;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels;

internal sealed class MainWindowViewModel : ReactiveObject
{
    public MainWindowViewModel(PatcherLoadResult patchers)
    {
        PatcherSummary = Formats.Format(Formats.PatcherSummary, patchers.Loaded.Count, patchers.Failed.Count);
        ManageModlists = ReactiveCommand.CreateFromTask(ShowModlistsAsync);
        ManageModlists.ThrownExceptions.Subscribe(e => Status = e.Message);
    }

    public string PatcherSummary { get; }

    public string? Status
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Asks the view to show the modlists dialog until it closes.</summary>
    public Interaction<ModlistsViewModel, Unit> ShowModlists { get; } = new();

    public ReactiveCommand<Unit, Unit> ManageModlists { get; }

    private async Task ShowModlistsAsync()
    {
        var path = ModlistStore.DefaultPath;
        var (stored, discovered) = await Task.Run(() => (ModlistStore.Load(path), ModlistDiscovery.Find())).ConfigureAwait(true);
        using var dialog = new ModlistsViewModel(path, stored, discovered);
        await ShowModlists.Handle(dialog).ConfigureAwait(true);
    }
}
