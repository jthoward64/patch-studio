// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.OutfitKeywordTagger;

/// <summary>Outfit Keyword Tagger: armor keywords changed at runtime from its <c>Edits.json</c>.</summary>
public sealed class OutfitKeywordTaggerPatcher : IPatcher
{
    public PatcherManifest Manifest { get; } = new("okt", "Outfit Keyword Tagger", new Version(1, 0), HostContract.Version);

    public IPatcherSession? Open(IModlistContext modlist) =>
        modlist.Release.ToCategory() == GameCategory.Skyrim
            ? new PatcherSession([], writers: [new EditsWriter(modlist)], runtimeLayers: [new EditsLayer(modlist)])
            : null;
}
