// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A tool that is a program of its own.</summary>
public abstract class ProgramTool : ITool
{
    public abstract string Name { get; }

    public abstract string Generator { get; }

    public abstract string Version { get; }

    public abstract IReadOnlyDictionary<string, object> Settings { get; }

    public abstract ModlistShown Shown { get; }

    public abstract ToolReads Reads { get; }

    public ToolRecords Run(ToolRun run)
    {
        ArgumentNullException.ThrowIfNull(run);
        var (code, printed) = ToolProcess.Run(Command(run), run.Cancel);
        Check(run, code, printed);
        return Records(run);
    }

    /// <summary>How it is started, once anything it reads its settings from is written.</summary>
    protected abstract ToolCommand Command(ToolRun run);

    /// <summary>Checks that it did its work.</summary>
    /// <param name="run">The run.</param>
    /// <param name="code">Its exit code.</param>
    /// <param name="printed">The end of what it printed.</param>
    /// <exception cref="ToolFailedException">It did not.</exception>
    protected virtual void Check(ToolRun run, int code, string printed)
    {
        if (code != 0)
        {
            throw new ToolFailedException($"exit code {code}", printed);
        }
    }

    /// <summary>Reads the records it made.</summary>
    protected virtual ToolRecords Records(ToolRun run) => ToolRecords.None;
}
