// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using Shouldly;

namespace PatchStudio.Tests.Support;

public static class DeclaredEdits
{
    /// <summary>The layer's Edits for the record, failing on any type its info leaves undeclared.</summary>
    public static IReadOnlyList<Edit> ExpandDeclared(this IRuntimeLayer layer, IRecordContext record)
    {
        List<Edit> edits = [.. layer.Expand(record).Select(e => e.Edit)];
        edits.Select(e => e.Change.GetType()).Where(t => !layer.Info.Changes.Contains(t)).ShouldBeEmpty($"{layer.Info.Name} returned Edits it does not declare");
        return edits;
    }
}
