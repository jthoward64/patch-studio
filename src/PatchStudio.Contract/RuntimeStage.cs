// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract;

/// <summary>A script extender message a framework patches records on, in the order each game's extender sends them.</summary>
public enum ExtenderMessage
{
    /// <summary>SKSE's <c>kDataLoaded</c>, sent once every plugin is loaded.</summary>
    SkseDataLoaded,

    /// <summary>F4SE's <c>kGameDataReady</c>.</summary>
    F4seGameDataReady,

    /// <summary>A Skyrim actor loading into the world, long after <see cref="SkseDataLoaded"/>; frameworks patch the actor's base then.</summary>
    SkseActorLoad,

    /// <summary>A Fallout 4 actor loading into the world, long after <see cref="F4seGameDataReady"/>; frameworks patch the actor's base then.</summary>
    F4seActorLoad,

    /// <summary>A Skyrim placed reference initialising in game; frameworks patch the reference then.</summary>
    SkseReferenceInit,

    /// <summary>A Fallout 4 placed reference initialising in game; frameworks patch the reference then.</summary>
    F4seReferenceInit,

    /// <summary>A Skyrim menu showing an item's card, after every framework that patches as data, actors or references load; a framework reading a record then sees it as they all leave it.</summary>
    SkseItemShown,
}

/// <summary>When a runtime framework patches records in game, which orders its layer among the others.</summary>
/// <remarks>
/// <para>Every plugin, the project's own included, loads before any framework patches, so a framework sees the
/// records as the plugins leave them, and a later framework sees what earlier ones did.</para>
/// <para>Frameworks on the same message run one after another, each finishing in its handler: the extender calls
/// listeners in the order they registered (skse64 <c>PluginManager::Dispatch_Message</c>), which is the order it
/// loaded their DLLs, the plugin folder's listing order, unsorted (<c>PluginManager::ScanPlugins</c>). Wine and
/// Proton sort a listing by name, upper-casing each character to compare and breaking ties by exact case
/// (<c>name_compare</c> in <c>dlls/ntdll/unix/file.c</c>, <c>ntdll_wcsicmp</c> in <c>env.c</c>). The order on
/// Windows is not checked.</para>
/// </remarks>
/// <param name="Message">The message it patches on.</param>
/// <param name="Dll">Its DLL's file name as installed, such as <c>po3_KeywordItemDistributor.dll</c>.</param>
/// <param name="After">The DLL of a framework on the same message whose finishing it waits for, patching right after it; a framework
/// that is not installed changes nothing, so the wait needs no check of it.</param>
public sealed record RuntimeStage(ExtenderMessage Message, string Dll, string? After = null)
{
    /// <summary>The order frameworks patch in game: by message, then by DLL name as the plugin folder lists it, a framework that waits
    /// for another right after that one.</summary>
    public static IComparer<RuntimeStage> GameOrder { get; } = Comparer<RuntimeStage>.Create((a, b) =>
        a.Message != b.Message ? a.Message.CompareTo(b.Message)
        : Listed(a.After ?? a.Dll, b.After ?? b.Dll) is var slot and not 0 ? slot
        : (a.After is null).CompareTo(b.After is null) is var waits and not 0 ? -waits
        : Listed(a.Dll, b.Dll));

    /// <summary>The DLL's data folder path, in its extender's plugin folder.</summary>
    public string Path => Message switch
    {
        ExtenderMessage.SkseDataLoaded or ExtenderMessage.SkseActorLoad or ExtenderMessage.SkseReferenceInit or ExtenderMessage.SkseItemShown => "SKSE/Plugins/",
        _ => "F4SE/Plugins/",
    } + Dll;

    private static int Listed(string a, string b) =>
        StringComparer.OrdinalIgnoreCase.Compare(a, b) is var folded and not 0 ? folded : StringComparer.Ordinal.Compare(a, b);
}
