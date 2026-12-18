// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A session's project as it stands with undo and redo, each step kept as what it changed; in memory only.</summary>
/// <param name="opened">The project as opened, which nothing undoes past.</param>
/// <param name="limit">The most steps kept for undo; the oldest is dropped past it.</param>
internal sealed class ProjectHistory(Project opened, int limit = ProjectHistory.DefaultLimit)
{
    public const int DefaultLimit = 100;

    // the latest step last
    private readonly LinkedList<ProjectDiff> _done = [];
    private readonly Stack<ProjectDiff> _undone = [];

    public Project Current
    {
        get;
        private set
        {
            ActiveLayer = LayerOperations.StillActive(ActiveLayer, field, value);
            field = value;
        }
    } = opened;

    /// <summary>The ID of the layer edits go into, which no step changes: one gone gives way to the layer below it; null when there are no layers.</summary>
    public string? ActiveLayer { get; private set; } = LayerOperations.FirstActive(opened);

    /// <summary>Makes the layer the active one, as no step; nothing when the project has no such layer.</summary>
    public void Activate(string layer)
    {
        if (Current.Layers.Any(l => l.Id == layer))
        {
            ActiveLayer = layer;
        }
    }

    public bool CanUndo => _done.Count > 0;

    public bool CanRedo => _undone.Count > 0;

    /// <summary>Every layer the project holds now or that undo or redo can bring back.</summary>
    public IEnumerable<RulesLayer> Layers => Current.Layers.Concat(_done.Concat(_undone).SelectMany(s => s.Layers));

    /// <summary>The latest step done, to tell it from one done since; null when there is none.</summary>
    public object? Latest => _done.Last?.Value;

    /// <summary>Makes the project the current one, as one step.</summary>
    public void Do(Project next)
    {
        if (ReferenceEquals(next, Current))
        {
            return;
        }
        _done.AddLast(ProjectDiff.Between(Current, next));
        while (_done.Count > Math.Max(limit, 1))
        {
            _done.RemoveFirst();
        }
        _undone.Clear();
        Current = next;
    }

    public void Undo()
    {
        var step = _done.Last!.Value;
        _done.RemoveLast();
        Current = step.Undo(Current);
        _undone.Push(step);
    }

    /// <summary>Makes the steps done since the one given one step; nothing when that step is no longer done.</summary>
    /// <param name="since">The step <see cref="Latest"/> gave before them; null for every step done.</param>
    public void Join(object? since)
    {
        var joined = new List<ProjectDiff>();
        for (var node = _done.Last; node is not null && !ReferenceEquals(node.Value, since); node = node.Previous)
        {
            joined.Add(node.Value);
        }
        if (joined.Count < 2 || (since is not null && joined.Count == _done.Count))
        {
            return;
        }
        var before = joined.Aggregate(Current, (project, step) => step.Undo(project));
        foreach (var _ in joined)
        {
            _done.RemoveLast();
        }
        _done.AddLast(ProjectDiff.Between(before, Current));
    }

    public void Redo()
    {
        var step = _undone.Pop();
        Current = step.Redo(Current);
        _done.AddLast(step);
    }

    /// <summary>Renames the project throughout, so no undo or redo names it otherwise.</summary>
    public void Rename(string name)
    {
        var (_, _, done, undone) = Marked();
        Restore(new(Current with { Name = name }, ActiveLayer, [.. done.Select(s => s.Renamed(name))], [.. undone.Select(s => s.Renamed(name))]));
    }

    /// <summary>Makes the project the one the change leaves, as no step: undo and redo keep its IDs and last export, the only things it may change.</summary>
    public void Keep(Func<Project, Project> change) => Current = change(Current);

    /// <summary>The history as it stands, to go back to with <see cref="Restore"/>.</summary>
    public HistoryMark Marked() => new(Current, ActiveLayer, [.. _done.Reverse()], [.. _undone]);

    /// <summary>Puts the history back as it stood when marked.</summary>
    public void Restore(HistoryMark mark)
    {
        (Current, ActiveLayer) = (mark.Current, mark.ActiveLayer);
        _done.Clear();
        _undone.Clear();
        foreach (var step in mark.Done.Reverse())
        {
            _done.AddLast(step);
        }
        foreach (var step in mark.Undone.Reverse())
        {
            _undone.Push(step);
        }
    }

    /// <summary>A history as it stood: the project then, its active layer, and its steps, the latest first.</summary>
    public sealed record HistoryMark(Project Current, string? ActiveLayer, IReadOnlyList<ProjectDiff> Done, IReadOnlyList<ProjectDiff> Undone)
    {
        /// <summary>Whether the other is the same project with the same active layer and steps.</summary>
        public bool SameAs(HistoryMark other) =>
            ReferenceEquals(Current, other.Current) && ActiveLayer == other.ActiveLayer && Done.SequenceEqual(other.Done, ReferenceEqualityComparer.Instance) && Undone.SequenceEqual(other.Undone, ReferenceEqualityComparer.Instance);
    }
}
