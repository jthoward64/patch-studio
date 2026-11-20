// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Fis.ComplexSorter;

/// <summary>Names as Complex Sorter compares them.</summary>
internal static class CsNames
{
    /// <summary>A plugin's file name without its extension, as <c>getBaseESPName</c> gives it.</summary>
    public static string Base(string file)
    {
        var name = file.Trim();
        return name.EndsWith(".esp", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".esm", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".esl", StringComparison.OrdinalIgnoreCase)
            ? name[..^4]
            : name;
    }

    /// <summary>The tag set a name stands for: <c>FIS</c> is <c>FIS2</c> and <c>FallUI</c> is <c>FIS1</c>.</summary>
    public static string TagSet(string name) => name switch
    {
        _ when name.Equals("FIS", StringComparison.OrdinalIgnoreCase) => "FIS2",
        _ when name.Equals("FallUI", StringComparison.OrdinalIgnoreCase) => "FIS1",
        _ => name,
    };

    /// <summary>The rest of a section name after its priority: an item sorter task, if any, then <c>prefilter:</c>, if any, then the type.</summary>
    /// <returns>Null for another task's section.</returns>
    public static (bool Prefilter, string Type)? Typed(List<string> parts)
    {
        if (parts is [var task, ..] && task.StartsWith("Task=", StringComparison.OrdinalIgnoreCase))
        {
            if (!task[5..].Equals("ItemSorterTags", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            parts = parts[1..];
        }
        return parts switch
        {
            ["prefilter", var type] => (true, type.ToUpperInvariant()),
            [var type] => (false, type.ToUpperInvariant()),
            _ => null,
        };
    }
}
