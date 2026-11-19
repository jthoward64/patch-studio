// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Microsoft.Extensions.Logging;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywordTagger;

/// <summary>Outfit Keyword Tagger: writes armor keyword changes into its <c>Edits.json</c>, which it applies in game.</summary>
public sealed class OutfitKeywordTaggerPatcher() : GamePatcher("okt", "Outfit Keyword Tagger", GameCategory.Skyrim)
{
    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log) =>
        PatcherOpening.Opened(new PatcherSession([], writers: [new EditsWriter(modlist)], importers: [new EditsImporter(modlist)]));
}
