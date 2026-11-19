// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywordTagger;

/// <summary>Outfit Keyword Tagger: writes armor keyword changes into its <c>Edits.json</c>, which it applies in game.</summary>
public sealed class OutfitKeywordTaggerPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("okt", "Outfit Keyword Tagger", new Version(1, 0), HostContract.Version);

    public PatcherOpening Open(IModlistContext modlist, ILogger log) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim
            ? PatcherOpening.Opened(new PatcherSession([], writers: [new EditsWriter(modlist)], importers: [new EditsImporter(modlist)]))
            : Openings.OnlyFor(GameCategory.Skyrim);
}
