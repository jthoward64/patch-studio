// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins.Records;

namespace PatchStudio.Patchers.Kid;

/// <param name="Keyword">The keyword it adds.</param>
/// <param name="RecordType">The record type it distributes to.</param>
/// <param name="Filters">Which records.</param>
/// <param name="Traits">Further conditions on the record; null for none.</param>
internal sealed record KidRule(KidKeyword Keyword, string RecordType, KidFilters Filters, Func<IMajorRecordGetter, bool>? Traits);
