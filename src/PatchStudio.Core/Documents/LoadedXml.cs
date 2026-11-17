// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Xml.Linq;

namespace PatchStudio.Core.Documents;

/// <summary>A loaded file's root element.</summary>
/// <param name="Root">At the current version, unless <paramref name="FromNewerVersion"/>.</param>
/// <param name="FromNewerVersion">A newer version wrote the file: it was neither migrated nor validated, and must not be saved over.</param>
public sealed record LoadedXml(XElement Root, bool FromNewerVersion);
