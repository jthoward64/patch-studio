// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Modlists.Discovery;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Picks the modlist a new project patches.</summary>
internal sealed class ModlistPickerViewModel : ReactiveObject
{
    public ModlistPickerViewModel(ModlistLibrary library)
    {
        Choices =
        [
            .. library.Entries.Select(e => new ModlistChoice(e.Modlist))
                .OrderBy(c => c.Game, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(c => c.Modlist.Name, StringComparer.CurrentCultureIgnoreCase),
        ];
        Choose = ReactiveCommand.Create(() => Selected?.Modlist, this.WhenAnyValue(p => p.Selected).Select(s => s is not null));
        Cancel = ReactiveCommand.Create(() => (Modlist?)null);
    }

    public IReadOnlyList<ModlistChoice> Choices { get; }

    public ModlistChoice? Selected
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The chosen modlist, so the dialog can close with it.</summary>
    public ReactiveCommand<Unit, Modlist?> Choose { get; }

    public ReactiveCommand<Unit, Modlist?> Cancel { get; }
}
