// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Modlists.ModManagers.Mo2;
using PatchStudio.Core.Modlists.Sources;

namespace PatchStudio.Core.Modlists.Discovery;

internal static class Mo2Discovery
{
    /// <param name="localAppData">Folders that may hold MO2's global instances, in <c>ModOrganizer/&lt;instance&gt;</c>.</param>
    public static IEnumerable<Modlist> Find(IEnumerable<string> localAppData) =>
        from root in localAppData
        let instances = Path.Combine(root, "ModOrganizer")
        where Directory.Exists(instances)
        from directory in Directory.EnumerateDirectories(instances)
        let ini = Path.Combine(directory, "ModOrganizer.ini")
        where File.Exists(ini)
        let instance = Untrusted.Try(() => Mo2Instance.Load(ini))
        where instance is not null
        from profile in ProfileFolders.In(instance.ProfilesDirectory)
        select Modlist.Discovered($"{Path.GetFileName(directory)} / {profile}", new Mo2Profile(ini, profile));
}
