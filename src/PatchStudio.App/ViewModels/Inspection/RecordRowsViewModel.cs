// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Inspection;
using PatchStudio.ViewModels.Workspaces;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Inspection;

/// <summary>One record's fields as rows, the fields of a sub-object or list under it unless hidden.</summary>
/// <param name="read">Reads the record; null when the subject is none.</param>
internal abstract class RecordRowsViewModel<TRow>(Func<ISubject, Task<InspectedRecord?>> read) : RecordFieldsViewModel(read)
{
    // fields shown otherwise than by default
    private readonly HashSet<string> _toggled = [with(StringComparer.Ordinal)];

    public IReadOnlyList<TRow> Rows
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    } = [];

    /// <summary>A field's row.</summary>
    /// <param name="field">The field.</param>
    /// <param name="depth">How deep in the record it sits.</param>
    /// <param name="layers">The record's layers.</param>
    /// <param name="expanded">Whether what is under it is shown.</param>
    /// <param name="toggle">Shows or hides that.</param>
    protected abstract TRow Row(InspectedField field, int depth, IReadOnlyList<string> layers, bool expanded, Action toggle);

    /// <summary>The rows under a single value once opened.</summary>
    protected virtual IEnumerable<TRow> Under(InspectedField field, int depth, IReadOnlyList<string> layers) => [];

    /// <summary>Whether a field's own fields are shown until hidden, rather than hidden until shown.</summary>
    protected virtual bool OpensAtFirst(InspectedField field) => field.Children.Count > 0;

    protected override bool List(InspectedRecord? record, IReadOnlyList<InspectedField> shown)
    {
        var rows = new List<TRow>();
        if (record is not null)
        {
            Flatten(shown, record.Fields, record.Layers, "", 0, rows);
        }
        Rows = rows;
        return rows.Count > 0;
    }

    // the filter picks the rows; each row's value and layers come from the whole field
    private void Flatten(
        IReadOnlyList<InspectedField> shown, IReadOnlyList<InspectedField> whole, IReadOnlyList<string> layers, string parent, int depth, List<TRow> rows)
    {
        foreach (var picked in shown)
        {
            var field = whole.First(f => f.Name == picked.Name);
            var path = parent + "/" + field.Name;
            var container = field.Children.Count > 0;
            var expanded = OpensAtFirst(field) != _toggled.Contains(path);
            rows.Add(Row(field, depth, layers, expanded, () => Toggle(path)));
            if (expanded && container)
            {
                Flatten(picked.Children, field.Children, layers, path, depth + 1, rows);
            }
            else if (expanded)
            {
                rows.AddRange(Under(field, depth + 1, layers));
            }
        }
    }

    private void Toggle(string path)
    {
        if (!_toggled.Remove(path))
        {
            _toggled.Add(path);
        }
        Rebuild();
    }
}
