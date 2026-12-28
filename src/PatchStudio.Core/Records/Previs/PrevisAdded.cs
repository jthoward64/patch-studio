// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Core.Records.Previs;

/// <summary>One plugin's version of a reference in a cell whose precombines were built without the plugin that adds it.</summary>
/// <param name="Reference">The reference.</param>
/// <param name="Cell">The cell.</param>
/// <param name="Base">Its base object.</param>
/// <param name="Free">Whether nothing of the reference itself keeps it from being combined.</param>
internal readonly record struct PrevisAdded(FormKey Reference, FormKey Cell, FormKey Base, bool Free);
