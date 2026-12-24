// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tools;

/// <summary>Wine's Flatpak with a Windows of its own, whose programs see one folder of this computer and no network.</summary>
/// <param name="folder">The folder they see, which holds that Windows between runs.</param>
/// <param name="flatpak">Flatpak's program; null for the one on the path.</param>
/// <param name="installation">The folder of the user's Flatpaks; null for the usual one.</param>
public sealed class WineFlatpak(string folder, string? flatpak = null, string? installation = null) : IWindowsHost
{
    /// <summary>The Flatpak it needs.</summary>
    public const string App = "org.winehq.Wine";

    // folders of the user's it opens unless told not to
    private static readonly string[] Opened = ["documents", "desktop", "pictures", "music", "videos", "download"];

    // the user's display, for programs whose windows are not drawn
    private static readonly string[] Displays = ["x11", "wayland", "fallback-x11"];

    // which of Wine's drivers draws windows; programs have them with none too
    private const string Driver = @"'HKCU\Software\Wine\Drivers' /v Graphics";

    // two sandboxes would each start a Wine server on the one prefix; each file has a queue's programs, every one as its folder, its count of words and then the words; told of each are its queue, its place in it and its exit code
    internal const string Queues = """
        wineserver -p
        queues=()
        for queue in "$@"; do
          number=0
          while IFS= read -r -d '' place && IFS= read -r -d '' count; do
            words=()
            for ((i = 0; i < count; i++)); do IFS= read -r -d '' word; words+=("$word"); done
            (cd "$place" && exec wine "${words[@]}") < /dev/null > /dev/null 2>&1
            echo "${#queues[@]} $number $?"
            number=$((number + 1))
          done < "$queue" &
          queues+=($!)
        done
        wait "${queues[@]}"
        wineserver -k
        """;

    private bool _drawn = true;

    private string Prefix => Path.Combine(folder, "wine");

    // there once the prefix is whole, naming the Wine that made it and, once that was told it, what becomes of windows
    private string Made => Path.Combine(folder, "wine-made");

    /// <summary>The newest branch installed; null when there is none.</summary>
    private string? Branch => Program is null ? null : Installations
        .Select(i => Path.Combine(i, "app", App, "x86_64")).Where(Directory.Exists).SelectMany(Directory.EnumerateDirectories)
        .Where(b => Path.Exists(Path.Combine(b, "active"))).Select(b => Path.GetFileName(b)).Where(b => b.StartsWith("stable", StringComparison.Ordinal)).Max(StringComparer.Ordinal);

    private string? Program => flatpak ?? ProgramPath.Find("flatpak");

    private string UserInstallation => installation ?? (Environment.GetEnvironmentVariable("FLATPAK_USER_DIR") is { Length: > 0 } named ? named
        : Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data ? data : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share"), "flatpak"));

    private string[] Installations => [UserInstallation, "/var/lib/flatpak"];

    /// <inheritdoc/>
    public bool Installed => Branch is not null;

    /// <inheritdoc/>
    public string LocalAppData => Path.Combine(User, "AppData", "Local");

    /// <inheritdoc/>
    public string Documents => Path.Combine(User, "Documents");

    private string User => Directory.EnumerateDirectories(Path.Combine(Prefix, "drive_c", "users")).First(u => Path.GetFileName(u) != "Public");

    /// <inheritdoc/>
    public string PathOf(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return "Z:" + path.Replace('/', '\\');
    }

    /// <inheritdoc/>
    public void Prepare(ProgramWindows windows, HiddenDisplay? display = null, CancellationToken cancel = default)
    {
        // made without a display unless there is a hidden one, so that nothing shows
        _drawn = display is not null;
        var branch = Branch ?? throw new ToolFailedException($"{App} is not installed");
        var made = File.Exists(Made) ? File.ReadAllLines(Made) : [];
        if (made.FirstOrDefault() != branch)
        {
            File.Delete(Made);
            made = [];
            if (Directory.Exists(Prefix))
            {
                Directory.Delete(Prefix, recursive: true);
            }
        }
        if (made.ElementAtOrDefault(1) != $"{windows}")
        {
            if (made.Length > 0)
            {
                File.WriteAllLines(Made, [branch]);
            }
            // the sandbox ends with its first program, and the registry with it unless it was written; a hidden display does not tell how that went, so the last step does
            List<string> steps =
            [
                .. made.Length == 0 ? ["wine wineboot -i"] : (string[])[],
                .. windows == ProgramWindows.Undrawn || made.Length > 0 ? [$"wine reg add {Driver} /d null /f"] : (string[])[],
                // only one that is there can be deleted
                .. windows == ProgramWindows.Drawn && made.Length > 0 ? [$"wine reg delete {Driver} /f"] : (string[])[],
                "wineserver -w", @"printf '%s\n' ""$1"" ""$2"" > ""$3""",
            ];
            var make = Flatpak(["--command=sh"], ["-c", string.Join(" && ", steps), "sh", branch, $"{windows}", Made]);
            var (_, printed) = ToolProcess.Run(display is null ? make : display.On(make), cancel: cancel);
            if (!File.Exists(Made) || File.ReadAllLines(Made).Length < 2)
            {
                throw new ToolFailedException("Wine could not be set up", printed);
            }
        }
        Unlink();
        _drawn = windows == ProgramWindows.Drawn;
    }

    /// <inheritdoc/>
    // the sandbox ends with its first program, and the registry with it unless it was written
    public void TellGame(string game, string folder, CancellationToken cancel = default)
    {
        var (exit, printed) = ToolProcess.Run(
            Flatpak(["--command=sh"], ["-c", "wine reg add \"$1\" /v 'Installed Path' /d \"$2\" /f && wineserver -w", "sh", $@"HKLM\Software\Wow6432Node\Bethesda Softworks\{game}", folder + @"\"]),
            cancel: cancel);
        if (exit != 0)
        {
            throw new ToolFailedException("Wine could not be set up", printed);
        }
    }

    /// <inheritdoc/>
    /// <remarks>One of Wine's own goes by its name.</remarks>
    public ToolCommand Command(string program, IReadOnlyList<string> arguments, params IReadOnlyList<string> folders) =>
        Flatpak([.. folders.Select(f => $"--filesystem={f}")], [program, .. arguments]);

    /// <inheritdoc/>
    public void RunAll(IReadOnlyList<IReadOnlyList<WindowsRun>> queues, Action<WindowsRun, int> ended, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(queues);
        using var staging = StagingFolder.In(Path.Combine(folder, "queues"));
        List<string> files = [];
        foreach (var queue in queues)
        {
            files.Add(Path.Combine(staging.Path, $"{files.Count}"));
            File.WriteAllText(files[^1], QueueOf(queue));
        }
        var told = 0;
        var (_, printed) = ToolProcess.Run(
            Flatpak(["--command=bash"], ["-c", Queues, "bash", .. files]),
            answer: line =>
            {
                if (line.Split(' ') is [var queue, var run, var exit])
                {
                    ended(queues[int.Parse(queue, CultureInfo.InvariantCulture)][int.Parse(run, CultureInfo.InvariantCulture)], int.Parse(exit, CultureInfo.InvariantCulture));
                    told++;
                }
                return null;
            },
            cancel: cancel);
        if (told < queues.Sum(q => q.Count))
        {
            throw new ToolFailedException("Wine ended before every program ran", printed);
        }
    }

    /// <inheritdoc/>
    public bool OwnsPorts => true;

    /// <inheritdoc/>
    public IWindowsServer Serve(ServerProgram server, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(server);
        return ServerScript.Start(
            Flatpak(["--command=bash", $"--filesystem={server.Folder}", .. server.Environment.Select(e => $"--env={e.Key}={e.Value}")], ServerScript.Arguments(server)), folder, cancel);
    }

    /// <summary>A queue as <see cref="Queues"/> reads it.</summary>
    internal static string QueueOf(IEnumerable<WindowsRun> queue) => string.Concat(
        queue.SelectMany(r => (string[])[r.Folder, (r.Arguments.Count + 1).ToString(CultureInfo.InvariantCulture), r.Program, .. r.Arguments])
            .Select(w => w.Replace("\0", "", StringComparison.Ordinal) + "\0"));

    private ToolCommand Flatpak(IReadOnlyList<string> options, IReadOnlyList<string> arguments) => new(
        Program ?? "flatpak",
        [
            "run", "--die-with-parent", $"--branch={Branch}", "--unshare=network", "--nosocket=pulseaudio", .. (_drawn ? [] : Displays).Select(d => $"--nosocket={d}"),
            .. Opened.Select(o => $"--nofilesystem=xdg-{o}"),
            $"--filesystem={folder}", $"--cwd={folder}", $"--env=WINEPREFIX={Prefix}", "--env=WINEDEBUG=-all", "--env=WINEDLLOVERRIDES=mshtml=;winemenubuilder.exe=d",
            @"--env=windir=C:\windows", .. options, App, .. arguments,
        ],
        folder)
    {
        // the display gives programs data folders of their own, where the user's Flatpaks are not
        Environment = new Dictionary<string, string?> { ["FLATPAK_USER_DIR"] = UserInstallation },
    };

    // Wine links the user's documents, pictures and so on into it, and what a program writes there would land among theirs
    private void Unlink()
    {
        foreach (var user in Directory.EnumerateDirectories(Path.Combine(Prefix, "drive_c", "users")))
        {
            foreach (var link in new DirectoryInfo(user).EnumerateFileSystemInfos().Where(f => f.LinkTarget is not null).ToList())
            {
                link.Delete();
                Directory.CreateDirectory(link.FullName);
            }
        }
    }
}
