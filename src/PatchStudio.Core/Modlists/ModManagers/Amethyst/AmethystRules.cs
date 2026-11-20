// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers.Amethyst.Routing;

namespace PatchStudio.Core.Modlists.ModManagers.Amethyst;

/// <summary>What Amethyst deploys from a profile's mod and overwrite folders.</summary>
internal sealed class AmethystRules(AmethystProfileState state, AmethystRouting routing) : IModManagerRules
{
    public IDataPathMap OverwriteMap { get; } = new AmethystModMap(AmethystModFiles.None, routing);

    public (DataLayer Game, DataLayer? Written) GameLayers(string gameDirectory) => AmethystDeployment.Layers(gameDirectory);

    public bool IgnoresFolder(string folderName) => false;

    public ModMetadata Metadata(string modName, string modRoot)
    {
        var metadata = MetaIni.Read(modName, modRoot);
        return metadata with
        {
            NexusId = metadata.NexusId ?? (state.NexusIds.TryGetValue(modName, out var id) ? id : null),
        };
    }

    public IDataPathMap ModMap(string modName) => new AmethystModMap(state.Files.GetValueOrDefault(modName) ?? AmethystModFiles.None, routing);
}
