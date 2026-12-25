// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Patchers.Kit;

namespace PatchStudio.Patchers.Flm;

/// <summary>What a form reference names, as <c>FindForm</c> reads it (Utility.hpp:50-91).</summary>
internal abstract record FlmReference
{
    /// <summary><c>ID~Plugin</c>, the ID local to the plugin.</summary>
    public sealed record Local(string Plugin, uint Id) : FlmReference;

    /// <summary>Text holding <c>0x</c> and no <c>~</c>: a runtime form ID, its top byte a load order index.</summary>
    public sealed record RuntimeId(string Text, uint Id) : FlmReference;

    /// <summary>Anything else: an editor ID.</summary>
    public sealed record EditorId(string Text) : FlmReference;

    /// <summary>An ID <c>std::stoul</c> cannot read, which throws out of FLM; what the game does then is unknown.</summary>
    public sealed record Throws(string Text) : FlmReference;

    /// <param name="text">The reference as <see cref="FlmText.Sanitize"/> leaves it.</param>
    public static FlmReference Parse(string text)
    {
        if (text.Contains('~', StringComparison.Ordinal))
        {
            var pieces = FlmText.Split(text, '~');
            // a full form ID's load order byte is dropped
            var id = pieces[0].Length == 10 ? pieces[0].Remove(2, 2) : pieces[0];
            return CNumbers.Stoul(id, 16).Value is { } value ? new Local(pieces[1], (uint)value) : new Throws(text);
        }
        if (text.Contains("0x", StringComparison.Ordinal))
        {
            return CNumbers.Stoul(text, 16).Value is { } id ? new RuntimeId(text, (uint)id) : new Throws(text);
        }
        return new EditorId(text);
    }

    /// <summary>The form; null for none, for an unreadable ID, and for a runtime ID past the game's own masters.</summary>
    /// <remarks>An editor ID finds the first form in load order given it, of the types whose editor IDs the game or po3 Tweaks keeps (<see cref="GameEditorIds"/>).</remarks>
    public FormKey? Resolve(IModlistContext modlist) => this switch
    {
        Local local => FormRefs.Local(local.Plugin, local.Id, modlist),
        EditorId editorId => GameEditorIds.For(modlist).Find(editorId.Text),
        RuntimeId runtime => FormRefs.Runtime(runtime.Id, modlist),
        _ => null,
    };
}
