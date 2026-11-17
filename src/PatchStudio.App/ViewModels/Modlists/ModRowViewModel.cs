// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

/// <summary>A mod in the table, or an exclusion whose mod is no longer in the modlist.</summary>
internal sealed class ModRowViewModel(string name, ModMetadata? mod, bool excluded, bool missing) : ReactiveObject
{
    public string Name => name;

    public string? Version => mod?.Version;

    public int? NexusId => mod?.NexusId;

    /// <summary>Excluded, but no mod of that name is in the modlist.</summary>
    public bool Missing => missing;

    public bool Excluded
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = excluded;
}
