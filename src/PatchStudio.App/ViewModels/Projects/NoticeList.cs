// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>Lines to read once a piece of work is done, under a title and what they are.</summary>
internal sealed record NoticeList(string Title, string Intro, IReadOnlyList<string> Lines);
