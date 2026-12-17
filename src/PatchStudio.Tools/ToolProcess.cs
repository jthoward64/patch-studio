// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace PatchStudio.Tools;

/// <summary>Runs a program to its end.</summary>
public static class ToolProcess
{
    // the end of what it printed, where a program says why it failed
    private const int Kept = 1 << 16;

    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(1);

    /// <returns>Its exit code, and the end of what it printed.</returns>
    /// <exception cref="ToolFailedException">It does not start.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled; it and the programs it started are stopped.</exception>
    public static (int Exit, string Printed) Run(ToolCommand command, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        cancel.ThrowIfCancellationRequested();
        var start = new ProcessStartInfo(command.Program, command.Arguments)
        {
            WorkingDirectory = command.Folder,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var (name, value) in command.Environment)
        {
            start.Environment[name] = value;
        }
        var printed = new StringBuilder();
        TaskCompletionSource[] ended = [new(), new()];
        void Print(string? line, TaskCompletionSource end)
        {
            if (line is null)
            {
                end.TrySetResult();
                return;
            }
            lock (printed)
            {
                printed.AppendLine(line);
                if (printed.Length > 2 * Kept)
                {
                    printed.Remove(0, printed.Length - Kept);
                }
            }
        }
        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, line) => Print(line.Data, ended[0]);
        process.ErrorDataReceived += (_, line) => Print(line.Data, ended[1]);
        try
        {
            process.Start();
        }
        catch (Win32Exception failed)
        {
            throw new ToolFailedException(failed.Message, failed);
        }
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        using (cancel.Register(() => Stop(process)))
        {
            // without a timeout it waits for anything the program left running that can still print
            while (!process.WaitForExit(int.MaxValue))
            {
            }
        }
        Task.WaitAll([.. ended.Select(e => e.Task)], Patience);
        process.CancelOutputRead();
        process.CancelErrorRead();
        cancel.ThrowIfCancellationRequested();
        lock (printed)
        {
            return (process.ExitCode, printed.ToString().Trim());
        }
    }

    private static void Stop(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // it ended by itself
        }
    }
}
