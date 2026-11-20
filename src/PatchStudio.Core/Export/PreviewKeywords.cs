// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Plugins.Records;
using PatchStudio.Contract;

namespace PatchStudio.Core.Export;

/// <summary>Keywords the load order lacks, each defined once in a scratch plugin shared by the previews that use it.</summary>
public sealed class PreviewKeywords
{
    private readonly Dictionary<FormKey, string> _names = [];

    public PreviewKeywords(IModlistContext modlist)
    {
        Mutator = RecordMutators.For(modlist.Release);
        var scratch = ModFactory.Activator(ModKey.FromFileName("Preview.esp"), modlist.Release);
        Resolver = new KeywordResolver(modlist, id =>
        {
            var keyword = Mutator.DefineKeyword(scratch, id, null);
            _names[keyword] = id;
            return keyword;
        });
    }

    internal IRecordMutator Mutator { get; }

    internal KeywordResolver Resolver { get; }

    /// <returns>The editor ID of a keyword defined here; null for any other form.</returns>
    public string? EditorId(FormKey keyword) => _names.GetValueOrDefault(keyword);
}
