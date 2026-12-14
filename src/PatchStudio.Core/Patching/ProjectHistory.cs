// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A session's project as it stands with undo and redo, each step the project before and after one user command; kept in memory only.</summary>
/// <param name="opened">The project as opened, which nothing undoes past.</param>
public sealed class ProjectHistory(Project opened)
{
    private readonly Stack<Project> _done = [];
    private readonly Stack<Project> _undone = [];

    public Project Current { get; private set; } = opened;

    public bool CanUndo => _done.Count > 0;

    public bool CanRedo => _undone.Count > 0;

    /// <summary>Makes the project the current one, as one step.</summary>
    public void Do(Project next)
    {
        if (ReferenceEquals(next, Current))
        {
            return;
        }
        _done.Push(Current);
        _undone.Clear();
        Current = next;
    }

    public void Undo()
    {
        _undone.Push(Current);
        Current = _done.Pop();
    }

    public void Redo()
    {
        _done.Push(Current);
        Current = _undone.Pop();
    }

    /// <summary>Renames the project throughout, so no undo or redo names it otherwise.</summary>
    public void Rename(string name)
    {
        var (current, done, undone) = Marked();
        Restore((current with { Name = name }, [.. done.Select(p => p with { Name = name })], [.. undone.Select(p => p with { Name = name })]));
    }

    /// <summary>The history as it stands, to go back to with <see cref="Restore"/>.</summary>
    public (Project Current, Project[] Done, Project[] Undone) Marked() => (Current, [.. _done], [.. _undone]);

    /// <summary>Puts the history back as it stood when marked.</summary>
    public void Restore((Project Current, Project[] Done, Project[] Undone) mark)
    {
        Current = mark.Current;
        _done.Clear();
        _undone.Clear();
        foreach (var project in mark.Done.Reverse())
        {
            _done.Push(project);
        }
        foreach (var project in mark.Undone.Reverse())
        {
            _undone.Push(project);
        }
    }
}
