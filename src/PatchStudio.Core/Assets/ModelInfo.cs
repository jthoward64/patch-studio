// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;

namespace PatchStudio.Core.Assets;

/// <param name="File">The mesh.</param>
/// <param name="Shapes">Its shapes; empty when it could not be read.</param>
/// <param name="Error">Why it could not be read.</param>
public sealed record ModelInfo(ModelFile File, IReadOnlyList<NifShape> Shapes, Problem? Error);
