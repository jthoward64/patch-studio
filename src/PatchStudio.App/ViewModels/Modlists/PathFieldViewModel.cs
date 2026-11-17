// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using System.Reactive.Linq;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Modlists;

/// <summary>A path typed in or picked.</summary>
internal sealed class PathFieldViewModel : ReactiveObject
{
    public PathFieldViewModel(string label, bool folder, bool editable, Interaction<PathRequest, string?> picker, string? value)
    {
        Label = label;
        Editable = editable;
        Value = value ?? "";
        Browse = ReactiveCommand.CreateFromTask(async () =>
        {
            if (await picker.Handle(new PathRequest(label, folder)).ConfigureAwait(true) is { } picked)
            {
                Value = picked;
            }
        });
    }

    public string Label { get; }

    public bool Editable { get; }

    public string Value
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(OrNull));
        }
    }

    public string? OrNull => string.IsNullOrWhiteSpace(Value) ? null : Value;

    public IObservable<Unit> Edited => this.WhenAnyValue(f => f.Value).Select(_ => Unit.Default);

    public ReactiveCommand<Unit, Unit> Browse { get; }
}
