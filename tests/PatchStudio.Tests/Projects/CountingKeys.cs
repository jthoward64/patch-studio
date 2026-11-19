// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Tests.Projects;

/// <summary>Compares FormKeys as they compare themselves, counting the lookups a set makes with it.</summary>
internal sealed class CountingKeys : IEqualityComparer<FormKey>
{
    /// <summary>How many keys were hashed, one per lookup in a set that holds any.</summary>
    public int Hashed { get; private set; }

    public bool Equals(FormKey x, FormKey y) => x == y;

    public int GetHashCode(FormKey obj)
    {
        Hashed++;
        return obj.GetHashCode();
    }
}
