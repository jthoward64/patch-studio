// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Contract.Health;

/// <param name="Modlist">The modlist as installed, before the project's layers.</param>
/// <param name="Machine">The computer PatchStudio runs on.</param>
/// <param name="Project">The open project; null when none is open.</param>
/// <param name="Thorough">Whether the user asked for the check's fuller, slower run.</param>
public sealed record HealthAsk(IModlistContext Modlist, IMachine Machine, Projects.IProjectView? Project = null, bool Thorough = false);
