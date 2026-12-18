// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>PatchStudio's importers of files: rule files, a folder of them, a patcher's importer. Their layers are taken in once and not run again.</summary>
public sealed class ImportGenerator : IGenerator
{
    private const string Prefix = "import:";

    public static ImportGenerator Instance { get; } = new();

    /// <summary>Installed rule files taken in.</summary>
    public static string Rules { get; } = Of("rules");

    /// <summary>Rule files taken in from a folder.</summary>
    public static string Folder { get; } = Of("folder");

    public GeneratorKind Kind => GeneratorKind.Import;

    public bool Reruns => false;

    /// <summary>The generator an import from the source is named by, such as a patcher's ID.</summary>
    public static string Of(string source) => Prefix + source;

    /// <summary>Whether an importer made runs named so.</summary>
    public static bool Makes(string generator) => generator.StartsWith(Prefix, StringComparison.Ordinal);

    public string? Version(LayerRun run) => LayerRun.ImporterVersion;

    /// <summary>The installed files an import of installed rule files took in that the modlist still has; none for files taken from elsewhere.</summary>
    public IReadOnlyList<Superseded> StillActive(LayerRun run, IModlistContext read, GameData data, IReadOnlyList<LayerRun> runs)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(read);
        return run.Generator == Rules
            ? [.. run.Inputs.Files.Keys.Where(read.FileExists).Select(f => new Superseded(SupersededKind.File, f, SupersededReason.Imported))]
            : [];
    }
}
