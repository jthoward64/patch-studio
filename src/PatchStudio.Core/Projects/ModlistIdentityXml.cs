// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using Mutagen.Bethesda;
using static PatchStudio.Core.Projects.ProjectXmlNames;

namespace PatchStudio.Core.Projects;

internal static class ModlistIdentityXml
{
    public static XElement ToXml(ModlistIdentity identity) => new(
        Name("modlist"),
        new XAttribute("release", identity.Release),
        new XAttribute("manager", identity.Manager),
        identity.Profile is { } profile ? new XAttribute("profile", profile) : null,
        identity.Instance is { } instance ? new XAttribute("instance", instance) : null,
        new XAttribute("name", identity.DisplayName));

    /// <returns>Null when it names a game or manager this version does not know.</returns>
    public static ModlistIdentity? FromXml(XElement element) =>
        Enum.TryParse<GameRelease>((string?)element.Attribute("release"), out var release)
        && Enum.TryParse<ModlistManager>((string?)element.Attribute("manager"), out var manager)
        && (string?)element.Attribute("name") is { } name
            ? new ModlistIdentity(release, manager, (string?)element.Attribute("profile"), (string?)element.Attribute("instance"), name)
            : null;
}
