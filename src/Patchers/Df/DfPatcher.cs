// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Df;

/// <summary>Description Framework: descriptions for any form from <c>_DESC.ini</c> files, which item cards show.</summary>
public sealed class DfPatcher() : GamePatcher(DfFramework.Identity, GameCategory.Skyrim)
{
    public override RuleFilePlaces? RuleFilePlaces => DfRules.Places;

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        modlist.FileExists($"SKSE/Plugins/{DfFramework.Dll}")
            ? PatcherOpening.Opened(new PatcherSession([], writers: [new DfWriter(modlist)], runtimeLayers: () => [new DfRuntimeLayer(modlist, DfRules.Read(modlist))]))
            : Openings.Needs(Manifest.Name);
}
