// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

namespace PatchStudio.ViewModels.Projects;

/// <summary>Rows to read once a piece of work is done, under a title and what they are, then what each part of it left.</summary>
internal sealed record NoticeList(string Title, string Intro, IReadOnlyList<NoticeRow> Rows, IReadOnlyList<NoticeSection>? Sections = null)
{
    public NoticeLink? Link { get; init; }

    /// <summary>Plain lines, one row each.</summary>
    public NoticeList(string title, string intro, IEnumerable<string> lines)
        : this(title, intro, [.. lines.Select(l => new NoticeRow(l))])
    {
    }
}
