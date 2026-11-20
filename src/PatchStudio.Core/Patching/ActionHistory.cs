// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A project's actions with undo and redo; an undone step is kept until a new one replaces it.</summary>
/// <remarks>A step is the actions one user command records; the loaded actions are one step each.</remarks>
public sealed class ActionHistory(IEnumerable<ProjectAction> actions)
{
    private readonly List<IReadOnlyList<ProjectAction>> _done = [.. actions.Select(a => (IReadOnlyList<ProjectAction>)[a])];
    private readonly Stack<IReadOnlyList<ProjectAction>> _undone = [];

    /// <summary>The actions in effect, oldest first; one list until the steps change.</summary>
    [System.Diagnostics.CodeAnalysis.AllowNull]
    public IReadOnlyList<ProjectAction> Actions { get => field ??= [.. _done.SelectMany(s => s)]; private set; }

    public bool CanUndo => _done.Count > 0;

    public bool CanRedo => _undone.Count > 0;

    /// <summary>Records actions as one step.</summary>
    public void Do(IReadOnlyList<ProjectAction> step)
    {
        if (step.Count == 0)
        {
            return;
        }
        _done.Add(step);
        _undone.Clear();
        Actions = null;
    }

    public void Undo()
    {
        _undone.Push(_done[^1]);
        _done.RemoveAt(_done.Count - 1);
        Actions = null;
    }

    public void Redo()
    {
        _done.Add(_undone.Pop());
        Actions = null;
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
        Actions = null;
    }
}
