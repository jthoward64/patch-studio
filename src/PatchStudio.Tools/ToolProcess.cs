// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.ExceptionServices;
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
    /// <param name="answer">Given each line it prints, says what to write to it; null for nothing. It reads nothing without it.</param>
    /// <param name="log">Given what it prints as it comes, but for the lines <paramref name="answer"/> is given; null for nowhere.</param>
    /// <param name="cancel">Stops it.</param>
    /// <returns>Its exit code, and the end of what it printed.</returns>
    /// <exception cref="ToolFailedException">It does not start, or failed as told; it and the programs it started are stopped.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled; it and the programs it started are stopped.</exception>
    public static (int Exit, string Printed) Run(ToolCommand command, Func<string, string?>? failure = null, Func<string, string?>? answer = null, ToolLog? log = null, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        cancel.ThrowIfCancellationRequested();
        var printed = new StringBuilder();
        void Print(string line)
        {
            log?.Add(line);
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
        using var process = Start(command, asks: answer is not null);
        ExceptionDispatchInfo? broken = null;
        void Answer(string line)
        {
            try
            {
                if (broken is null && answer(line) is { } said)
                {
                    process.StandardInput.Write(said + "\n");
                    process.StandardInput.Flush();
                }
            }
            catch (Exception e) when (e is not IOException)
            {
                broken = ExceptionDispatchInfo.Capture(e);
            }
        }
        Thread[] reading = [Reading(process.StandardOutput, answer is null ? Print : Answer), Reading(process.StandardError, Print)];
        string? failed = null;
        using (cancel.Register(() => Stop(process)))
        {
            try
            {
                // without a timeout it waits for anything the program left running that can still print
                while (failed is null && broken is null && !cancel.IsCancellationRequested && !process.WaitForExit(Moment))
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
        // a program it left running can keep them open
        var until = Stopwatch.StartNew();
        foreach (var thread in reading)
        {
            var left = Patience - until.Elapsed;
            thread.Join(left > TimeSpan.Zero ? left : TimeSpan.Zero);
        }
        cancel.ThrowIfCancellationRequested();
        broken?.Throw();
        failed ??= failure?.Invoke(Printed());
        return failed is null ? (process.ExitCode, Printed()) : throw new ToolFailedException(failed, Printed());
    }

    /// <summary>Starts it, what it prints redirected.</summary>
    /// <param name="command">How it is started.</param>
    /// <param name="asks">Whether its standard input is redirected too.</param>
    /// <exception cref="ToolFailedException">It does not start.</exception>
    internal static Process Start(ToolCommand command, bool asks = false)
    {
        var start = new ProcessStartInfo(command.Program, command.Arguments)
        {
            WorkingDirectory = command.Folder,
            RedirectStandardInput = asks,
            StandardInputEncoding = asks ? new UTF8Encoding(false) : null,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        foreach (var (name, value) in command.Environment)
        {
            start.Environment[name] = value;
        }
        var process = new Process { StartInfo = start };
        try
        {
            process.Start();
            return process;
        }
        catch (Win32Exception missing)
        {
            process.Dispose();
            throw new ToolFailedException(ToolFailure.DidNotStart, missing, Path.GetFileName(command.Program));
        }
    }

    // a thread of its own, as the pool's can all be busy while the program ends
    internal static Thread Reading(StreamReader from, Action<string> print)
    {
        var thread = new Thread(() =>
        {
            try
            {
                while (from.ReadLine() is { } line)
                {
                    print(line);
                }
            }
            catch (Exception e) when (e is IOException or ObjectDisposedException)
            {
                // closed with the process
            }
        })
        { IsBackground = true, Name = "Tool output" };
        thread.Start();
        return thread;
    }

    internal static void Stop(Process process)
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
