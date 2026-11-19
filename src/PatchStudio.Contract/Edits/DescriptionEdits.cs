// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Edits;

/// <summary>Replaces the description the game shows for the record, which <see cref="RecordTrait.Description"/> reads.</summary>
/// <param name="Text">The new description.</param>
public sealed record SetDescription(string Text) : Change;
