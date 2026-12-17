// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Patching;

/// <summary>The names of Synthesis patchers' runs.</summary>
public static class SynthesisGenerator
{
    private const string Prefix = "synthesis:";

    /// <summary>The generator a patcher's runs are named by.</summary>
    /// <param name="source">Its repository or folder.</param>
    /// <param name="project">Its project file, relative to the source.</param>
    public static string Of(string? source, string project) => $"{Prefix}{source}|{project}";

    /// <summary>Whether a Synthesis patcher made runs named so.</summary>
    public static bool Makes(string generator) => generator.StartsWith(Prefix, StringComparison.Ordinal);
}
