// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist without the files installed where frameworks read rule files, as a project reading only plugins sees it.</summary>
/// <param name="modlist">The modlist.</param>
/// <param name="places">Where each framework reads rule files; null until the patchers opened over this view say, which they do before any
/// reads a rule file, nothing hidden until then.</param>
internal sealed class RuleFilesHidden(IModlistContext modlist, Func<IReadOnlyList<RuleFilePlaces>?> places) : ForwardedModlist(modlist)
{
    private IReadOnlyList<RuleFilePlaces>? _places;

    public override bool FileExists(string path) => !Hidden(path) && Inner.FileExists(path);

    public override bool IsLoose(string path) => !Hidden(path) && Inner.IsLoose(path);

    public override Stream? OpenFile(string path) => Hidden(path) ? null : Inner.OpenFile(path);

    public override IEnumerable<string> FilesUnder(string folder, bool nested = true) => Inner.FilesUnder(folder, nested).Where(p => !Hidden(p));

    /// <summary>Whether the file sits where a framework reads rule files: under one of its roots, or where its name alone places it.</summary>
    public bool Hidden(string path)
    {
        var normalized = DataPath.Normalize(path);
        var name = normalized[(normalized.LastIndexOf('/', StringComparison.Ordinal) + 1)..];
        if ((_places ??= places()) is not { } known)
        {
            return false;
        }
        return known.Any(p =>
            p.Roots.Any(r => normalized.StartsWith(DataPath.Normalize(r) + "/", StringComparison.OrdinalIgnoreCase))
            || (p.ByName?.Invoke(name) is { } placed && string.Equals(DataPath.Normalize(placed), normalized, StringComparison.OrdinalIgnoreCase)));
    }
}
