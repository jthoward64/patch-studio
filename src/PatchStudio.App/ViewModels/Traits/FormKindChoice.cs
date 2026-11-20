// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Core.Records;

namespace PatchStudio.ViewModels.Traits;

/// <summary>A record type a property's form can be.</summary>
internal sealed record FormKindChoice(RecordKind Kind)
{
    public string Label => Kind.Label;
}
