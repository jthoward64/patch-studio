// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;

namespace PatchStudio.VoiceSynth;

/// <summary>An installed xVASynth.</summary>
/// <param name="Path">Its <c>.exe</c>.</param>
public sealed record SynthProgram(string Path)
{
    public const string FileName = "xVASynth.exe";

    /// <summary>Its folder.</summary>
    public string Folder => System.IO.Path.GetDirectoryName(Path)!;

    /// <summary>Whether the part that speaks is beside it.</summary>
    public bool IsWhole => File.Exists(Server);

    /// <summary>The part that speaks, without its window.</summary>
    internal string Server => System.IO.Path.Combine(Resources, "cpython_cpu", "server.exe");

    private string Resources => System.IO.Path.Combine(Folder, "resources", "app");

    /// <summary>The folder a game's voices go in.</summary>
    public string VoicesFolder(GameRelease release) => System.IO.Path.Combine(Resources, "models", release.ToCategory() == GameCategory.Fallout4 ? "fallout4" : "skyrim");

    /// <summary>The voices installed for a game, by name.</summary>
    /// <remarks>Reads a file for each.</remarks>
    public IReadOnlyList<SynthVoice> Voices(GameRelease release) => SynthVoice.In(VoicesFolder(release));
}
