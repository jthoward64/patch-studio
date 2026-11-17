// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A project's actions with undo and redo; an undone action is kept until a new one replaces it.</summary>
public sealed class ActionHistory(IEnumerable<ProjectAction> actions)
{
    private readonly List<ProjectAction> _done = [.. actions];
    private readonly Stack<ProjectAction> _undone = [];

    /// <summary>The actions in effect, oldest first.</summary>
    public IReadOnlyList<ProjectAction> Actions => _done;

    public bool CanUndo => _done.Count > 0;

    public bool CanRedo => _undone.Count > 0;

    public void Do(ProjectAction action)
    {
        _done.Add(action);
        _undone.Clear();
    }

    public void Undo()
    {
        _undone.Push(_done[^1]);
        _done.RemoveAt(_done.Count - 1);
    }

    public void Redo() => _done.Add(_undone.Pop());
}
