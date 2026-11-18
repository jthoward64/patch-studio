// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>Where a placed reference is placed in the editor.</summary>
/// <param name="Cell">Its cell.</param>
/// <param name="Worldspace">The worldspace of an exterior cell; null for an interior.</param>
public sealed record ReferencePlacement(FormKey Cell, FormKey? Worldspace);
