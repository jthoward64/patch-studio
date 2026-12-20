// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Core.Assets;
using PatchStudio.Core.Modlists.Reading;
using PatchStudio.Core.Patching;

namespace PatchStudio.Core.NpcAppearance;

public static class NpcHeads
{
    /// <summary>A face as one plugin gives an NPC, to draw: its FaceGen head from the mod that has it, and the body it is made for.</summary>
    /// <param name="session">The project.</param>
    /// <param name="face">The NPC whose face it is.</param>
    /// <param name="plugin">The plugin giving it, enabled or not.</param>
    /// <param name="faceGenMod">The mod whose FaceGen is drawn; null when no mod has any, which leaves it no head.</param>
    /// <returns>Null when the plugin has no such NPC.</returns>
    public static (ModelFile? Head, IReadOnlyList<ModelFile> Body)? Of(ProjectSession session, FormKey face, ModKey plugin, string? faceGenMod)
    {
        ArgumentNullException.ThrowIfNull(session);
        IMajorRecordGetter? version = null;
        PluginVersions.Each(new PluginReader(session.Records.Data), [(plugin, session.Records.Kind("Npc"), face)], (_, record) => version = record);
        return version is null ? null : (faceGenMod is null ? null : ModelAssets.Head(session, version, face, faceGenMod), ModelAssets.Body(session, version));
    }
}
