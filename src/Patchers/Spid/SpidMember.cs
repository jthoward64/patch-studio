// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;

namespace PatchStudio.Patchers.Spid;

/// <summary>A form of an exclusive group, which an NPC has as a form or, for a keyword, by editor ID (LookupNPC.cpp:206-218).</summary>
/// <param name="Form">The form; null for a keyword no plugin has.</param>
/// <param name="EditorId">A keyword's editor ID; null for any other form.</param>
internal readonly record struct SpidMember(FormKey? Form, string? EditorId);
