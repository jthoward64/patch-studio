// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Contract;

/// <param name="Id">Stable identifier, stored in export presets.</param>
/// <param name="DisplayName">What the user sees.</param>
/// <param name="Description">What the writer produces.</param>
public sealed record WriterInfo(string Id, string DisplayName, string? Description = null);

/// <summary>Expresses Edits in one output format.</summary>
public interface IWriter
{
    /// <summary>Identity and description.</summary>
    WriterInfo Info { get; }

    /// <summary>Whether the format can express the Edit on that record.</summary>
    bool CanExpress(Edit edit, IRecordContext target);

    /// <summary>Writes the Edits into the output folder.</summary>
    WriteResult Write(WriteRequest request);
}

/// <param name="Edits">Only Edits the writer said it can express.</param>
/// <param name="Records">The records the Edits target, as the load order leaves them.</param>
/// <param name="Modlist">The modlist exported from.</param>
/// <param name="OutputDirectory">The folder the files go in, laid out like the data folder.</param>
/// <param name="Name">Base name for the files written, such as the plugin's.</param>
public sealed record WriteRequest(
    IReadOnlyList<Edit> Edits, IReadOnlyDictionary<Mutagen.Bethesda.Plugins.FormKey, IRecordContext> Records,
    IModlistContext Modlist, string OutputDirectory, string Name);

/// <param name="Files">Paths written, relative to the output folder.</param>
/// <param name="Problems">Edits not written and why.</param>
public sealed record WriteResult(IReadOnlyList<string> Files, IReadOnlyList<string> Problems);
