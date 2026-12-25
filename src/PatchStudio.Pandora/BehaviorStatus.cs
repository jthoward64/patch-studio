// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Tools;

namespace PatchStudio.Pandora;

/// <summary>How a Pandora layer's files in the exported mod stand.</summary>
/// <param name="Built">What the mod has of its run; null for nothing.</param>
/// <param name="Changed">Whether another run would read other patches or animations, or apply them otherwise.</param>
public sealed record BehaviorStatus(WholeBuild? Built, bool Changed)
{
    /// <summary>The setting of a run that keeps what it read.</summary>
    internal const string Read = "read";

    /// <param name="session">The project.</param>
    /// <param name="layer">A Pandora layer of it.</param>
    public static BehaviorStatus Of(ProjectSession session, RulesLayer layer)
    {
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(layer);
        if (WholeBuild.Of(session, layer) is not { } built)
        {
            return new(null, false);
        }
        var known = BehaviorInputs.Of(session.Records.Data);
        var applied = BehaviorPatches.Applied(known.Patches, layer.Settings as BehaviorPatching ?? BehaviorPatching.Default);
        return new(built, (layer.Run!.Settings.GetValueOrDefault(Read) as string) != BehaviorInputs.Print(known, applied, session.FilesBelow(layer.Id)));
    }
}
