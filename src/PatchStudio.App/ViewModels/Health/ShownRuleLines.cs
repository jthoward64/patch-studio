// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Health;

/// <summary>The text of the installed rules' lines findings are about, each read once for a modlist; not for several threads.</summary>
internal sealed class ShownRuleLines(IModlistContext modlist)
{
    private readonly Dictionary<RuleSource, string> _lines = [];

    public IModlistContext Modlist => modlist;

    /// <summary>The lines asked for, among others, each trimmed; empty when it cannot be read or is a whole file. Reads files, so not for the UI thread.</summary>
    public IReadOnlyDictionary<RuleSource, string> Of(IEnumerable<RuleSource> sources)
    {
        var files = new RuleLines(modlist);
        foreach (var source in sources.Where(s => !_lines.ContainsKey(s)))
        {
            _lines[source] = files.Of(source);
        }
        return _lines;
    }
}
