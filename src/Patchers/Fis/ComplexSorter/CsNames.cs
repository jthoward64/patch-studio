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

    /// <summary>The task of item sorting, which tags items; a plugin or section that names no task has it.</summary>
    public const string ItemSorterTags = "ItemSorterTags";

    /// <summary>The rest of a section name after its priority: a task, if any, then <c>prefilter:</c>, if any, then the type.</summary>
    /// <returns>The task null when the section names none.</returns>
    public static (string? Task, bool Prefilter, string Type)? Typed(List<string> parts)
    {
        string? task = null;
        if (parts is [var named, ..] && named.StartsWith("Task=", StringComparison.OrdinalIgnoreCase))
        {
            task = named[5..];
            parts = parts[1..];
        }
        return parts switch
        {
            ["prefilter", var type] => (task, true, type.ToUpperInvariant()),
            [var type] => (task, false, type.ToUpperInvariant()),
            _ => null,
        };
    }

    /// <summary>Text split at a delimiter as Delphi's <c>DelimitedText</c> splits it with a strict delimiter: an item in double quotes keeps the delimiter, loses the quotes and reads doubled quotes as one.</summary>
    public static List<string> Split(string text, char delimiter)
    {
        var items = new List<string>();
        var i = 0;
        while (i < text.Length)
        {
            if (text[i] == '"')
            {
                var item = new System.Text.StringBuilder();
                i++;
                while (i < text.Length && (text[i] != '"' || (i + 1 < text.Length && text[i + 1] == '"')))
                {
                    item.Append(text[i]);
                    i += text[i] == '"' ? 2 : 1;
                }
                items.Add(item.ToString());
                i++;
                while (i < text.Length && text[i] != delimiter)
                {
                    i++;
                }
            }
            else
            {
                var end = text.IndexOf(delimiter, i, StringComparison.Ordinal);
                end = end < 0 ? text.Length : end;
                items.Add(text[i..end]);
                i = end;
            }
            if (i < text.Length && text[i] == delimiter)
            {
                i++;
                if (i == text.Length)
                {
                    items.Add("");
                }
            }
        }
        return items;
    }
}
