// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records.Access;

/// <summary>A game's numeric fields.</summary>
internal sealed class FieldTable : AccessTable<RecordField, double?, double>;
