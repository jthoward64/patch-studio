// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Contract;

/// <summary>The modlist a patcher is opened for: its game, load order and data folder.</summary>
public interface IModlistContext
{
    /// <summary>The game.</summary>
    GameRelease Release { get; }

    /// <summary>The game's language as its INIs name it (<c>General/sLanguage</c>), <c>ENGLISH</c> when they name none; interface
    /// translation files are named after it.</summary>
    string Language { get; }

    /// <summary>The active plugins, in load order.</summary>
    IReadOnlyList<ModKey> LoadOrder { get; }

    /// <summary>Whether the plugin is in the active load order.</summary>
    bool IsActive(ModKey plugin);

    /// <summary>The keyword with this editor ID that wins the load order, if any.</summary>
    FormKey? FindKeyword(string editorId);

    /// <summary>The keyword's editor ID, if the load order defines it.</summary>
    string? KeywordEditorId(FormKey keyword);

    /// <summary>Every keyword in the load order with an editor ID.</summary>
    IEnumerable<FormKey> Keywords { get; }

    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    bool FileExists(string path);

    /// <summary>Whether the file at the path is loose rather than in an archive, for frameworks that read only loose files.</summary>
    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    bool IsLoose(string path);

    /// <param name="path">Relative to the data folder, either separator, any case.</param>
    /// <returns>The winning loose or archived file; null when there is none.</returns>
    Stream? OpenFile(string path);

    /// <summary>Paths of the files under a folder of the data folder, at any depth; an empty folder is the data folder.</summary>
    IEnumerable<string> FilesUnder(string folder);

    /// <summary>What of the body armor covers; null where the host offers no coverage.</summary>
    Coverage.ICoverage? Coverage => null;

    /// <summary>
    /// The keywords the load order's winning records of a type use, each with the plugins those records come from; read once when
    /// first asked. A record uses the keywords it carries; a Fallout 4 object mod for the type uses the keywords it targets.
    /// </summary>
    /// <param name="recordType">A record type's name, such as <c>Armor</c>.</param>
    /// <returns>Null where the host does not offer it or cannot read the type's records.</returns>
    IReadOnlyDictionary<FormKey, IReadOnlySet<ModKey>>? KeywordsUsedOn(string recordType) => null;

    /// <summary>A Fallout 4 keyword's type as the game names it, such as <c>ModAssociation</c>; null for one without a type, and where the host cannot tell.</summary>
    string? KeywordType(FormKey keyword) => null;

    /// <summary>The game's own plugins: its implicit masters and the Creation Club plugins it lists; null where the host cannot tell.</summary>
    IReadOnlySet<ModKey>? GamePlugins => null;

    /// <summary>Whether a form is a record of a type in the load order.</summary>
    /// <param name="form">The form.</param>
    /// <param name="recordType">A record type's name, such as <c>Location</c>.</param>
    /// <returns>Null where the host cannot tell.</returns>
    bool? IsRecordType(FormKey form, string recordType) => null;
}
