// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Patchers.OutfitKeywords;

/// <summary>The sections of the vocabularies large enough to need them, by catalogue group.</summary>
internal static class OutfitSections
{
    public static OutfitSection Of(string group, string editorId) => group switch
    {
        "ANDD Female" or "ANDD Male" => AndSections.Of(editorId),
        "CAEKD" => CaekdSections.Of(editorId),
        "SLA" => new(SlaSections.Of(editorId)),
        "ORF" => new(OrfSections.Of(editorId)),
        _ => OutfitSection.None,
    };
}
