// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.Core.Projects;

/// <param name="Project">The project, as far as this version can read it.</param>
/// <param name="ReadOnly">A newer version wrote the file, so saving over it is refused.</param>
public sealed record LoadedProject(Project Project, bool ReadOnly);
