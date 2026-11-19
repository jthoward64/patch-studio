// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Aaf;

/// <summary>Advanced Animation Framework: the keywords its protected equipment files name, which keep armors on through a scene.</summary>
public sealed class AafPatcher() : GamePatcher("aaf", "Advanced Animation Framework (AAF)", GameCategory.Fallout4)
{
    private const string Group = "AAF";

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        var keywords = ProtectedKeywords.Read(modlist);
        return keywords.Count == 0 ? Openings.Needs(Strings.ProtectedEquipment) : PatcherOpening.Opened(new PatcherSession(
        [
            .. keywords.Select(k => (Keyword: k.Key, File: k.Value, EditorId: modlist.KeywordEditorId(k.Key)!))
                .OrderBy(k => k.EditorId, StringComparer.Ordinal)
                .Select(k => new KeywordTrait(
                    new TraitInfo(k.EditorId, DisplayNames.FromEditorId(k.EditorId), Strings.FormatKeptOnDescription(k.EditorId, k.File), Strings.Category, Group: Group),
                    new KeywordForm(k.Keyword),
                    ItemTypes.Armor,
                    [],
                    modlist)),
        ]));
    }
}
