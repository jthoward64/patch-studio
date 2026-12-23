// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;
using PatchStudio.Tools;
using PatchStudio.VoiceSynth;

namespace PatchStudio.ViewModels.VoiceSynth;

/// <summary>What xVASynth layers run with; for tests to give their own.</summary>
internal sealed record SynthSetup
{
    /// <summary>The xVASynth the user chose; null for one the mod manager runs.</summary>
    public Func<string?> Chosen { get; init; } = () => null;

    /// <summary>Keeps the one the user chooses.</summary>
    public Action<string> Keep { get; init; } = _ => { };

    /// <summary>Where it runs.</summary>
    public string Cache { get; init; } = Path.Combine(Core.Caching.CacheFolder.Root, "xvasynth");

    /// <summary>What runs Windows programs, keeping its files in the folder it is given.</summary>
    public Func<string, IWindowsHost> Host { get; init; } = WindowsHosts.For;

    /// <summary>The one the user chose, else one the mod manager runs, with what it needs beside it.</summary>
    public SynthProgram? Find(DataSource source) =>
        source.Executables.Where(e => Path.GetFileName(e).Equals(SynthProgram.FileName, StringComparison.OrdinalIgnoreCase)).Prepend(Chosen())
            .OfType<string>().Where(File.Exists).Select(p => new SynthProgram(p)).FirstOrDefault(p => p.IsWhole);
}
