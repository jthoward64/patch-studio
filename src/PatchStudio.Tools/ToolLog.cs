// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>What the programs of one run say as they go: the newest lines, as they wrote them, and the run's own folders they name.</summary>
public sealed class ToolLog
{
    /// <summary>How many of the newest lines are kept.</summary>
    public const int Kept = 500;

    private readonly Lock _lock = new();
    private readonly Queue<string> _lines = new(Kept);
    private readonly List<(string Folder, ToolFolder Kind)> _folders = [];

    /// <summary>Raised on the writer's thread for each line added.</summary>
    public event EventHandler? Added;

    /// <summary>The newest lines, oldest first.</summary>
    public IReadOnlyList<string> Lines
    {
        get
        {
            lock (_lock)
            {
                return [.. _lines];
            }
        }
    }

    /// <summary>The run's own folders, as its programs see them.</summary>
    public IReadOnlyList<(string Folder, ToolFolder Kind)> Folders
    {
        get
        {
            lock (_lock)
            {
                return [.. _folders];
            }
        }
    }

    /// <summary>Adds a line, dropping the oldest past <see cref="Kept"/>.</summary>
    public void Add(string line)
    {
        lock (_lock)
        {
            if (_lines.Count == Kept)
            {
                _lines.Dequeue();
            }
            _lines.Enqueue(line);
        }
        Added?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Tells one of the run's own folders, as its programs see it.</summary>
    public void Name(string folder, ToolFolder kind)
    {
        ArgumentNullException.ThrowIfNull(folder);
        var bare = folder.TrimEnd('\\', '/');
        lock (_lock)
        {
            if (bare.Length > 0 && !_folders.Contains((bare, kind)))
            {
                _folders.Add((bare, kind));
            }
        }
    }
}
