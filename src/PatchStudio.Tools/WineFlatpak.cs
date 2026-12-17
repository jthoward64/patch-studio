// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>Wine's Flatpak with a Windows of its own, whose programs see one folder of this computer and no network.</summary>
/// <param name="folder">The folder they see, which holds that Windows between runs.</param>
public sealed class WineFlatpak(string folder) : IWindowsHost
{
    /// <summary>The Flatpak it needs.</summary>
    public const string App = "org.winehq.Wine";

    // folders of the user's it opens unless told not to
    private static readonly string[] Opened = ["documents", "desktop", "pictures", "music", "videos", "download"];

    private string Prefix => Path.Combine(folder, "wine");

    // there once the prefix is whole, naming the Wine that made it
    private string Made => Path.Combine(folder, "wine-made");

    /// <summary>The newest branch installed; null when there is none.</summary>
    private static string? Branch => ProgramPath.Find("flatpak") is null ? null : Installations
        .Select(i => Path.Combine(i, "app", App, "x86_64")).Where(Directory.Exists).SelectMany(Directory.EnumerateDirectories)
        .Where(b => Path.Exists(Path.Combine(b, "active"))).Select(b => Path.GetFileName(b)).Where(b => b.StartsWith("stable", StringComparison.Ordinal)).Max(StringComparer.Ordinal);

    private static string UserInstallation => Environment.GetEnvironmentVariable("FLATPAK_USER_DIR") is { Length: > 0 } named ? named
        : Path.Combine(Environment.GetEnvironmentVariable("XDG_DATA_HOME") is { Length: > 0 } data ? data : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "share"), "flatpak");

    private static string[] Installations => [UserInstallation, "/var/lib/flatpak"];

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
    public void Prepare(HiddenDisplay display, CancellationToken cancel = default)
    {
        ArgumentNullException.ThrowIfNull(display);
        var branch = Branch ?? throw new ToolFailedException($"{App} is not installed");
        if (!File.Exists(Made) || File.ReadAllText(Made) != branch)
        {
            File.Delete(Made);
            if (Directory.Exists(Prefix))
            {
                Directory.Delete(Prefix, recursive: true);
            }
            var (_, printed) = ToolProcess.Run(display.On(Command("wineboot", ["-i"])), cancel: cancel);
            if (!Directory.Exists(Path.Combine(Prefix, "drive_c", "users")))
            {
                throw new ToolFailedException("Wine did not start", printed);
            }
            Unlink();
            File.WriteAllText(Made, branch);
        }
        Unlink();
    }

    /// <inheritdoc/>
    /// <remarks>One of Wine's own goes by its name.</remarks>
    public ToolCommand Command(string program, IReadOnlyList<string> arguments) => new(
        ProgramPath.Find("flatpak") ?? "flatpak",
        [
            "run", "--die-with-parent", $"--branch={Branch}", "--unshare=network", "--nosocket=pulseaudio", .. Opened.Select(o => $"--nofilesystem=xdg-{o}"),
            $"--filesystem={folder}", $"--cwd={folder}", $"--env=WINEPREFIX={Prefix}", "--env=WINEDEBUG=-all", "--env=WINEDLLOVERRIDES=mshtml=;winemenubuilder.exe=d",
            @"--env=windir=C:\windows", App, program, .. arguments,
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
