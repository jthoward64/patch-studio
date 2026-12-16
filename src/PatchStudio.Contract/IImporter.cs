// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <param name="Name">What the user picks, such as the mod's name.</param>
/// <param name="Description">What it brings in and from where.</param>
public sealed record ImporterInfo(string Name, string? Description = null);

/// <param name="Edits">What becomes the project's own Edits.</param>
/// <param name="Skipped">What it found but could not bring in, and why.</param>
public sealed record ImportedEdits(IReadOnlyList<Edit> Edits, IReadOnlyList<string> Skipped)
{
    /// <summary>The data paths of the files it read, so the project can tell when they change and while the game still applies them.</summary>
    public IReadOnlyList<string> Files { get; init; } = [];
}

/// <summary>Brings changes a mod keeps in the modlist into the project, once, as Edits the user then owns.</summary>
public interface IImporter
{
    /// <summary>Identity and description.</summary>
    ImporterInfo Info { get; }

    /// <summary>Reads what the mod keeps, as Edits on the records it names.</summary>
    ImportedEdits Import();
}
