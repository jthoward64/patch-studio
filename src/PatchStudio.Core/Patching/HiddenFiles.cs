// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Modlists;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist without some of its data files, as frameworks see it once the project has taken those files' rules in.</summary>
/// <param name="modlist">The modlist.</param>
/// <param name="hidden">The files left out, as data folder paths.</param>
internal sealed class HiddenFiles(IModlistContext modlist, IEnumerable<string> hidden) : ForwardedModlist(modlist)
{
    private readonly HashSet<string> _hidden = hidden.Select(DataPath.Normalize).ToHashSet(StringComparer.OrdinalIgnoreCase);

    public override bool FileExists(string path) => !Hides(path) && Inner.FileExists(path);

    public override bool IsLoose(string path) => !Hides(path) && Inner.IsLoose(path);

    public override Stream? OpenFile(string path) => Hides(path) ? null : Inner.OpenFile(path);

    public override IEnumerable<string> FilesUnder(string folder) => Inner.FilesUnder(folder).Where(p => !Hides(p));

    private bool Hides(string path) => _hidden.Contains(DataPath.Normalize(path));
}
