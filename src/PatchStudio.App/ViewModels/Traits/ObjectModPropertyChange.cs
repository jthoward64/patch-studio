// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.ViewModels.Traits;

/// <param name="Old">The property to take off; null only to add.</param>
/// <param name="New">The property to give in its place; null only to take off.</param>
internal sealed record ObjectModPropertyChange(ObjectModProperty? Old, ObjectModProperty? New);
