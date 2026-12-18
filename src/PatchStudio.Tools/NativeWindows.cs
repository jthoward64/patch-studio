// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.Versioning;
using Microsoft.Win32;

namespace PatchStudio.Tools;

/// <summary>This Windows, whose programs are given a user folder of their own, so their settings and the game's are not the user's.</summary>
/// <param name="folder">The folder that holds that user folder between runs.</param>
[SupportedOSPlatform("windows")]
public sealed class NativeWindows(string folder) : IWindowsHost
{
    private const string ShellFolders = @"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders";

    // what the helper is told to run programs on when their windows are not drawn
    private readonly string _desktop = $"PatchStudio-{Guid.NewGuid():N}";

    private bool _hidden;

    private string Profile => Path.Combine(folder, "user");

    /// <inheritdoc/>
    public bool Installed => true;

    /// <inheritdoc/>
    public string LocalAppData => Followed("Local AppData", @"AppData\Local");

    /// <inheritdoc/>
    /// <exception cref="ToolFailedException">The user's Documents are moved out of their user folder, where programs would still find them.</exception>
    public string Documents => Followed("Personal", "Documents");

    private string Roaming => Followed("AppData", @"AppData\Roaming");

    /// <inheritdoc/>
    public string PathOf(string path) => path;

    /// <inheritdoc/>
    /// <remarks>Programs whose windows are not drawn, or that were to run on a hidden display, run on a desktop nobody sees.</remarks>
    public void Prepare(ProgramWindows windows, HiddenDisplay? display = null, CancellationToken cancel = default)
    {
        _hidden = windows == ProgramWindows.Undrawn || display is not null;
        foreach (var made in (string[])[LocalAppData, Roaming, Path.Combine(Profile, "Documents")])
        {
            Directory.CreateDirectory(made);
        }
    }

    /// <inheritdoc/>
    /// <remarks>The registry is the user's, and programs are told the game's folder in their arguments.</remarks>
    public void TellGame(string game, string folder, CancellationToken cancel = default)
    {
    }

    /// <inheritdoc/>
    public ToolCommand Command(string program, IReadOnlyList<string> arguments, params IReadOnlyList<string> folders)
    {
        ArgumentNullException.ThrowIfNull(program);
        var helped = !_hidden || Path.GetFileName(program) == WindowedProgram.Helper;
        return new(helped ? program : Path.Combine(AppContext.BaseDirectory, WindowedProgram.Helper), helped ? arguments : ["--run", program, .. arguments], folder)
        {
            Environment = new Dictionary<string, string?>
            {
                ["USERPROFILE"] = Profile,
                ["LOCALAPPDATA"] = LocalAppData,
                ["APPDATA"] = Roaming,
                ["PATCHSTUDIO_DESKTOP"] = _hidden ? _desktop : null,
            },
        };
    }

    private string Followed(string name, string usual)
    {
        using var shell = Registry.CurrentUser.OpenSubKey(ShellFolders);
        var named = shell?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
        return KnownFolders.Following(named, Profile, usual)
            ?? throw new ToolFailedException($"{usual} is moved to {Environment.ExpandEnvironmentVariables(named!)}, out of the user folder, so programs would use the user's own");
    }
}
