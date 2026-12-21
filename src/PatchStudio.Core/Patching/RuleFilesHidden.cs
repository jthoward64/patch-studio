// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Patching;

/// <summary>The modlist without the files installed where frameworks read rule files, as a project reading only plugins sees it.</summary>
/// <param name="modlist">The modlist.</param>
/// <param name="places">Where each framework reads rule files.</param>
internal sealed class RuleFilesHidden(IModlistContext modlist, IReadOnlyCollection<RuleFilePlaces> places) : ForwardedModlist(modlist)
{
    public override bool FileExists(string path) => !Hidden(path) && Inner.FileExists(path);

    public override bool IsLoose(string path) => !Hidden(path) && Inner.IsLoose(path);

    public override Stream? OpenFile(string path) => Hidden(path) ? null : Inner.OpenFile(path);

    public override string? ModOf(string path) => Hidden(path) ? null : Inner.ModOf(path);

    public override uint? Checksum(string path) => Hidden(path) ? null : Inner.Checksum(path);

    public override InstalledFile? Installed(string path) => Hidden(path) ? null : Inner.Installed(path);

    public override IEnumerable<string> FilesUnder(string folder, bool nested = true) => Inner.FilesUnder(folder, nested).Where(p => !Hidden(p));

    /// <summary>Whether the file sits where a framework reads rule files: under one of its roots, or where its name alone places it.</summary>
    public bool Hidden(string path) => places.Any(p => RuleFileSpots.Holds(p, path));
}
