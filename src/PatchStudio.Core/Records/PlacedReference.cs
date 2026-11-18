// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <param name="Reference">The placed reference.</param>
/// <param name="Base">The base object it places.</param>
/// <param name="Cell">The cell it sits in.</param>
/// <param name="Kind">Its record type, one of <see cref="PlacedKinds"/>.</param>
public readonly record struct PlacedReference(FormKey Reference, FormKey Base, FormKey Cell, string Kind);
