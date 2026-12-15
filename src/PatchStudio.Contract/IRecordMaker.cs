// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>Gives a Recipe run records of the project's own to make, which its Edits then fill in like any other record.</summary>
public interface IRecordMaker
{
    /// <summary>
    /// The project's record of the editor ID: one it has already, else one made with the type for this run. Asking again for the editor ID, from any
    /// record, gives the same record; running the same Recipe again into its layer gives the record the FormKey it had.
    /// </summary>
    /// <param name="recordType">Its type, as <see cref="IRecordContext.RecordType"/> names it, such as <c>ConstructibleObject</c>.</param>
    /// <param name="editorId">Its editor ID.</param>
    /// <returns>Its FormKey, which the Recipe's Edits may target and link to.</returns>
    /// <exception cref="ArgumentException">The editor ID is empty, or the project's record of it is of another type.</exception>
    FormKey Make(string recordType, string editorId);
}
