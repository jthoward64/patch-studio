// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;

namespace PatchStudio.Tests.Support;

public static class ListedRecord
{
    /// <summary>A record's context as the session lists it and hands it to patchers.</summary>
    /// <param name="session">The project.</param>
    /// <param name="record">The record.</param>
    /// <param name="kind">Its record type, as Mutagen names it.</param>
    public static IRecordContext Of(ProjectSession session, FormKey record, string kind = "Armor")
    {
        var type = session.Records.Kinds.Single(k => k.Name == kind);
        return session.Contexts(type, session.Records.Catalog(type).Records.Where(r => r.FormKey == record)).Single();
    }
}
