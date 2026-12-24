// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Tools;

/// <summary>A tool that is a program of its own, started once or several times for one result.</summary>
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
        CheckInputs(run);
        if (run.Data is { } data)
        {
            run.Log?.Name(data, ToolFolder.Data);
        }
        run.Log?.Name(run.Output, ToolFolder.Output);
        run.Log?.Name(run.Folder, ToolFolder.Temp);
        foreach (var command in Commands(run))
        {
            var (code, printed) = ToolProcess.Run(command, p => Failure(run, p), log: run.Log, cancel: run.Cancel);
            CheckEnd(run, code, printed);
        }
        CheckOutput(run);
        return Records(run);
    }

    /// <summary>Checks before it starts that everything it is asked to work on is there.</summary>
    /// <exception cref="ToolFailedException">Something is missing.</exception>
    protected virtual void CheckInputs(ToolRun run)
    {
    }

    /// <summary>How it is started, each time once the one before ended well and anything it reads its settings from is written.</summary>
    protected abstract IEnumerable<ToolCommand> Commands(ToolRun run);

    /// <summary>Looks every moment while it runs, and once it ended, for a sign that it failed, such as in its log; one that waits on a dialog never ends
    /// by itself.</summary>
    /// <param name="run">The run.</param>
    /// <param name="printed">The end of what it printed so far.</param>
    /// <returns>What failed, which stops it; null while nothing did.</returns>
    protected virtual string? Failure(ToolRun run, string printed) => null;

    /// <summary>Checks how it ended, each time it was started.</summary>
    /// <param name="run">The run.</param>
    /// <param name="code">Its exit code.</param>
    /// <param name="printed">The end of what it printed.</param>
    /// <exception cref="ToolFailedException">It did not.</exception>
    protected virtual void CheckEnd(ToolRun run, int code, string printed)
    {
        if (code != 0)
        {
            throw new ToolFailedException(ToolFailure.ExitCode, printed, code.ToString(CultureInfo.InvariantCulture));
        }
    }

    /// <summary>Checks what it made, all of it, which a program can get wrong and still end well.</summary>
    /// <exception cref="ToolFailedException">It is not what was asked for.</exception>
    protected virtual void CheckOutput(ToolRun run)
    {
    }

    /// <summary>Reads the records it made.</summary>
    protected virtual ToolRecords Records(ToolRun run) => ToolRecords.None;
}
