// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.Core.Records.Regressions;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.RestoredFields;

/// <summary>Picks which fields a Restored Fields layer gives back, by winning plugin, record and field.</summary>
internal sealed class RestoredFieldsViewModel : ReactiveObject
{
    private readonly List<FieldPickNode> _fields = [];
    private int _given;

    /// <param name="candidates">The fields the modlist's winning overrides put back.</param>
    /// <param name="picks">Which the layer gives back so far.</param>
    public RestoredFieldsViewModel(IReadOnlyList<RestoreCandidate> candidates, FieldPicks picks)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        ArgumentNullException.ThrowIfNull(picks);
        void Changed(bool on)
        {
            _given += on ? 1 : -1;
            this.RaisePropertyChanged(nameof(Summary));
        }
        Winners =
        [
            .. candidates.GroupBy(c => c.Winner).OrderBy(g => g.Key.FileName.String, StringComparer.OrdinalIgnoreCase).Select(winner =>
            {
                List<PickNode> records =
                [
                    .. winner.GroupBy(c => c.Pick.Record).OrderBy(g => RestoredFieldText.Record(g.First()), StringComparer.OrdinalIgnoreCase).Select(record =>
                    {
                        List<PickNode> fields = [.. record.Select(c => new FieldPickNode(c, picks.Picked(c.Pick, c.Tagged), Changed))];
                        _fields.AddRange(fields.Cast<FieldPickNode>());
                        return new GroupPickNode(RestoredFieldText.Record(record.First()), Formats.Format(Formats.RestoredFieldsFieldCount, fields.Count), fields);
                    }),
                ];
                return new GroupPickNode(winner.Key.FileName.String, Formats.Format(Formats.RestoredFieldsRecordCount, records.Count), records);
            }),
        ];
        _given = _fields.Count(f => f.IsOn is true);
    }

    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    /// <summary>The winning plugins, each with its records and their fields.</summary>
    public IReadOnlyList<GroupPickNode> Winners { get; }

    public bool IsEmpty => _fields.Count == 0;

    /// <summary>How many fields and records are listed, and how many fields are given back.</summary>
    public string Summary => Formats.Format(Formats.RestoredFieldsSummary, _fields.Count, Winners.Sum(w => w.Children.Count), _given);

    /// <summary>Lists only the plugins, records and fields whose words hold this; every one when empty.</summary>
    public string Search
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            Show(value.Trim());
        }
    } = "";

    /// <summary>The picks as the rows have them, kept only where they differ from the default.</summary>
    public FieldPicks Picks => new(
        _fields.Where(f => f.IsOn is true && !f.Candidate.Tagged).Select(f => f.Candidate.Pick).ToHashSet(),
        _fields.Where(f => f.IsOn is false && f.Candidate.Tagged).Select(f => f.Candidate.Pick).ToHashSet());

    private void Show(string search)
    {
        bool Holds(string text) => text.Contains(search, StringComparison.CurrentCultureIgnoreCase);
        foreach (var winner in Winners)
        {
            var anyRecord = false;
            foreach (var record in winner.Children.Cast<GroupPickNode>())
            {
                var anyField = false;
                foreach (var row in record.Children.Cast<FieldPickNode>())
                {
                    row.IsShown = search.Length == 0 || Holds(winner.Label) || Holds(record.Label) || Holds(row.Label) || Holds(row.Candidate.Setter.FileName.String);
                    anyField |= row.IsShown;
                }
                record.IsShown = anyField;
                anyRecord |= anyField;
            }
            winner.IsShown = anyRecord;
        }
    }
}
