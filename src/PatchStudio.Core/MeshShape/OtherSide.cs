// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.MeshShape;

/// <summary>The other limb's cloth, which a ray from one limb passes through.</summary>
/// <param name="Bones">Whether a bone is the other limb's: a triangle with two or more corners weighted most to such bones is its cloth.</param>
/// <param name="Beyond">Which side of the body's middle the cloth is passed through: +1 where x is above 1, -1 where it is below -1, 0 anywhere.</param>
public sealed record OtherSide(Func<string, bool> Bones, float Beyond);
