// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>Spell Perk Item Distributor: distributes to NPCs at runtime from <c>_DISTR.ini</c> files.</summary>
public sealed class SpidPatcher() : GamePatcher(SpidFramework.Identity, GameCategory.Skyrim, GameCategory.Fallout4)
{
    public override RuleFilePlaces? RuleFilePlaces => RootConfigs.Places(SpidFiles.Tag);

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        var game = SpidGame.For(modlist.Release.ToCategory());
        return PatcherOpening.Opened(new PatcherSession([], writers: [new SpidWriter(modlist, game)], runtimeLayers: () => [new SpidRuntimeLayer(SpidConfig.Read(modlist, game), modlist)]));
    }
}
