// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Tools;

namespace PatchStudio.Tests.Support;

/// <summary>Runs shell scripts in the place of Windows programs.</summary>
public sealed class ShellHost(string folder) : IWindowsHost
{
    public bool Installed => true;

    public string LocalAppData => Path.Combine(folder, "local");

    public string Documents => Path.Combine(folder, "documents");

    public string PathOf(string path) => path;

    public void Prepare(ProgramWindows windows, HiddenDisplay? display = null, CancellationToken cancel = default)
    {
        var made = new ToolCommand(Sh.Program, ["-c", "mkdir -p \"$0\"", LocalAppData], folder);
        ToolProcess.Run(display is null ? made : display.On(made), cancel: cancel);
    }

    public void TellGame(string game, string folder, CancellationToken cancel = default) => File.WriteAllText(Path.Combine(LocalAppData, "game.txt"), $"{game}={folder}");

    // a script says itself what the helper would of its windows, and reads what is pressed
    public ToolCommand Command(string program, IReadOnlyList<string> arguments, params IReadOnlyList<string> folders) => Path.GetFileName(program) == "PatchStudio.Tools.Windows.exe"
        ? new(Sh.Program, arguments, folder) { Environment = new Dictionary<string, string?> { ["PRESSED"] = "1" } }
        : new(Sh.Program, [program.Replace('\\', '/'), .. arguments], folder);
}
