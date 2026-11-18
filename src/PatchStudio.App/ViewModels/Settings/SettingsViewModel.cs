// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Settings;

/// <summary>The settings dialog: its pages, each saving its changes as they are made, and the page shown.</summary>
internal sealed class SettingsViewModel : ReactiveObject
{
    public SettingsViewModel(IReadOnlyList<ISettingsPage> pages) => (Pages, Selected) = (pages, pages[0]);

    public IReadOnlyList<ISettingsPage> Pages { get; }

    public ISettingsPage? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public ReactiveCommand<Unit, Unit> Close { get; } = ReactiveCommand.Create(() => { });
}
