// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Scourge;

/// <summary>SCOURGE: the ranges Fallout 4 NPCs' stats are rolled from, by its YAML filters and Global sets.</summary>
public sealed class ScourgePatcher() : GamePatcher(ScourgeFramework.Identity, GameCategory.Fallout4)
{
    public override RuleFilePlaces? RuleFilePlaces { get; } = new([ScourgeFramework.Folder], [ScourgeFramework.Folder]);

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        modlist.FileExists($"F4SE/Plugins/{ScourgeFramework.Dll}")
            ? PatcherOpening.Opened(new PatcherSession([], runtimeLayers: () => [new ScourgeRuntimeLayer(modlist)]))
            : Openings.Needs(Manifest.Name);
}
