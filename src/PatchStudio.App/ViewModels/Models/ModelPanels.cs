// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Models;

/// <summary>
/// The panels showing a record's models, textures and meshes, by panel ID: the first of a kind by the kind's name, another as
/// <c>kind:number</c>. Each shows the focused record unless pinned, and catches up with the focus once unpinned.
/// </summary>
/// <param name="make">Makes a panel of a kind, by the kind's name.</param>
internal sealed class ModelPanels(IReadOnlyDictionary<string, Func<IRecordPanel>> make) : IDisposable
{
    private readonly Dictionary<string, IRecordPanel> _panels = [with(StringComparer.Ordinal)];
    // what each panel was last asked to show
    private readonly Dictionary<IRecordPanel, (RecordKind Kind, RecordSummary Record)> _showing = [];
    private (RecordKind Kind, RecordSummary Record)? _focus;

    /// <returns>The kind a panel ID names.</returns>
    public static string KindOf(string id) => id.Split(':')[0];

    /// <returns>Whether a panel ID names another of its kind rather than the first.</returns>
    public static bool IsCopy(string id) => id.Contains(':', StringComparison.Ordinal);

    /// <returns>The number of another of its kind, as its title shows it.</returns>
    public static string NumberOf(string id) => id[(id.IndexOf(':', StringComparison.Ordinal) + 1)..];

    /// <returns>The panel with that ID, made at its first asking; null for an ID of no kind.</returns>
    public IRecordPanel? For(string id)
    {
        if (_panels.TryGetValue(id, out var panel))
        {
            return panel;
        }
        if (!make.TryGetValue(KindOf(id), out var made))
        {
            return null;
        }
        _panels[id] = panel = made();
        panel.PropertyChanged += Unpinned;
        if (_focus is { } focus)
        {
            Show(panel, focus);
        }
        return panel;
    }

    /// <returns>An ID no panel of the kind has yet.</returns>
    public string NextId(string kind) =>
        Enumerable.Range(2, _panels.Count + 1).Select(n => $"{kind}:{n.ToString(CultureInfo.InvariantCulture)}").First(id => !_panels.ContainsKey(id));

    /// <summary>Shows the focused record in each panel not pinned.</summary>
    public void Focus(RecordKind kind, RecordSummary record)
    {
        _focus = (kind, record);
        foreach (var panel in _panels.Values.Where(p => !p.IsPinned))
        {
            Show(panel, (kind, record));
        }
    }

    /// <summary>The records the panels show and the one focused, each once.</summary>
    public IReadOnlyList<(RecordKind Kind, RecordSummary Record)> Showing =>
        [.. (_focus is { } focus ? _showing.Values.Prepend(focus) : _showing.Values).DistinctBy(s => (s.Kind, s.Record.FormKey))];

    /// <summary>Shows in every panel, pinned or out of view too, its record as the modlist read again has it, and nothing once it is gone.</summary>
    /// <param name="found">Each record of <see cref="Showing"/> the modlist still has.</param>
    public void Move(IReadOnlyDictionary<FormKey, RecordSummary> found)
    {
        _focus = Moved(_focus);
        foreach (var panel in _panels.Values)
        {
            var shown = Moved(_showing.TryGetValue(panel, out var was) ? was : null);
            if (shown is { } now)
            {
                _showing[panel] = now;
            }
            else if (!_showing.Remove(panel))
            {
                continue;
            }
            panel.Move(shown);
        }

        (RecordKind, RecordSummary)? Moved((RecordKind Kind, RecordSummary Record)? shown) =>
            shown is var (kind, record) && found.TryGetValue(record.FormKey, out var now) ? (kind, now) : null;
    }

    /// <summary>Lets go of a panel closed for good.</summary>
    public void Release(string id)
    {
        if (_panels.Remove(id, out var panel))
        {
            panel.PropertyChanged -= Unpinned;
            _showing.Remove(panel);
            panel.Dispose();
        }
    }

    public void Dispose()
    {
        foreach (var id in _panels.Keys.ToList())
        {
            Release(id);
        }
    }

    private void Unpinned(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(IRecordPanel.IsPinned) && sender is IRecordPanel { IsPinned: false } panel && _focus is { } focus)
        {
            Show(panel, focus);
        }
    }

    private void Show(IRecordPanel panel, (RecordKind Kind, RecordSummary Record) record)
    {
        _showing[panel] = record;
        panel.Show(record.Kind, record.Record);
    }
}
