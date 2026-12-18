// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>What one part of a run of work left to know about, under the part's name.</summary>
internal sealed record NoticeSection(string Heading, IReadOnlyList<NoticeList> Notices);
