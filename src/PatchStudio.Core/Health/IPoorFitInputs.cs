// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Health;

/// <summary>A project view that can tell, without measuring, whether poor fit would measure something else.</summary>
internal interface IPoorFitInputs
{
    /// <summary>A print of what poor fit is measured from: the plugins and the project's Edits on armors.</summary>
    string PoorFitInputs { get; }
}
