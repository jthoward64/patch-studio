// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;
using PatchStudio.Core.Documents;

namespace PatchStudio.Core.Settings;

/// <summary>A file of the user's settings, which never stops the app: missing or unreadable, it holds the defaults.</summary>
public sealed class SettingsFile
{
    private readonly bool _fromNewerVersion;
    private bool _moved;

    private SettingsFile(string path, XElement? root, bool fromNewerVersion) =>
        (Path, Root, _fromNewerVersion) = (path, root, fromNewerVersion);

    // the defaults
    private SettingsFile(string path)
        : this(path, null, fromNewerVersion: false) => Unread = File.Exists(path) ? new UnreadSettings(path, Free(path)) : null;

    public string Path { get; }

    /// <summary>The settings as read, or null for the defaults.</summary>
    /// <remarks>Read as written, without validation, when a newer version wrote the file.</remarks>
    public XElement? Root { get; }

    /// <summary>The file, when it is there but could not be read; null otherwise.</summary>
    public UnreadSettings? Unread { get; }

    public static SettingsFile Load(string path, XmlFormat format)
    {
        try
        {
            return format.Load(path).TryGet(out var loaded, out _)
                ? new SettingsFile(path, loaded.Root, loaded.FromNewerVersion)
                : new SettingsFile(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return new SettingsFile(path);
        }
    }

    /// <summary>Writes the settings, unless a newer version wrote the file, whose settings it keeps; one that could not be read is renamed first.</summary>
    public void Save(XElement content)
    {
        if (_fromNewerVersion)
        {
            return;
        }
        if (Unread is { } unread && !_moved)
        {
            if (File.Exists(Path))
            {
                File.Move(Path, unread.KeptAs);
            }
            _moved = true;
        }
        XmlFormat.Save(Path, content);
    }

    private static string Free(string path) =>
        Enumerable.Range(1, int.MaxValue).Select(i => i == 1 ? $"{path}.bad" : $"{path}.bad{i}").First(p => !System.IO.Path.Exists(p));
}
