// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Rules;

namespace PatchStudio.Contract;

/// <summary>Something left out or gone wrong, as data the app puts into words.</summary>
public abstract record Problem
{
    /// <summary>The project's rule the problem is with; null when it is with none.</summary>
    public Rule? Rule { get; init; }
}

/// <summary>A patcher's own wording of a problem.</summary>
/// <param name="Text">What the user reads.</param>
public sealed record PatcherText(string Text) : Problem;

/// <summary>Edits on a record the writer cannot write to.</summary>
/// <param name="Record">The record.</param>
public sealed record NotWritable(FormKey Record) : Problem;
