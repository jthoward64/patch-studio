// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers.Amethyst.Routing;

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>What Amethyst deploys from a profile's mod and overwrite folders.</summary>
internal sealed class AmethystRules(AmethystProfileState state, AmethystRouting routing, AmethystBlacklist blacklist) : IModManagerRules
{
    public IDataPathMap OverwriteMap { get; } = new AmethystModMap(AmethystModFiles.None, routing, blacklist);

    public (DataLayer Game, DataLayer? Written) GameLayers(string gameDirectory) => AmethystDeployment.Layers(gameDirectory);

    public bool IgnoresFolder(string folderName) => false;

    public DataLayer ModLayer(string modName, string modRoot)
    {
        var ini = MetaIni.Load(modRoot);
        var metadata = MetaIni.Read(modName, ini);
        var files = state.Files.GetValueOrDefault(modName) ?? AmethystModFiles.None;
        return new DataLayer(
            DataLayerKind.Mod,
            modRoot,
            metadata with { NexusId = metadata.NexusId ?? (state.NexusIds.TryGetValue(modName, out var id) ? id : null) },
            InGameRoot(ini) ? new AmethystRootMap(files, blacklist) : new AmethystModMap(files, routing, blacklist));
    }

    /// <remarks>Mods in the game root go last, over overwrite too (<c>Utils/deployment/pipeline.py</c>, <c>deploy_root_flagged_mods</c>).</remarks>
    public IEnumerable<DataLayer> Deployed(IReadOnlyList<DataLayer> mods, DataLayer overwrite) =>
        [.. mods.Where(m => m.Map is not AmethystRootMap), overwrite, .. mods.Where(m => m.Map is AmethystRootMap)];

    // Nexus/nexus_meta.py read_meta
    private static bool InGameRoot(QtIni? ini) => ini?.Get("General/rootFolder")?.ToUpperInvariant() is "TRUE" or "1" or "YES";
}
