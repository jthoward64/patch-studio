// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Export;

/// <summary>A built file something else changed since, so it is left as it is.</summary>
/// <param name="Path">Relative to the mod's folder.</param>
public sealed record BuiltFileEdited(string Path) : Problem;
