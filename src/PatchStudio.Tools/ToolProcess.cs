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

    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(250);

    /// <param name="command">How it is started.</param>
    /// <param name="failure">Given the end of what it printed so far, every moment and once it ended, says what failed; null while nothing did.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>Its exit code, and the end of what it printed.</returns>
    /// <exception cref="ToolFailedException">It does not start, or failed as told; it and the programs it started are stopped.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled; it and the programs it started are stopped.</exception>
    public static (int Exit, string Printed) Run(ToolCommand command, Func<string, string?>? failure = null, CancellationToken cancel = default)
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
        string Printed()
        {
            lock (printed)
            {
                return printed.ToString().Trim();
            }
        }
        using var process = new Process { StartInfo = start };
        process.OutputDataReceived += (_, line) => Print(line.Data, ended[0]);
        process.ErrorDataReceived += (_, line) => Print(line.Data, ended[1]);
        try
        {
            process.Start();
        }
        catch (Win32Exception missing)
        {
            throw new ToolFailedException(missing.Message, missing);
        }
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        string? failed = null;
        using (cancel.Register(() => Stop(process)))
        {
            try
            {
                // without a timeout it waits for anything the program left running that can still print
                while (failed is null && !cancel.IsCancellationRequested && !process.WaitForExit(Moment))
                {
                    failed = failure?.Invoke(Printed());
                }
            }
            finally
            {
                Stop(process);
                process.WaitForExit(Patience);
            }
        }
        Task.WaitAll([.. ended.Select(e => e.Task)], Patience);
        process.CancelOutputRead();
        process.CancelErrorRead();
        cancel.ThrowIfCancellationRequested();
        failed ??= failure?.Invoke(Printed());
        return failed is null ? (process.ExitCode, Printed()) : throw new ToolFailedException(failed, Printed());
    }

    private static void Stop(Process process)
    {
        if (process.HasExited)
        {
            return;
        }
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception e) when (e is InvalidOperationException or Win32Exception or AggregateException)
        {
            // it ended by itself, or it or a program it started cannot be stopped
        }
    }
}
