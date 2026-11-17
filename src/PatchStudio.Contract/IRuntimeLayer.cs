// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <param name="Name">What the user sees, such as the framework's name.</param>
/// <param name="Description">What it applies and from where.</param>
public sealed record RuntimeLayerInfo(string Name, string? Description = null);

/// <summary>What a runtime framework does to records from the rule files installed, as Edits.</summary>
public interface IRuntimeLayer
{
    /// <summary>Identity and description.</summary>
    RuntimeLayerInfo Info { get; }

    /// <summary>Rule lines the layer cannot reproduce, and why; they are left out of <see cref="Expand"/>.</summary>
    IReadOnlyList<string> Problems { get; }

    /// <summary>The Edits the framework makes to the record at runtime.</summary>
    /// <param name="record">The record as the plugins leave it.</param>
    IEnumerable<Edit> Expand(IRecordContext record);
}
