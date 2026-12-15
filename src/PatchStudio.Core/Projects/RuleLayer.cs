// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>The layer holding a rule, as the replay reads it.</summary>
/// <param name="Id">The layer's ID.</param>
/// <param name="Framework">As <see cref="RulesLayer.Framework"/>.</param>
public sealed record RuleLayer(string Id, string? Framework);
