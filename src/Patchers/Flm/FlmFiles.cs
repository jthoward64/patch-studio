// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>The config files FLM reads, in its order (Manipulator.hpp:346-366, CLibUtil distribution.hpp:30-44).</summary>
internal static class FlmFiles
{
    /// <summary>What a config's name holds when it sits directly in the data folder.</summary>
    public const string Tag = "_FLM";

    private const string Folder = "FLM";

    /// <summary>Loose <c>.ini</c> files directly in the data folder whose name holds <c>_FLM</c>, in byte order; then every loose
    /// <c>.ini</c> directly in <c>FLM</c>, in the folder's listing order. Both compare the extension exactly.</summary>
    public static IEnumerable<string> List(IModlistContext modlist)
    {
        var root = RootConfigs.List(modlist, Tag);
        var folder = FolderWalk.BreadthFirst(modlist, Folder)
            .Where(p => p.Count(c => c == '/') == 1 && Ini(p) && modlist.IsLoose(p));
        return root.Concat(folder);
    }

    /// <summary>A file named for the tag goes directly in the data folder, any other <c>.ini</c> in <c>FLM</c>.</summary>
    public static RuleFilePlaces Places { get; } = new([Folder], [], name => RootConfigs.Named(name, Tag) ? name : Ini(name) ? $"{Folder}/{name}" : null);

    private static bool Ini(string path) => path.EndsWith(".ini", StringComparison.Ordinal);
}
