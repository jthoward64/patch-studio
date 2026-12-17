// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Numerics;
using PatchStudio.Core.Assets;

namespace PatchStudio.Core.MeshShape;

/// <summary>The body an armor is checked on.</summary>
/// <param name="Bone">Where a bone of its skeleton sits, or null when the skeleton has no such bone.</param>
/// <param name="Body">Its naked body's skin shapes, placed.</param>
public sealed record Wearer(Func<string, Vector3?> Bone, IReadOnlyList<MeshPart> Body);
