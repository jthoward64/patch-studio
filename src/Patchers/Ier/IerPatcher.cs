// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Ier;

/// <summary>Item Equip Restrictor: keywords whose editor ID carries who may equip, pick up or cast what carries them.</summary>
/// <remarks>
/// Offered are each kind with each flag and its negation, which a pair excludes on one record, and every other such keyword a plugin
/// defines. One the load order lacks is named by editor ID for KID or the plugin export to create; IER reads keywords once KID is done
/// (Manager.cpp:18-63).
/// </remarks>
public sealed class IerPatcher() : GamePatcher("ier", "Item Equip Restrictor", GameCategory.Skyrim)
{
    private const string Dll = "SKSE/Plugins/po3_ItemEquipRestrictor.dll";
    private const string Group = "IER";

    protected override PatcherOpening OpenFor(IModlistContext modlist, ILogger log)
    {
        if (!modlist.FileExists(Dll))
        {
            return Openings.Needs(Manifest.Name);
        }
        List<string> flagged = [.. IerKind.All.SelectMany(k => IerKeyword.Flags.SelectMany(f => (string[])[k.Prefix + f, $"{k.Prefix}!{f}"]))];
        var defined = modlist.Keywords.Select(k => FormRefs.UniqueEditorId(modlist, k)).OfType<string>()
            .Where(id => IerKind.Of(id) is not null && !flagged.Contains(id)).Order(StringComparer.Ordinal);
        return PatcherOpening.Opened(new PatcherSession([.. flagged.Concat(defined).Select(id => Trait(modlist, id))]));
    }

    private static KeywordTrait Trait(IModlistContext modlist, string editorId)
    {
        var keyword = IerKeyword.Parse(editorId)!;
        var prefix = keyword.Kind.Prefix;
        IReadOnlyList<string> pair = keyword.OnlyFlag is { } flag ? [prefix + flag, $"{prefix}!{flag}"] : [];
        return new KeywordTrait(
            new TraitInfo(
                editorId, keyword.Who, Punctuation.Qualified(keyword.Describe(), editorId), keyword.Kind.Category, pair.Count > 0 ? pair[0] : null, Group: Group,
                Section: keyword.OnlyFlag is { } only ? IerKeyword.SectionOf(only) : null),
            Ref(editorId),
            keyword.Kind.RecordTypes,
            [.. pair.Where(o => o != editorId).Select(Ref)],
            modlist);

        // one the load order lacks is created by whoever writes it
        KeywordRef Ref(string id) => modlist.FindKeyword(id) is { } form ? new KeywordForm(form) : new RuntimeKeyword(id);
    }
}
