// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Tng;

/// <summary>The New Gentleman, as its patcher, writer and runtime layer name it.</summary>
internal static class TngFramework
{
    public const string Plugin = "TheNewGentleman.esp";

    /// <summary>Its ini files: loose, directly in it, the name ending <c>TNG.ini</c> (Inis.h:31-32, Inis.cpp:413-424).</summary>
    public const string Folder = "SKSE/Plugins/TNG";

    public const string IniEnding = "TNG.ini";

    /// <summary>Its settings, where the status the player gives an armor in game is kept (Inis.h:30, Inis.cpp:40).</summary>
    public const string Settings = "SKSE/Plugins/TheNewGentleman5.ini";

    public static FrameworkIdentity Identity { get; } = new("tng", "The New Gentleman (TNG)");

    /// <summary>The keywords whose carrier TNG leaves as it is: its statuses, underwear and ignored (Core.cpp:1025-1043, Util.h:149-152).</summary>
    /// <param name="plugin">TNG's plugin.</param>
    public static IReadOnlyList<FormKey> Settled(ModKey plugin) => [.. ((uint[])[0xFFB, 0xFFC, 0xFFD, 0xFFE, 0xFFF, 0xFF3]).Select(id => new FormKey(plugin, id))];

    /// <summary>TNG's plugin, when active.</summary>
    public static ModKey? Active(IModlistContext modlist) => modlist.ActivePlugin(Plugin);

    /// <summary>The ini files TNG reads, in the order a listing gives them.</summary>
    public static IEnumerable<string> Inis(IModlistContext modlist) =>
        FolderWalk.BreadthFirst(modlist, Folder)
            .Where(p => p.Count(c => c == '/') == 3 && Named(Path.GetFileName(p)) && modlist.IsLoose(p));

    /// <summary>A file named as one of its inis goes directly in its folder.</summary>
    public static RuleFilePlaces Places { get; } = new([Folder], [], name => Named(name) ? $"{Folder}/{name}" : null);

    private static bool Named(string name) => name.EndsWith(IniEnding, StringComparison.Ordinal);
}
