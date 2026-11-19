// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A link the user sets by hand on the selected records, picked from the records it can hold.</summary>
/// <param name="link">Which link.</param>
/// <param name="label">What it is.</param>
/// <param name="set">Sets the form on the records, null emptying the link.</param>
internal sealed class RecordLinkViewModel(RecordLink link, string label, Func<FormKey?, Task> set) : HandEditField(label)
{
    private static readonly LinkChoice None = new(null, Strings.EditLinkNone);
    private LinkChoice? _selected;
    private IReadOnlyList<LinkChoice>? _shown;

    public RecordLink Link { get; } = link;

    /// <summary>None, then every record it can hold.</summary>
    public ObservableCollection<LinkChoice> Choices { get; } = [];

    /// <summary>The form the records hold; setting it is the user picking one.</summary>
    public LinkChoice? Selected
    {
        get => _selected;
        set
        {
            if (value is null || ReferenceEquals(value, _selected))
            {
                // a bound list sets null while its items change; show the value again
                this.RaisePropertyChanged();
                return;
            }
            this.RaiseAndSetIfChanged(ref _selected, value);
            Set.Run(value.Form);
        }
    }

    public ReactiveCommand<FormKey?, Unit> Set { get; } = ReactiveCommand.CreateFromTask(set);

    /// <param name="values">The forms the selected records hold, null for empty; null when none of them has the link.</param>
    /// <param name="choices">The records the link can hold, from <see cref="LinkChoices.Of"/>.</param>
    public void Show(IReadOnlySet<FormKey?>? values, IReadOnlyList<LinkChoice> choices)
    {
        Applies = values is not null;
        Mixed = values is { Count: > 1 };
        if (!ReferenceEquals(choices, _shown))
        {
            _shown = choices;
            var known = Choices.Where(c => c.Form is not null).ToDictionary(c => c.Form!.Value);
            CollectionSync.To(Choices, [None, .. choices.Select(c => known.GetValueOrDefault(c.Form!.Value) is { } same && same.Label == c.Label ? same : c)]);
        }
        _selected = values is { Count: 1 } ? Choices.FirstOrDefault(c => c.Form == values.Single()) : null;
        this.RaisePropertyChanged(nameof(Selected));
    }
}
