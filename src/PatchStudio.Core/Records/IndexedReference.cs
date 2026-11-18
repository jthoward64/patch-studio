// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <summary>A placed reference as the load order leaves it.</summary>
/// <param name="Reference">The reference.</param>
/// <param name="Base">The base object it places.</param>
/// <param name="Cell">The cell it sits in.</param>
/// <param name="Kind">Its record type, one of <see cref="PlacedKinds"/>.</param>
/// <param name="Overrides">Every plugin with the reference, in load order; the last one wins.</param>
public sealed record IndexedReference(FormKey Reference, FormKey Base, FormKey Cell, string Kind, IReadOnlyList<ModKey> Overrides)
{
    public RecordSummary Summary => new(Reference, null, null, Overrides);
}
