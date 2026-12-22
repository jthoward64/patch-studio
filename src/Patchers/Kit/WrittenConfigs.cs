// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Patchers.Kit;

/// <summary>What every config file PatchStudio writes shares.</summary>
public static class WrittenConfigs
{
    /// <summary>The first line's comment text, after the format's comment mark.</summary>
    public const string Header = "Written by PatchStudio";

    /// <summary>The most forms one distribution line lists before another starts.</summary>
    public const int FormsPerLine = 100;

    /// <summary>Writes an export's config for a framework that reads <c>.ini</c> files directly in the data folder by a tag in their name.</summary>
    /// <param name="request">The export.</param>
    /// <param name="tag">The text the framework looks for in a name, such as <c>_KID</c>.</param>
    /// <param name="lines">The file's lines after the header.</param>
    /// <param name="problems">What was not written.</param>
    /// <param name="folder">The folder it reads instead, relative to the data folder and ending in a slash; empty for the data folder.</param>
    public static WriteResult WriteRoot(WriteRequest request, string tag, IEnumerable<string> lines, IReadOnlyList<Problem>? problems = null, string folder = "")
    {
        ArgumentNullException.ThrowIfNull(request);
        var fileName = folder + request.Name + tag + ".ini";
        request.Output.WriteLines(fileName, [$"; {Header}", .. lines]);
        return new WriteResult([fileName], problems ?? []);
    }
}
