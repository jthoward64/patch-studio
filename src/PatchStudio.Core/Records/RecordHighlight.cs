// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Core.Records;

/// <summary>Something about a record worth seeing at a glance.</summary>
public closed record RecordHighlight;

public sealed record FieldHighlight(RecordField Field) : RecordHighlight;

public sealed record LinkHighlight(RecordLink Link) : RecordHighlight;

public sealed record TraitHighlight(RecordTrait Trait) : RecordHighlight;

/// <summary>The biped slots it takes.</summary>
public sealed record SlotsHighlight : RecordHighlight;
