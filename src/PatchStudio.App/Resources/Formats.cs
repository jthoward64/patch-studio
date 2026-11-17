// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Text;

namespace PatchStudio.Resources;

/// <summary>The strings with placeholders, parsed once.</summary>
internal static class Formats
{
    public static readonly CompositeFormat PatcherSummary = CompositeFormat.Parse(Strings.PatcherSummary);
    public static readonly CompositeFormat ModsSummary = CompositeFormat.Parse(Strings.ModsSummary);
    public static readonly CompositeFormat ModsLoadFailed = CompositeFormat.Parse(Strings.ModsLoadFailed);
    public static readonly CompositeFormat SourceDiscovered = CompositeFormat.Parse(Strings.SourceDiscovered);
    public static readonly CompositeFormat DroppedPluginsHeader = CompositeFormat.Parse(Strings.DroppedPluginsHeader);
    public static readonly CompositeFormat Reading = CompositeFormat.Parse(Strings.Reading);
    public static readonly CompositeFormat UnreadablePlugins = CompositeFormat.Parse(Strings.UnreadablePlugins);
    public static readonly CompositeFormat RecordsSummary = CompositeFormat.Parse(Strings.RecordsSummary);
    public static readonly CompositeFormat FieldError = CompositeFormat.Parse(Strings.FieldError);
    public static readonly CompositeFormat ModlistChoiceName = CompositeFormat.Parse(Strings.ModlistChoiceName);
    public static readonly CompositeFormat PluginMissing = CompositeFormat.Parse(Strings.PluginMissing);
    public static readonly CompositeFormat PluginUnreadable = CompositeFormat.Parse(Strings.PluginUnreadable);
    public static readonly CompositeFormat PluginMasterNotLoaded = CompositeFormat.Parse(Strings.PluginMasterNotLoaded);

    public static string Format(CompositeFormat format, params object?[] args) => string.Format(CultureInfo.CurrentCulture, format, args);
}
