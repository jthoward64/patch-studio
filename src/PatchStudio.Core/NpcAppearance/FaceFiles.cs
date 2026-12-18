// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.NpcAppearance;

internal static class FaceFiles
{
    /// <summary>The mod's copy of a file, loose or in one of its archives, whether the mod is enabled or not; null when it has none.</summary>
    public static GameFile? Of(GameData data, string path, string mod) =>
        data.Providers(path).Concat(DisabledMods.Of(data).Providers(path)).LastOrDefault(f => string.Equals(f.Installed.Layer.Name, mod, StringComparison.OrdinalIgnoreCase));

    /// <summary>Writes each file under its data path into a folder laid out like the data folder.</summary>
    public static void Write(GameData data, IReadOnlyDictionary<string, GameFile> files, string folder, CancellationToken cancel) =>
        Parallel.ForEach(files, new ParallelOptions { CancellationToken = cancel, MaxDegreeOfParallelism = 8 }, file =>
        {
            var target = Path.Combine(folder, file.Key);
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            using var from = data.OpenRead(file.Value);
            using var to = File.Create(target);
            from.CopyTo(to);
        });
}
