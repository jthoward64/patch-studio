// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Dsd;

/// <summary>Dynamic String Distributor: names, descriptions and other texts from JSON files under <c>SKSE/Plugins/DynamicStringDistributor</c>.</summary>
public sealed class DsdPatcher() : GamePatcher(DsdFramework.Identity, GameCategory.Skyrim)
{
    public override RuleFilePlaces? RuleFilePlaces => DsdRules.Places;

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        modlist.FileExists($"SKSE/Plugins/{DsdFramework.Dll}")
            ? PatcherOpening.Opened(new PatcherSession([], writers: [new DsdWriter(modlist)], runtimeLayers: () => [new DsdRuntimeLayer(modlist, DsdRules.Read(modlist))]))
            : Openings.Needs(Manifest.Name);
}
