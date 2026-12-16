// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Kid;

/// <summary>Keyword Item Distributor: adds keywords at runtime from <c>_KID.ini</c> files.</summary>
public sealed class KidPatcher() : GamePatcher(KidFramework.Identity, GameCategory.Skyrim)
{
    public override RuleFilePlaces? RuleFilePlaces => RootConfigs.Places(KidRules.Tag);

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        PatcherOpening.Opened(new PatcherSession([], writers: [new KidWriter(modlist)], runtimeLayers: () => [new KidRuntimeLayer(modlist, KidRules.Read(modlist))]));
}
