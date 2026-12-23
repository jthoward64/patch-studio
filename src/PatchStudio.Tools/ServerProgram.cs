// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A Windows program that is asked over HTTP.</summary>
/// <param name="Program">Its path.</param>
/// <param name="Folder">The folder it runs in, which it reads and writes.</param>
/// <param name="Port">The port it listens on.</param>
public sealed record ServerProgram(string Program, string Folder, int Port)
{
    /// <summary>Environment variables it is given.</summary>
    public IReadOnlyDictionary<string, string> Environment { get; init; } = new Dictionary<string, string>();
}
