// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records;

/// <summary>The costliest effect a record carries.</summary>
/// <param name="Effect">The effect; null when it carries none.</param>
/// <param name="Keywords">The effect's keywords, as the load order leaves it.</param>
public sealed record CarriedEffect(FormKey? Effect, IReadOnlySet<FormKey> Keywords)
{
    /// <summary>No effect.</summary>
    public static CarriedEffect None { get; } = new(null, new HashSet<FormKey>());
}
