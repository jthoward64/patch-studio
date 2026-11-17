// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.RobCo;

/// <summary>RobCo Patcher: changes records at runtime from INI files under <c>F4SE/Plugins/RobCo_Patcher</c>.</summary>
public sealed class RobCoPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("robco", "RobCo Patcher", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist) =>
        modlist.Release.ToCategory() == GameCategory.Fallout4
            ? new PatcherSession([], writers: [new RobCoWriter(modlist)], runtimeLayers: [new RobCoRuntimeLayer(RobCoConfig.Read(modlist, RobCoType.All))])
            : null;
}
