// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;

namespace PatchStudio.Tests.Support;

public static class ListedSlots
{
    /// <summary>Each record of a type's biped slots as a record list shows them.</summary>
    public static IReadOnlyDictionary<FormKey, IReadOnlySet<int>?> SlotsListed(this ProjectSession session, RecordKind kind) =>
        session.Listed(kind, session.Records.Catalog(kind).Records).ToDictionary(r => r.FormKey, r => r.BipedSlots);
}
