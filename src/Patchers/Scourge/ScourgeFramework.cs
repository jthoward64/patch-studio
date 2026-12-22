// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Scourge;

/// <summary>SCOURGE, which rolls each Fallout 4 NPC's stats from ranges its YAML filters pick, as its patcher and runtime layer name it.</summary>
internal static class ScourgeFramework
{
    public const string Dll = "GLXRM_SCOURGE.dll";

    /// <summary>The folder of its filter files, relative to the data folder (YamlParser.h GetFiles).</summary>
    public const string Folder = "SCOURGE";

    public static readonly ModKey Plugin = ModKey.FromFileName("SCOURGE.esp");

    /// <summary>The keyword that leaves an actor's stats alone (Utils::IsValidNPC).</summary>
    public static readonly FormKey ExcludeAll = new(Plugin, 0x100);

    public static FrameworkIdentity Identity { get; } = new("scourge", "SCOURGE");
}
