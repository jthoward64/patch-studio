// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Avalonia;
using PatchStudio.Core.Inspection;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>Sets a record's versions side by side: a column for each plugin and layer in the order they apply, then what each layer that would fix it gives.</summary>
internal sealed class CompareViewModel : RecordRowsViewModel<CompareRowViewModel>
{
    private const double IndentStep = 16;

    public CompareViewModel()
        : base(s => s.CompareAsync())
    {
        IsShown = true;
        Open = ReactiveCommand.Create<ISubject>(s =>
        {
            Subject = s;
            Show(s);
        });
    }

    /// <summary>Compares a record's versions; its window opens.</summary>
    public ReactiveCommand<ISubject, Unit> Open { get; }

    /// <summary>The record compared; null for none.</summary>
    public ISubject? Subject { get; private set; }

    public IReadOnlyList<CompareColumn> Columns
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>Whether a column is a layer the project does not have.</summary>
    public bool Offers
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>Compares the record as the project and modlist now have it; nothing when it is gone or none is compared.</summary>
    public void Follow(Core.Patching.ProjectSession session)
    {
        if (Subject is { } subject)
        {
            Subject = subject.In(session);
            Move(Subject);
        }
    }

    /// <summary>Lets the record go.</summary>
    public void Close()
    {
        Subject = null;
        Show(null);
    }

    protected override void Showing(InspectedRecord? record)
    {
        List<CompareColumn> columns = record is null ? [] : [.. record.Layers.Select((l, i) => new CompareColumn(l, i >= record.Layers.Count - record.Offered))];
        if (!columns.SequenceEqual(Columns))
        {
            Columns = columns;
        }
        Offers = record is { Offered: > 0 };
    }

    // a list's entries are each summed up in a line until opened
    protected override bool OpensAtFirst(InspectedField field) => base.OpensAtFirst(field) && field.Name is not ['[', ..];

    protected override CompareRowViewModel Row(InspectedField field, int depth, IReadOnlyList<string> layers, bool expanded, Action toggle) => new(
        FieldText.Label(field), new Thickness(depth * IndentStep, 0, 0, 0),
        [.. Enumerable.Range(0, layers.Count).Select(i => new CompareCell(FieldText.At(field, i), FieldText.ChangedAt(field, i), i > 0 && FieldText.OverriddenAt(field, i)))],
        field.Children.Count > 0, expanded && field.Children.Count > 0, toggle);
}
