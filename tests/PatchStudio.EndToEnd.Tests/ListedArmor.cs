// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;

namespace PatchStudio.EndToEnd.Tests;

internal static class ListedArmor
{
    /// <summary>An armor's context as the session lists it and hands it to patchers.</summary>
    public static IRecordContext Of(ProjectSession session, FormKey armor)
    {
        var kind = session.Records.Kinds.Single(k => k.Name == "Armor");
        return session.Contexts(kind, session.Records.Catalog(kind).Records.Where(r => r.FormKey == armor)).Single();
    }
}
