// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Export;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tools;

/// <summary>What one run of a tool gave, for layers to take. Its files are on disk while it or something that took them is held.</summary>
/// <param name="Name">The tool's name.</param>
/// <param name="Run">The run, as a layer remembers it.</param>
/// <param name="Records">The records it made.</param>
/// <param name="Files">The files it wrote, by their path in the data folder.</param>
/// <param name="State">The files it keeps for its next run.</param>
/// <param name="Deleted">The files of the modlist and the layers below it deleted from its data folder or moved away, by their path there; they stay where they are.</param>
public sealed record ToolOutput(string Name, LayerRun Run, ToolRecords Records, LayerFiles Files, LayerFiles State, IReadOnlyList<string> Deleted)
{
    /// <summary>All of it for one layer.</summary>
    public GeneratedStep Step() => new(Name, EspWriter.Id, Run, Records.Actions) { Carried = Records.Stored, Files = Files, State = State };
}
