// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <summary>What the user did to a modlist's items: the actions a project file stores.</summary>
/// <param name="ModlistId">The modlist the project patches.</param>
public sealed record Project(Guid ModlistId);
