// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Globalization;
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
            panel.Show(focus.Kind, focus.Record);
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
            panel.Show(kind, record);
        }
    }

    /// <summary>Lets go of a panel closed for good.</summary>
    public void Release(string id)
    {
        if (_panels.Remove(id, out var panel))
        {
            panel.PropertyChanged -= Unpinned;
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
            panel.Show(focus.Kind, focus.Record);
        }
    }
}
