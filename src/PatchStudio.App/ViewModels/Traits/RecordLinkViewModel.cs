// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A link the user sets by hand on the selected records, picked from the records it can hold.</summary>
internal sealed class RecordLinkViewModel : ReactiveObject
{
    private static readonly LinkChoice None = new(null, Strings.EditLinkNone);
    private LinkChoice? _selected;

    /// <param name="link">Which link.</param>
    /// <param name="label">What it is.</param>
    /// <param name="set">Sets the form on the records, null emptying the link.</param>
    public RecordLinkViewModel(RecordLink link, string label, Func<FormKey?, Task> set)
    {
        (Link, Label) = (link, label);
        Set = ReactiveCommand.CreateFromTask(set);
    }

    public RecordLink Link { get; }

    public string Label { get; }

    /// <summary>Whether any selected record has it.</summary>
    public bool Applies
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Whether the records hold different forms.</summary>
    public bool Mixed
    {
        get;
        private set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Placeholder));
        }
    }

    public string? Placeholder => Mixed ? Strings.TraitsMixed : null;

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
            Set.Execute(value.Form).Subscribe(_ => { }, _ => { });
        }
    }

    public ReactiveCommand<FormKey?, Unit> Set { get; }

    /// <param name="values">The forms the selected records hold, null for empty; null when none of them has the link.</param>
    /// <param name="targets">The records the link can hold.</param>
    public void Show(IReadOnlySet<FormKey?>? values, IReadOnlyList<RecordSummary> targets)
    {
        Applies = values is not null;
        Mixed = values is { Count: > 1 };
        var known = Choices.Where(c => c.Form is not null).ToDictionary(c => c.Form!.Value);
        CollectionSync.To(Choices, [None, .. targets.Select(t => known.GetValueOrDefault(t.FormKey) is { } same && same.Label == Of(t) ? same : new LinkChoice(t.FormKey, Of(t))).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)]);
        _selected = values is { Count: 1 } ? Choices.FirstOrDefault(c => c.Form == values.Single()) : null;
        this.RaisePropertyChanged(nameof(Selected));
    }

    private static string Of(RecordSummary record) => record switch
    {
        { Name: { } name, EditorId: { } editorId } => $"{name} ({editorId})",
        _ => record.Name ?? record.EditorId ?? record.FormKey.ToString(),
    };
}
