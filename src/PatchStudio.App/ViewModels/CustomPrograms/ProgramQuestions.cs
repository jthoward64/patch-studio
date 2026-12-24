// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.CustomPrograms;

/// <summary>What running the user's programs asks the user.</summary>
internal sealed class ProgramQuestions
{
    /// <summary>Asks which program to run: true to run the picked one, false to only keep the programs, null for neither.</summary>
    public Interaction<ProgramsViewModel, bool?> Programs { get; } = new();

    /// <summary>Asks whether to run one the project names that is not among the user's, showing it.</summary>
    public Interaction<Confirmation, bool> Unknown { get; } = new();

    /// <summary>Asks what becomes of the plugins one wrote: false to drop the run.</summary>
    public Interaction<PluginUsesViewModel, bool> Plugins { get; } = new();
}
