// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Health;

namespace PatchStudio.Contract.Projects;

/// <summary>Where in the project a problem is.</summary>
public enum ProblemArea
{
    /// <summary>A patcher that did not open.</summary>
    Patchers,

    /// <summary>Installed rule lines a runtime framework cannot reproduce.</summary>
    Frameworks,

    /// <summary>Where the project's output is installed.</summary>
    Output,

    /// <summary>A layer of the project.</summary>
    Layers,

    /// <summary>A rule of the project.</summary>
    Rules,

    /// <summary>A record the project names or makes.</summary>
    Records,
}

/// <summary>Something wrong with the project as it stands, described by the host as a finding.</summary>
/// <param name="Area">Where it is.</param>
/// <param name="Finding">Its level, kind, wording, subjects and fix.</param>
public sealed record ProjectProblem(ProblemArea Area, Finding Finding);
