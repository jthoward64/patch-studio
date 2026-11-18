// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Installed rules' lines as written, each file read once.</summary>
internal sealed class RuleLines(IModlistContext modlist)
{
    private readonly Dictionary<string, string[]> _files = [];

    /// <returns>The line, trimmed; empty when the file or line cannot be read.</returns>
    public string Of(RuleSource source)
    {
        if (!_files.TryGetValue(source.Path, out var lines))
        {
            _files[source.Path] = lines = Read(source.Path);
        }
        return source.Line >= 1 && source.Line <= lines.Length ? lines[source.Line - 1].Trim() : "";
    }

    private string[] Read(string path)
    {
        using var stream = modlist.OpenFile(path);
        if (stream is null)
        {
            return [];
        }
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd().Split('\n');
    }
}
