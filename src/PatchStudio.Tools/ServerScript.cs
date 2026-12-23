// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;

namespace PatchStudio.Tools;

/// <summary>A program asked by a script beside it, for a port only its sandbox sees.</summary>
internal sealed class ServerScript : IWindowsServer
{
    /// <summary>How long an answer may take.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromMinutes(5);

    // given the port, how long an answer may take, the folder and the program; says a line once the program answers, then reads a path and a file to post there each time, puts the answer beside the file and says how that went
    internal const string Script = """
        port="$1" patience="$2"; cd "$3" || exit 1; shift 3
        wine "$@" < /dev/null > /dev/null &
        until curl -s -o /dev/null -m 5 "http://127.0.0.1:$port/"; do
          kill -0 $! 2> /dev/null || exit 1
          sleep 0.2
        done
        echo ready
        while IFS= read -r path && IFS= read -r file; do
          curl -s -o "$file.answer" -m "$patience" --data-binary "@$file" "http://127.0.0.1:$port$path"
          echo $?
        done
        """;

    private readonly ToolConversation _script;
    private readonly string _body;

    private bool _stopped;

    private ServerScript(ToolCommand command, string body)
    {
        _script = new(command);
        _body = body;
    }

    /// <summary>What the script is given.</summary>
    public static IReadOnlyList<string> Arguments(ServerProgram server) =>
        ["-c", Script, "bash", server.Port.ToString(CultureInfo.InvariantCulture), Patience.TotalSeconds.ToString(CultureInfo.InvariantCulture), server.Folder, server.Program];

    /// <summary>Starts it, and waits until it answers.</summary>
    /// <param name="command">Runs the script.</param>
    /// <param name="folder">A folder the script sees, where what is posted goes.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="ToolFailedException">It does not start, or ends before it answers.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled.</exception>
    public static ServerScript Start(ToolCommand command, string folder, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var server = new ServerScript(command, Path.Combine(folder, "asked"));
        try
        {
            using (cancel.Register(server.Dispose))
            {
                if (server._script.Hear() is null)
                {
                    cancel.ThrowIfCancellationRequested();
                    throw new ToolFailedException("It ended before it answered", server._script.Errors);
                }
            }
            return server;
        }
        catch
        {
            server.Dispose();
            throw;
        }
    }

    /// <inheritdoc/>
    public string? Post(string path, string body)
    {
        File.WriteAllText(_body, body);
        _script.Say(path);
        _script.Say(_body);
        return _script.Hear() == "0" ? File.ReadAllText(_body + ".answer") : null;
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        if (!Interlocked.Exchange(ref _stopped, true))
        {
            _script.Dispose();
        }
    }
}
