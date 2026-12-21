// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Previsibine;

/// <summary>A combined mesh and the references in it.</summary>
public sealed record PrevisMesh(uint Key, IReadOnlyList<uint> Refs);
