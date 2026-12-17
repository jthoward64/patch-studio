// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>Where a Windows program runs.</summary>
public interface IWindowsHost
{
    /// <summary>Whether it is installed.</summary>
    bool Installed { get; }

    /// <summary>The <c>AppData/Local</c> its programs have, once <see cref="Prepare"/> made it.</summary>
    string LocalAppData { get; }

    /// <summary>The <c>Documents</c> its programs have, once <see cref="Prepare"/> made it.</summary>
    string Documents { get; }

    /// <summary>A path as its programs name it.</summary>
    string PathOf(string path);

    /// <summary>Makes it ready unless an earlier run did.</summary>
    /// <param name="windows">What becomes of its programs' windows.</param>
    /// <param name="display">The display its programs will be run on; null for the user's, or for none when they are not drawn.</param>
    /// <param name="cancel">Stops it.</param>
    /// <exception cref="ToolFailedException">It cannot be made ready.</exception>
    void Prepare(ProgramWindows windows, HiddenDisplay? display = null, CancellationToken cancel = default);

    /// <summary>How a program is started.</summary>
    /// <param name="program">Its path.</param>
    /// <param name="arguments">Its arguments.</param>
    ToolCommand Command(string program, IReadOnlyList<string> arguments);
}
