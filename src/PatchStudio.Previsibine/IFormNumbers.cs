// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Previsibine;

/// <summary>How a read numbers the forms it names.</summary>
internal interface IFormNumbers
{
    /// <summary>One the run can write.</summary>
    uint Of(FormKey key);

    /// <summary>One the run only reads; 0 for null.</summary>
    uint Read(FormKey key);

    /// <summary>A placed reference, which the run can write when its cell is combined and it is <paramref name="combinable"/>.</summary>
    uint Reference(FormKey key, bool combinable);
}
