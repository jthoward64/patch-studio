// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Core.Projects;

namespace PatchStudio.Core.Export;

/// <summary>A writer giving the project's own forms places in the plugins it writes.</summary>
public interface IPlacingWriter : IWriter
{
    /// <summary>Writes as <see cref="IWriter.Write"/> does.</summary>
    /// <returns>What was written, and the places it gave forms the registry has none for.</returns>
    (WriteResult Result, IdRegistry Placed) Place(WriteRequest request);
}
