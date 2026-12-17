// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Projects;

namespace PatchStudio.ViewModels.Tools;

/// <summary>What a program gave for a layer.</summary>
/// <param name="Step">What the layer takes; null to leave what it has.</param>
/// <param name="Notice">What to tell the user; null for nothing.</param>
internal sealed record LayerMade(GeneratedStep? Step, NoticeList? Notice = null)
{
    /// <summary>What it changes in the project first; null for nothing.</summary>
    public Func<Project, Project>? Edit { get; init; }
}
