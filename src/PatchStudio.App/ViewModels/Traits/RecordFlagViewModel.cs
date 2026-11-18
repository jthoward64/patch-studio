// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Contract.Edits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A flag the user turns on or off by hand on the selected records.</summary>
internal sealed class RecordFlagViewModel : ReactiveObject, ISkippable
{
    private bool? _checked;

    /// <param name="flag">Which flag.</param>
    /// <param name="label">What it is.</param>
    /// <param name="set">Turns the flag on or off on the records.</param>
    public RecordFlagViewModel(RecordFlagKind flag, string label, Func<bool, Task> set)
    {
        (Flag, Label) = (flag, label);
        Set = ReactiveCommand.CreateFromTask(set);
    }

    public RecordFlagKind Flag { get; }

    public string Label { get; }

    /// <inheritdoc />
    public string? Skipped
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether any selected record has it.</summary>
    public bool Applies
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>On, off, or null where the records differ; setting it is the user clicking it.</summary>
    public bool? IsChecked
    {
        get => _checked;
        set
        {
            var on = value ?? false;
            if (_checked == on)
            {
                return;
            }
            this.RaiseAndSetIfChanged(ref _checked, on);
            Set.Execute(on).Subscribe(_ => { }, _ => { });
        }
    }

    public ReactiveCommand<bool, Unit> Set { get; }

    /// <param name="states">The states the selected records hold; null when none of them has the flag.</param>
    public void Show(IReadOnlySet<bool>? states)
    {
        Applies = states is not null;
        _checked = states is { Count: 1 } ? states.Single() : null;
        this.RaisePropertyChanged(nameof(IsChecked));
    }
}
