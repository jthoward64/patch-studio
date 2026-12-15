// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Patching;

/// <summary>A change refused in the active layer because its writer cannot express what the change makes there.</summary>
public sealed class InexpressibleStepException : InvalidOperationException
{
    public InexpressibleStepException()
    {
    }

    public InexpressibleStepException(string message)
        : base(message)
    {
    }

    public InexpressibleStepException(string message, Exception inner)
        : base(message, inner)
    {
    }

    /// <param name="layer">The active layer's ID.</param>
    /// <param name="edits">The Edits its writer cannot express.</param>
    /// <param name="creates">Whether the change creates records its writer cannot.</param>
    /// <param name="targets">The writer IDs that can express all of it, most preferred first.</param>
    public InexpressibleStepException(string layer, IReadOnlyList<Edit> edits, bool creates, IReadOnlyList<string> targets)
        : base($"Layer {layer} cannot express {edits.Count} Edits{(creates ? " or create records" : "")}") =>
        (Layer, Edits, Creates, Targets) = (layer, edits, creates, targets);

    /// <summary>The active layer's ID.</summary>
    public string Layer { get; } = "";

    /// <summary>The Edits its writer cannot express.</summary>
    public IReadOnlyList<Edit> Edits { get; } = [];

    /// <summary>Whether the change creates records its writer cannot.</summary>
    public bool Creates { get; }

    /// <summary>The writer IDs that can express all of it, most preferred first.</summary>
    public IReadOnlyList<string> Targets { get; } = [];

    /// <summary>Whether the active layer is generated, so it takes no edits whatever they are.</summary>
    public bool Generated { get; init; }

    /// <summary>Whether a run was going into a new layer of its own, which a layer of another target can take in its place.</summary>
    public bool NewLayer { get; init; }
}
