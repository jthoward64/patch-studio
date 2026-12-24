// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>Where a Windows program runs.</summary>
public interface IWindowsHost
{
    /// <summary>Whether it is installed.</summary>
    bool Installed { get; }

    /// <summary>The <c>AppData/Local</c> its programs have, once <see cref="Prepare"/> made it.</summary>
    string LocalAppData { get; }

    /// <summary>The <c>Documents</c> its programs have, once <see cref="Prepare"/> made it.</summary>
    string Documents { get; }

    /// <summary>A path as its programs name it.</summary>
    string PathOf(string path);

    /// <summary>Makes it ready unless an earlier run did.</summary>
    /// <param name="windows">What becomes of its programs' windows.</param>
    /// <param name="display">The display its programs will be run on; null for the user's, or for none when they are not drawn.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="ToolFailedException">It cannot be made ready.</exception>
    void Prepare(ProgramWindows windows, HiddenDisplay? display = null, CancellationToken cancel = default);

    /// <summary>Tells its programs where the game is, where the game's own setup does.</summary>
    /// <param name="game">The game, as its setup names it.</param>
    /// <param name="folder">Its folder, as its programs name it.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="ToolFailedException">They cannot be told.</exception>
    void TellGame(string game, string folder, CancellationToken cancel = default);

    /// <summary>How a program is started.</summary>
    /// <param name="program">Its path.</param>
    /// <param name="arguments">Its arguments.</param>
    /// <param name="folders">Folders of this computer it reads and writes, beside the one all its programs see.</param>
    ToolCommand Command(string program, IReadOnlyList<string> arguments, params IReadOnlyList<string> folders);

    /// <summary>Whether a port its programs listen on is theirs alone, so that hosts of several folders can serve on one at once.</summary>
    bool OwnsPorts => false;

    /// <summary>Whether something else already listens on a port a server would.</summary>
    bool Taken(int port) => !OwnsPorts && LocalServer.Taken(port);

    /// <summary>Starts a program that is asked over HTTP, and waits until it answers.</summary>
    /// <param name="server">The program.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="ToolFailedException">It does not start, or ends before it answers.</exception>
    /// <exception cref="OperationCanceledException">It was cancelled.</exception>
    IWindowsServer Serve(ServerProgram server, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(server);
        var command = Command(server.Program, [], server.Folder);
        var environment = new Dictionary<string, string?>(command.Environment);
        foreach (var (name, value) in server.Environment)
        {
            environment[name] = value;
        }
        return LocalServer.Start(command with { Folder = server.Folder, Environment = environment }, server.Port, cancel);
    }

    /// <summary>Runs programs one after another in each of several queues, the queues at once, whatever becomes of any of them.</summary>
    /// <param name="queues">The programs, all in the folder every program sees.</param>
    /// <param name="ended">Given each as it ends and its exit code, from any thread.</param>
    /// <param name="cancel">Stops them all.</param>
    /// <exception cref="ToolFailedException">They cannot be started, or what runs them ended before each had run.</exception>
    /// <exception cref="OperationCanceledException">They were cancelled.</exception>
    void RunAll(IReadOnlyList<IReadOnlyList<WindowsRun>> queues, Action<WindowsRun, int> ended, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(queues);
        Task[] running =
        [
            .. queues.Select(q => Task.Factory.StartNew(
                () =>
                {
                    foreach (var run in q)
                    {
                        ended(run, ToolProcess.Run(Command(run.Program, run.Arguments) with { Folder = run.Folder }, cancel: cancel).Exit);
                    }
                },
                cancel, TaskCreationOptions.LongRunning, TaskScheduler.Default)),
        ];
        Task.WhenAll(running).GetAwaiter().GetResult();
    }
}
