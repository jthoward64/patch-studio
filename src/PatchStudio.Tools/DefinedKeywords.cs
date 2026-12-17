// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Projects;

namespace PatchStudio.Tools;

/// <summary>Keywords the plugin of the layers below defines, which have a FormKey only in it.</summary>
public static class DefinedKeywords
{
    /// <summary>The action with such keywords named by their editor ID.</summary>
    /// <param name="action">The action.</param>
    /// <param name="defined">The editor ID of each, by its FormKey in that plugin.</param>
    public static ProjectAction Named(ProjectAction action, IReadOnlyDictionary<FormKey, string> defined)
    {
        ArgumentNullException.ThrowIfNull(defined);
        return action is AddRule add && defined.Count > 0
            ? new AddRule(add.Rule with { Changes = [.. add.Rule.Changes.Select(c => Named(c, defined))] })
            : action;
    }

    private static Change Named(Change change, IReadOnlyDictionary<FormKey, string> defined) => change switch
    {
        AddKeyword { Keyword: KeywordForm form } when defined.TryGetValue(form.FormKey, out var editorId) => new AddKeyword(new RuntimeKeyword(editorId)),
        RemoveKeyword { Keyword: KeywordForm form } when defined.TryGetValue(form.FormKey, out var editorId) => new RemoveKeyword(new RuntimeKeyword(editorId)),
        _ => change,
    };
}
