// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Tools;

/// <summary>A running <see cref="ServerProgram"/>; disposing stops it, which ends a <see cref="Post"/> under way.</summary>
public interface IWindowsServer : IDisposable
{
    /// <summary>Posts to it, one at a time.</summary>
    /// <param name="path">The path, from its slash.</param>
    /// <param name="body">What is posted.</param>
    /// <returns>What it answered; null when no answer came.</returns>
    string? Post(string path, string body);
}
