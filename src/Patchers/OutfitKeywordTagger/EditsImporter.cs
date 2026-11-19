// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Text.Json.Nodes;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.OutfitKeywordTagger;

/// <summary>Brings the keywords a player tagged on armors in game into the project.</summary>
internal sealed class EditsImporter(IModlistContext modlist) : IImporter
{
    public ImporterInfo Info { get; } = new("Outfit Keyword Tagger", "The keywords tagged on armors in game, from the installed Edits.json");

    public ImportedEdits Import()
    {
        if (EditsFile.Read(modlist)?["armors"] is not JsonObject armors)
        {
            return new ImportedEdits([], []);
        }
        var edits = new List<Edit>();
        var skipped = new List<string>();
        foreach (var (key, entry) in armors)
        {
            if (EditsFile.Form(key) is not { } armor || !modlist.IsActive(armor.ModKey))
            {
                skipped.Add($"{key}: an armor in no plugin loaded");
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
                        skipped.Add($"{key}: {keyword} is no keyword loaded");
                    }
                }
            }
        }
        return new ImportedEdits(edits, skipped);
    }
}
