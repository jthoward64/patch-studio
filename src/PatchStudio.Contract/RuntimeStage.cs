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
public sealed record RuntimeStage(ExtenderMessage Message, string Dll)
{
    /// <summary>The order frameworks patch in game: by message, then by DLL name as the plugin folder lists it.</summary>
    public static IComparer<RuntimeStage> GameOrder { get; } = Comparer<RuntimeStage>.Create((a, b) =>
        a.Message != b.Message ? a.Message.CompareTo(b.Message)
        : StringComparer.OrdinalIgnoreCase.Compare(a.Dll, b.Dll) is var folded and not 0 ? folded
        : StringComparer.Ordinal.Compare(a.Dll, b.Dll));
}
