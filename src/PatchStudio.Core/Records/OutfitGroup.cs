// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <param name="Outfit">The outfit.</param>
/// <param name="Label">Its editor ID, or its form key when it has none.</param>
/// <param name="Items">What it lists directly; leveled lists among them are not opened.</param>
public sealed record OutfitGroup(FormKey Outfit, string Label, IReadOnlySet<FormKey> Items);
