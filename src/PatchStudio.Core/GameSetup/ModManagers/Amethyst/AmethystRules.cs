// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.GameSetup.ModManagers.Amethyst.Routing;

namespace PatchStudio.Core.GameSetup.ModManagers.Amethyst;

/// <summary>What Amethyst deploys from a profile's mod and overwrite folders.</summary>
internal sealed class AmethystRules(AmethystProfileState state, AmethystRouting routing) : IModManagerRules
{
    public IDataPathMap OverwriteMap { get; } = new AmethystModMap(AmethystModFiles.None, routing);

    public bool IgnoresFolder(string folderName) => false;

    public ModMetadata Metadata(string modName, string modRoot)
    {
        var metadata = MetaIni.Read(modName, modRoot);
        return metadata with
        {
            NexusId = metadata.NexusId ?? (state.NexusIds.TryGetValue(modName, out var id) ? id : null),
            Notes = metadata.Notes ?? state.Notes.GetValueOrDefault(modName),
        };
    }

    public IDataPathMap ModMap(string modName) => new AmethystModMap(state.Files.GetValueOrDefault(modName) ?? AmethystModFiles.None, routing);
}
