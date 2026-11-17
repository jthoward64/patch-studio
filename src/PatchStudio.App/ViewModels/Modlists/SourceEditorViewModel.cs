// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Modlists.Sources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

/// <summary>Edits one kind of modlist source.</summary>
internal abstract class SourceEditorViewModel(bool readOnly) : ReactiveObject
{
    /// <summary>A discovered source, shown but not changed.</summary>
    public bool ReadOnly { get; } = readOnly;

    public bool Editable => !ReadOnly;

    public abstract string Kind { get; }

    /// <summary>The source as entered; null while a required field is empty.</summary>
    public abstract ModlistSource? Current { get; }

    public IObservable<ModlistSource?> Sources => Edited.StartWith(Unit.Default).Select(_ => Current).DistinctUntilChanged();

    protected abstract IObservable<Unit> Edited { get; }
}
