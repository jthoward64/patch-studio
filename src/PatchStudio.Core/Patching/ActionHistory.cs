// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A project's actions by layer with undo and redo; an undone step is kept until a new one replaces it.</summary>
/// <remarks>The loaded actions are one step each.</remarks>
/// <param name="loaded">Each layer's actions as loaded.</param>
public sealed class ActionHistory(IEnumerable<LayerStep> loaded)
{
    private readonly List<LayerStep> _done = [.. loaded.SelectMany(s => s.Actions.Select(a => new LayerStep(s.Layer, [a])))];
    private readonly Stack<LayerStep> _undone = [];

    /// <summary>Each layer's actions in effect, oldest first; one dictionary until the steps change.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public IReadOnlyDictionary<string, IReadOnlyList<ProjectAction>> ByLayer
    {
        get => field ??= _done.GroupBy(s => s.Layer, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => (IReadOnlyList<ProjectAction>)[.. g.SelectMany(s => s.Actions)], StringComparer.Ordinal);
        private set;
    }

    public bool CanUndo => _done.Count > 0;

    public bool CanRedo => _undone.Count > 0;

    /// <summary>A layer's actions in effect, oldest first.</summary>
    public IReadOnlyList<ProjectAction> Of(string layer) => ByLayer.GetValueOrDefault(layer) ?? [];

    /// <summary>Records actions as one step in a layer.</summary>
    public void Do(string layer, IReadOnlyList<ProjectAction> step)
    {
        if (step.Count == 0)
        {
            return;
        }
        _done.Add(new LayerStep(layer, step));
        _undone.Clear();
        ByLayer = null;
    }

    public void Undo()
    {
        _undone.Push(_done[^1]);
        _done.RemoveAt(_done.Count - 1);
        ByLayer = null;
    }

    public void Redo()
    {
        _done.Add(_undone.Pop());
        ByLayer = null;
    }

    /// <summary>The history as it stands, to go back to with <see cref="Restore"/>.</summary>
    public HistoryMark Marked() => new([.. _done], [.. _undone]);

    /// <summary>Puts the history back as it stood when marked.</summary>
    public void Restore(HistoryMark mark)
    {
        _done.Clear();
        _done.AddRange(mark.Done);
        _undone.Clear();
        foreach (var step in mark.Undone.Reverse())
        {
            _undone.Push(step);
        }
        ByLayer = null;
    }
}
