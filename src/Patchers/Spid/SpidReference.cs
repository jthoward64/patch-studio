// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Spid;

/// <summary>What a SPID reference names, as CLibUtil's <c>get_record</c> classifies it (distribution.hpp:75-111).</summary>
internal abstract record SpidReference
{
    /// <summary><c>ID~Plugin</c>, the ID local to the plugin.</summary>
    public sealed record Local(string Plugin, uint Id) : SpidReference;

    /// <summary>A plugin's file name: text holding <c>.es</c>.</summary>
    public sealed record PluginFile(string Name) : SpidReference;

    /// <summary><c>0x</c> and hex digits only: a runtime form ID.</summary>
    public sealed record RuntimeId(uint Id) : SpidReference;

    /// <summary>Anything else: an editor ID.</summary>
    public sealed record EditorId(string Text) : SpidReference;

    /// <returns>Null for <c>ID~Plugin</c> whose ID has no hex digit, which throws and skips the line.</returns>
    public static SpidReference? Parse(string text)
    {
        if (text.Contains('~', StringComparison.Ordinal))
        {
            var pieces = text.Split('~');
            return CNumbers.Stoul(pieces[0], 16).Value is { } id ? new Local(pieces[1], (uint)id) : null;
        }
        if (text.Contains(".es", StringComparison.Ordinal))
        {
            return new PluginFile(text);
        }
        if (text.Length > 2 && text[0] == '0' && text[1] is 'x' or 'X' && text[2..].All(char.IsAsciiHexDigit)
            && CNumbers.Stoul(text, 16).Value is { } runtime)
        {
            return new RuntimeId((uint)runtime);
        }
        return new EditorId(text);
    }

    /// <summary>The form, by ID or by editor ID among every record; null when none is found, and for a plugin.</summary>
    public FormKey? Form(IModlistContext modlist) => this switch
    {
        Local local => FormRefs.Local(local.Plugin, local.Id, modlist),
        RuntimeId runtime => FormRefs.Runtime(runtime.Id, modlist),
        EditorId named => modlist.FindForm(named.Text) ?? modlist.FindKeyword(named.Text),
        _ => null,
    };

    /// <summary>A keyword: one with this editor ID in exact case, else one SPID creates; by ID, one with an editor ID.</summary>
    /// <returns>Null for an ID naming no keyword, or one without an editor ID.</returns>
    public KeywordRef? Keyword(IModlistContext modlist) => this switch
    {
        EditorId named => modlist.FindKeyword(named.Text) is { } found && modlist.KeywordEditorId(found) == named.Text
            ? new KeywordForm(found)
            : new RuntimeKeyword(named.Text),
        _ => Form(modlist) is { } form && modlist.KeywordEditorId(form) is { Length: > 0 } ? new KeywordForm(form) : null,
    };
}
