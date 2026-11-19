// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;

namespace PatchStudio.Core.Settings;

/// <summary>A file of the user's settings, which never stops the app: missing or unreadable, it holds the defaults.</summary>
public sealed class SettingsFile
{
    private readonly XmlFormat _format;
    private readonly bool _fromNewerVersion;

    private SettingsFile(string path, XmlFormat format, XElement? root, bool fromNewerVersion) =>
        (Path, _format, Root, _fromNewerVersion) = (path, format, root, fromNewerVersion);

    public string Path { get; }

    /// <summary>The settings as read, or null for the defaults.</summary>
    /// <remarks>Read as written, without validation, when a newer version wrote the file.</remarks>
    public XElement? Root { get; }

    public static SettingsFile Load(string path, XmlFormat format)
    {
        try
        {
            return format.Load(path).TryGet(out var loaded, out _)
                ? new SettingsFile(path, format, loaded.Root, loaded.FromNewerVersion)
                : new SettingsFile(path, format, null, fromNewerVersion: false);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new SettingsFile(path, format, null, fromNewerVersion: false);
        }
    }

    /// <summary>Writes the settings, unless a newer version wrote the file, whose settings it keeps.</summary>
    public void Save(XElement content)
    {
        if (!_fromNewerVersion)
        {
            _format.Save(Path, content);
        }
    }
}
