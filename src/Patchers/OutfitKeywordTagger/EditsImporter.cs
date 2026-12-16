// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json;
using System.Text.Json.Nodes;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.OutfitKeywordTagger;

/// <summary>Brings the keywords a player tagged on armors in game into the project.</summary>
internal sealed class EditsImporter(IModlistContext modlist) : IImporter
{
    public ImporterInfo Info { get; } = new("Outfit Keyword Tagger", Strings.ImporterDescription);

    public ImportedEdits Import()
    {
        JsonObject? root;
        try
        {
            root = EditsFile.Read(modlist);
        }
        catch (JsonException)
        {
            return new ImportedEdits([], [Strings.Unreadable]);
        }
        if (root?["armors"] is not JsonObject armors)
        {
            return new ImportedEdits([], []);
        }
        var edits = new List<Edit>();
        var skipped = new List<string>();
        foreach (var (key, entry) in armors)
        {
            if (EditsFile.Form(key) is not { } armor || !modlist.IsActive(armor.ModKey))
            {
                skipped.Add(Strings.FormatNoArmor(key));
                continue;
            }
            foreach (var (list, make) in new (string, Func<KeywordRef, Change>)[] { ("add", k => new AddKeyword(k)), ("remove", k => new RemoveKeyword(k)) })
            {
                foreach (var keyword in EditsFile.Strings(entry?[list]))
                {
                    if (EditsFile.Keyword(keyword, modlist) is { } found)
                    {
                        edits.Add(new Edit(armor, make(found)));
                    }
                    else
                    {
                        skipped.Add(Strings.FormatNoKeyword(key, keyword));
                    }
                }
            }
        }
        return new ImportedEdits(edits, skipped) { Files = [EditsFile.Path] };
    }
}
