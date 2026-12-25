// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;

namespace PatchStudio.Patchers.Kit;

/// <summary>Finds what the first of many names holding a text belongs to.</summary>
/// <param name="named">What each name belongs to, by lowercase name, in the order they are tried.</param>
public sealed class FirstHolding<T>(IReadOnlyList<(string Name, T Of)> named)
    where T : class
{
    // the names joined by newlines, which no text searched for holds, and where each starts
    private readonly string _joined = string.Join('\n', named.Select(n => n.Name));
    private readonly int[] _starts = Starts(named);
    private readonly ConcurrentDictionary<string, T?> _found = new(StringComparer.Ordinal);

    /// <summary>What the first name holding the lowercase text belongs to; null when none does.</summary>
    public T? Of(string text) => _found.GetOrAdd(text, t =>
    {
        if (t.Length == 0 || t.Contains('\n', StringComparison.Ordinal) || _joined.IndexOf(t, StringComparison.Ordinal) is not (var at and >= 0))
        {
            return t.Length == 0 && named.Count > 0 ? named[0].Of : null;
        }
        var index = Array.BinarySearch(_starts, at);
        return named[index >= 0 ? index : ~index - 1].Of;
    });

    private static int[] Starts(IReadOnlyList<(string Name, T Of)> named)
    {
        var starts = new int[named.Count];
        for (var i = 1; i < starts.Length; i++)
        {
            starts[i] = starts[i - 1] + named[i - 1].Name.Length + 1;
        }
        return starts;
    }
}
