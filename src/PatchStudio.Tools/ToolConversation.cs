// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Text;

namespace PatchStudio.Tools;

/// <summary>A program kept running, told and heard line by line.</summary>
public sealed class ToolConversation : IDisposable
{
    private readonly Process _process;
    private readonly StringBuilder _errors = new();
    private readonly Thread _reading;

    /// <param name="command">How it is started.</param>
    /// <exception cref="ToolFailedException">It does not start.</exception>
    public ToolConversation(ToolCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        _process = ToolProcess.Start(command, asks: true);
        _reading = ToolProcess.Reading(_process.StandardError, line =>
        {
            lock (_errors)
            {
                _errors.AppendLine(line);
            }
        });
    }

    /// <summary>What it printed as errors; once it ended, all of it.</summary>
    public string Errors
    {
        get
        {
            _reading.Join(TimeSpan.FromSeconds(1));
            lock (_errors)
            {
                return _errors.ToString().Trim();
            }
        }
    }

    /// <summary>Says a line to it; one that ended does not hear it.</summary>
    public void Say(string line)
    {
        try
        {
            // not its writer, whose encoding is the system's
            var input = _process.StandardInput.BaseStream;
            input.Write(Encoding.UTF8.GetBytes(line + "\n"));
            input.Flush();
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
            // Hear tells
        }
    }

    /// <returns>The next line it prints; null when it ended.</returns>
    public string? Hear()
    {
        try
        {
            return _process.StandardOutput.ReadLine();
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
            return null;
        }
    }

    /// <summary>Stops it, which ends a <see cref="Hear"/> under way.</summary>
    public void Dispose()
    {
        ToolProcess.Stop(_process);
        _process.Dispose();
    }
}
