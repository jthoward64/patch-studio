// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Diagnostics;
using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;

namespace PatchStudio.Patchers.Kit;

/// <summary>Form references in the notations rule files use.</summary>
public static class FormRefs
{
    /// <summary><c>Plugin|ID</c>, as RobCo Patcher and SkyPatcher lists read it.</summary>
    public static string Pipe(FormKey form) => $"{form.ModKey.FileName}|{Hex(form)}";

    /// <summary><c>0xID~Plugin</c>, as KID and SPID read it; never bare hex, which they take as a runtime ID.</summary>
    public static string Tilde(FormKey form) => $"0x{Hex(form)}~{form.ModKey.FileName}";

    /// <summary>Whether the form's plugin has none of the characters a rule line is split on in its name.</summary>
    /// <param name="form">The form.</param>
    /// <param name="separators">The characters.</param>
    public static bool Writable(FormKey form, string separators) => !form.ModKey.FileName.String.AsSpan().ContainsAny(separators.AsSpan());

    /// <summary>Whether KID and SPID read the text as the editor ID it is: no field or list separators, no space, and no
    /// <c>0x</c> start, which makes them read a form ID.</summary>
    public static bool IsPlainEditorId(string editorId) =>
        editorId.Length > 0 && !editorId.Any(c => c is '|' or ',' or '~' || char.IsWhiteSpace(c))
        && !editorId.StartsWith("0x", StringComparison.OrdinalIgnoreCase);

    /// <summary>A <c>Plugin|hex</c> form of an active plugin, the hex read by <c>std::stoul(text, …, 16)</c>; null otherwise.</summary>
    /// <param name="reference">The text.</param>
    /// <param name="modlist">Finds the plugin.</param>
    /// <param name="whole">Whether the hex must take the rest of the text, as RobCo Patcher checks; SkyPatcher ignores what follows.</param>
    /// <remarks>Masked to 24 bits, or 12 for a light plugin, so a load-order prefix in the hex is ignored.</remarks>
    public static FormKey? PipeHex(string reference, IModlistContext modlist, bool whole)
    {
        var bar = reference.IndexOf('|', StringComparison.Ordinal);
        if (bar < 0
            || modlist.ActivePlugin(reference[..bar]) is not { } plugin
            || CNumbers.Stoul(reference[(bar + 1)..], 16) is not { Value: { } value } number
            || (whole && !number.Whole))
        {
            return null;
        }
        return new FormKey(plugin, (uint)value & (plugin.Type == ModType.Light ? 0xFFFu : 0xFFFFFFu));
    }

    /// <summary>Whether the text is <c>0x</c> then only hex digits, as CLibUtil's <c>string::is_only_hex</c> asks of a runtime form ID.</summary>
    public static bool IsRuntimeIdText(string text) => text.Length > 2 && text[0] == '0' && text[1] is 'x' or 'X' && text[2..].All(char.IsAsciiHexDigit);

    /// <summary>A keyword as a config line names it: one the load order has by editor ID where no other keyword shares it and the framework
    /// reads it as written, else by ID; one it lacks by editor ID, for the framework to create.</summary>
    /// <param name="modlist">Finds the keyword.</param>
    /// <param name="keyword">The keyword.</param>
    /// <param name="readsAsWritten">Whether the framework reads an editor ID as itself; <see cref="IsPlainEditorId"/> when not given.</param>
    public static string KeywordText(IModlistContext modlist, KeywordRef keyword, Func<string, bool>? readsAsWritten = null) =>
        Resolve(modlist, keyword) is { } form
            ? UniqueEditorId(modlist, form) is { } editorId && (readsAsWritten ?? IsPlainEditorId)(editorId) ? editorId : Tilde(form)
            : ((RuntimeKeyword)keyword).EditorId;

    /// <summary>The keyword's editor ID when it names that keyword alone in the load order.</summary>
    public static string? UniqueEditorId(IModlistContext modlist, FormKey keyword) =>
        modlist.KeywordEditorId(keyword) is { } editorId && modlist.FindKeyword(editorId) == keyword ? editorId : null;

    /// <summary>The keyword's form; null for a keyword named by editor ID that the load order lacks.</summary>
    public static FormKey? Resolve(IModlistContext modlist, KeywordRef keyword) => keyword switch
    {
        KeywordForm form => form.FormKey,
        RuntimeKeyword runtime => modlist.FindKeyword(runtime.EditorId),
        _ => throw new UnreachableException(),
    };

    /// <summary>A form named by a loaded plugin's file name, in any case, and an ID local to it, as CommonLibSSE's <c>LookupFormID</c> takes it.</summary>
    /// <returns>Null when the plugin is not loaded, or the ID is too large for it: added unmasked to the plugin's index, it names another plugin's form.</returns>
    public static FormKey? Local(string plugin, uint id, IModlistContext modlist) =>
        modlist.ActivePlugin(plugin) is { } key
        && id <= (key.Type == ModType.Light ? 0xFFFu : 0xFFFFFFu)
            ? new FormKey(key, id)
            : null;

    /// <summary>A runtime form ID's form when its load order index is one of the game's own masters, which load first in a fixed order.</summary>
    /// <returns>Null for an index past them, which depends on the load order.</returns>
    public static FormKey? Runtime(uint formId, IModlistContext modlist)
    {
        var masters = Implicits.Get(modlist.Release).Listings.ToHashSet();
        var index = (int)(formId >> 24);
        return index < modlist.LoadOrder.TakeWhile(masters.Contains).Count() ? new FormKey(modlist.LoadOrder[index], formId & 0xFFFFFFu) : null;
    }

    /// <summary>A form's runtime form ID when its plugin is one of the game's own masters, which load first in a fixed order.</summary>
    /// <returns>Null for a form of a plugin past them, whose index depends on the load order.</returns>
    public static uint? RuntimeId(FormKey form, IModlistContext modlist)
    {
        var masters = Implicits.Get(modlist.Release).Listings.ToHashSet();
        var index = modlist.LoadOrder.TakeWhile(masters.Contains).ToList().IndexOf(form.ModKey);
        return index >= 0 ? ((uint)index << 24) | (form.ID & 0xFFFFFFu) : null;
    }

    private static string Hex(FormKey form) => form.ID.ToString("X", CultureInfo.InvariantCulture);
}
