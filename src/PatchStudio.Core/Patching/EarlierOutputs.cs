// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The mods holding a program's own earlier output, found by files only that output has.</summary>
/// <param name="program">Names the program, for keeping what is found per modlist.</param>
/// <param name="marks">Whether a file, by data path, is one only the output has.</param>
public sealed class EarlierOutputs(string program, Func<string, bool> marks)
{
    // what each program's marks found, per modlist's data, which does not change while it is open
    private static readonly ConditionalWeakTable<GameData, Dictionary<string, IReadOnlyList<Superseded>>> Found = [];

    /// <summary>The output by its files at these data paths, in any case.</summary>
    public static EarlierOutputs Named(string program, params string[] paths)
    {
        var named = paths.Select(DataPath.Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new EarlierOutputs(program, named.Contains);
    }

    /// <summary>Each mod, and overwrite, holding a marked file, as data paths reach it.</summary>
    public IReadOnlyList<Superseded> In(GameData data)
    {
        ArgumentNullException.ThrowIfNull(data);
        var found = Found.GetValue(data, _ => []);
        lock (found)
        {
            if (!found.TryGetValue(program, out var mods))
            {
                found[program] = mods =
                [
                    .. data.Loose.Holding(marks).Where(l => l.Kind != DataLayerKind.Game)
                        .Select(l => new Superseded(SupersededKind.Mod, l.Name, SupersededReason.EarlierOutput)),
                ];
            }
            return mods;
        }
    }
}
