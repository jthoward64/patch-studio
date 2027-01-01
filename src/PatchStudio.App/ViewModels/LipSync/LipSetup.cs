// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.LipSync;
using PatchStudio.Tools;

namespace PatchStudio.ViewModels.LipSync;

/// <summary>What LipGenerator layers run with; for tests to give their own.</summary>
internal sealed record LipSetup
{
    private const string CreationKit = "CreationKit.exe";

    /// <summary>The LipGenerator the user chose; null for one found with the game.</summary>
    public Func<string?> Chosen { get; init; } = () => null;

    /// <summary>Keeps the one the user chooses.</summary>
    public Action<string> Keep { get; init; } = _ => { };

    /// <summary>Where it runs.</summary>
    public string Cache { get; init; } = Path.Combine(Core.Caching.CacheFolder.Root, "lipgenerator");

    /// <summary>What runs Windows programs, keeping its files in the folder it is given.</summary>
    public Func<string, IWindowsHost> Host { get; init; } = WindowsHosts.For;

    /// <summary>The one the user chose, else the one in the game's folder or in that of a Creation Kit the mod manager runs, with what it needs beside it.</summary>
    public LipProgram? Find(DataSource source) =>
        source.Executables.Where(e => Path.GetFileName(e).Equals(CreationKit, StringComparison.OrdinalIgnoreCase)).Select(e => Path.GetDirectoryName(e)!).Prepend(source.GameDirectory)
            .Select(f => Path.GetFullPath(LipProgram.InGame, f)).Prepend(Chosen())
            .OfType<string>().Where(File.Exists).Select(p => new LipProgram(p)).FirstOrDefault(p => p.IsWhole);
}
