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

    /// <summary>The actions in effect, oldest first.</summary>
    public IReadOnlyList<ProjectAction> Actions => [.. _done.SelectMany(s => s)];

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
    }

    public void Undo()
    {
        _undone.Push(_done[^1]);
        _done.RemoveAt(_done.Count - 1);
    }

    public void Redo() => _done.Add(_undone.Pop());
}
