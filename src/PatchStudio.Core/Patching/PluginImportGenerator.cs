// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Patching;

/// <summary>A plugin's changes taken in once; the plugin applies them again while the load order has it active.</summary>
public sealed class PluginImportGenerator : IGenerator
{
    public static PluginImportGenerator Instance { get; } = new();

    public static string Id { get; } = ImportGenerator.Of("plugin");

    public GeneratorKind Kind => GeneratorKind.Import;

    public bool Reruns => false;

    public string? Version(LayerRun run) => LayerRun.ImporterVersion;

    public IReadOnlyList<Superseded> StillActive(LayerRun run, IModlistContext read, GameData data, IReadOnlyList<LayerRun> runs)
    {
        ArgumentNullException.ThrowIfNull(run);
        ArgumentNullException.ThrowIfNull(read);
        return
        [
            .. run.Inputs.Files.Keys.Where(f => read.IsActive(ModKey.FromFileName(f)))
                .Select(f => new Superseded(SupersededKind.Plugin, f, SupersededReason.Imported)),
        ];
    }
}
