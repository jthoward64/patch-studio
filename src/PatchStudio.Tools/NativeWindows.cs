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
    public void Prepare(ProgramWindows windows, HiddenDisplay? display = null, CancellationToken cancel = default)
    {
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
    public ToolCommand Command(string program, IReadOnlyList<string> arguments, params IReadOnlyList<string> folders) => new(program, arguments, folder)
    {
        Environment = new Dictionary<string, string?> { ["USERPROFILE"] = Profile, ["LOCALAPPDATA"] = LocalAppData, ["APPDATA"] = Roaming },
    };

    private string Followed(string name, string usual)
    {
        using var shell = Registry.CurrentUser.OpenSubKey(ShellFolders);
        var named = shell?.GetValue(name, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
        return KnownFolders.Following(named, Profile, usual)
            ?? throw new ToolFailedException($"{usual} is moved to {Environment.ExpandEnvironmentVariables(named!)}, out of the user folder, so programs would use the user's own");
    }
}
