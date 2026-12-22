// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Bos;

/// <summary>Base Object Swapper: swaps placed references' base objects and changes their transforms at runtime from <c>_SWAP.ini</c> files.</summary>
public sealed class BosPatcher() : GamePatcher(BosFramework.Identity, GameCategory.Skyrim, GameCategory.Fallout4)
{
    // 4.x reads its own folder, which a picked file's path may hold
    public override RuleFilePlaces? RuleFilePlaces => RootConfigs.Places(BosFiles.Tag) with { Roots = ["BaseObjectSwapper"] };

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        var version = BosVersion.Of(modlist);
        return PatcherOpening.Opened(new PatcherSession([], writers: [new BosWriter(version)], runtimeLayers: () => [new BosRuntimeLayer(BosConfig.Read(modlist, version), modlist, version)]));
    }
}
