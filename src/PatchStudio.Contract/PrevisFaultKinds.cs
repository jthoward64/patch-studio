// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>What can be done about a fault in a cell's precombined meshes.</summary>
public static class PrevisFaultKinds
{
    /// <summary>Whether building the cell's precombines and previs again, into a plugin loading after every other, fixes it; not for a light plugin's cell,
    /// nor for precombines or previs a plugin turns off, which may be meant, or that only lack what a plugin adds.</summary>
    /// <param name="kind">The fault's kind.</param>
    public static bool Rebuilds(this PrevisFaultKind kind) => kind is not (PrevisFaultKind.LightPlugin or PrevisFaultKind.PrevisTurnedOff
        or PrevisFaultKind.PrecombinesRemoved or PrevisFaultKind.PrecombinesUndated or PrevisFaultKind.Uncombined);
}
