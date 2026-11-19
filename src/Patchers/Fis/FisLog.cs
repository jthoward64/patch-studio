// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml;
using Microsoft.Extensions.Logging;

namespace PatchStudio.Patchers.Fis;

/// <summary>What FIS leaves out as it loads.</summary>
internal static class FisLog
{
    private static readonly Action<ILogger, string, int, int, Exception?> LeftOut = LoggerMessage.Define<string, int, int>(
        LogLevel.Warning, new EventId(1, nameof(NotXml)), "Left out {File}, malformed at line {Line}, column {Column}");

    private static readonly Action<ILogger, string, Exception?> NoTags = LoggerMessage.Define<string>(
        LogLevel.Warning, new EventId(2, nameof(UnusablePattern)), "Reading no FIS tags in names, as the tag pattern {Pattern} cannot be used");

    public static void NotXml(this ILogger log, string file, XmlException e) => LeftOut(log, file, e.LineNumber, e.LinePosition, e);

    public static void UnusablePattern(this ILogger log, string pattern, Exception e) => NoTags(log, pattern, e);
}
