// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;

namespace PatchStudio.Tools;

/// <summary>A tool set up for one run, whose files and records go into generated layers.</summary>
public interface ITool
{
    /// <summary>What it is called, and a new layer of it.</summary>
    string Name { get; }

    /// <summary>What its layers name their generator by.</summary>
    string Generator { get; }

    /// <summary>Its own version.</summary>
    string Version { get; }

    /// <summary>What it is given, as the layer remembers it and a rerun starts from.</summary>
    IReadOnlyDictionary<string, object> Settings { get; }

    /// <summary>What it is shown as its data folder, <see cref="ToolRun.Data"/>.</summary>
    ModlistShown Shown { get; }

    /// <summary>What its output depends on, asked once it ran.</summary>
    ToolReads Reads { get; }

    /// <summary>Whether the records of the layers <see cref="Shown"/> names are shown to it too, as plugins in its data folder.</summary>
    bool ShowsRecords => false;

    /// <summary>Takes what it wrote, once it ran.</summary>
    /// <param name="run">The run.</param>
    /// <param name="written">The files that go into the layer, by path in the data folder; those taken out of it do not.</param>
    /// <returns>The records made of them.</returns>
    /// <exception cref="ToolFailedException">They are not what was asked for; nothing of the run is kept.</exception>
    ToolRecords Take(ToolRun run, IDictionary<string, WrittenFile> written) => ToolRecords.None;

    /// <summary>Runs it, which writes its files into <see cref="ToolRun.Data"/> or <see cref="ToolRun.Output"/>.</summary>
    /// <returns>The records it made.</returns>
    /// <exception cref="ToolFailedException">It failed, or what it made is not whole; nothing of the run is kept.</exception>
    ToolRecords Run(ToolRun run);
}
