// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.Kit;

/// <summary>Which of many needles a text holds, found in one pass over the text (Aho-Corasick).</summary>
/// <typeparam name="T">What each needle stands for.</typeparam>
public sealed class SubstringIndex<T>
{
    private readonly List<Dictionary<char, int>> _next = [[]];
    private readonly List<int> _fail = [0];
    private readonly List<List<T>> _found = [[]];

    /// <param name="entries">Each needle, non-empty and compared exactly, with what it stands for.</param>
    public SubstringIndex(IEnumerable<(string Needle, T Value)> entries)
    {
        foreach (var (needle, value) in entries)
        {
            var state = 0;
            foreach (var c in needle)
            {
                if (!_next[state].TryGetValue(c, out var next))
                {
                    next = _next.Count;
                    _next[state][c] = next;
                    _next.Add([]);
                    _fail.Add(0);
                    _found.Add([]);
                }
                state = next;
            }
            _found[state].Add(value);
        }
        // breadth first, each state's fallback is the longest proper suffix that is also a prefix; a state finds what its fallback finds
        var queue = new Queue<int>(_next[0].Values);
        while (queue.TryDequeue(out var state))
        {
            foreach (var (c, next) in _next[state])
            {
                var fallback = _fail[state];
                while (fallback != 0 && !_next[fallback].ContainsKey(c))
                {
                    fallback = _fail[fallback];
                }
                _fail[next] = _next[fallback].TryGetValue(c, out var target) && target != next ? target : 0;
                _found[next].AddRange(_found[_fail[next]]);
                queue.Enqueue(next);
            }
        }
    }

    /// <summary>Adds what every needle the text holds stands for.</summary>
    public void Find(string text, ICollection<T> into)
    {
        var state = 0;
        foreach (var c in text)
        {
            while (state != 0 && !_next[state].ContainsKey(c))
            {
                state = _fail[state];
            }
            state = _next[state].GetValueOrDefault(c);
            foreach (var value in _found[state])
            {
                into.Add(value);
            }
        }
    }
}
