// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace PatchStudio.Patchers.Kit;

/// <summary>Regexes built at runtime, each built once.</summary>
public static class Patterns
{
    private static readonly ConcurrentDictionary<(string Pattern, RegexOptions Options), Regex> Built = [];

    public static Regex Of(string pattern, RegexOptions options) =>
        Built.GetOrAdd((pattern, options), p => new Regex(p.Pattern, p.Options));
}
