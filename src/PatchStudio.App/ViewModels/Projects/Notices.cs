// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using PatchStudio.Resources;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Tells the user what work left to know about: at once, or, while a run of work is held, all together once it is over, under the part
/// of the run that told each.</summary>
/// <param name="show">Shows a notice until it is read.</param>
internal sealed class Notices(Interaction<NoticeList, Unit> show)
{
    // null while no run is held
    private List<(string Heading, List<NoticeList> Told)>? _held;
    private int _runs;

    public async Task TellAsync(NoticeList notice)
    {
        if (_held is not { } held)
        {
            await show.Handle(notice).ConfigureAwait(true);
            return;
        }
        if (held.Count == 0)
        {
            held.Add((string.Empty, []));
        }
        held[^1].Told.Add(notice);
    }

    /// <summary>Holds what is told until the run is over; a run held inside another is part of it.</summary>
    /// <returns>Ends the run, showing what it was told.</returns>
    public IAsyncDisposable Hold()
    {
        _runs++;
        _held ??= [];
        return new Run(this);
    }

    /// <summary>Starts the part of the held run that what is told next is under.</summary>
    public void Part(string heading)
    {
        if (_held is { } held && (held.Count == 0 || held[^1].Heading != heading))
        {
            held.Add((heading, []));
        }
    }

    /// <summary>Shows what the held run was told so far, as before a question that may be about it, and goes on holding.</summary>
    public async Task ShowHeldAsync()
    {
        if (_held is not { } held)
        {
            return;
        }
        var told = Taken(held);
        if (held.Count > 0)
        {
            held.RemoveRange(0, held.Count - 1);
            held[0] = (held[0].Heading, []);
        }
        await ShowAsync(told).ConfigureAwait(true);
    }

    private async Task EndAsync()
    {
        if (--_runs > 0 || _held is not { } held)
        {
            return;
        }
        _held = null;
        await ShowAsync(Taken(held)).ConfigureAwait(true);
    }

    private static List<NoticeSection> Taken(List<(string Heading, List<NoticeList> Told)> held) =>
        [.. held.Where(s => s.Told.Count > 0).Select(s => new NoticeSection(s.Heading, [.. s.Told]))];

    private async Task ShowAsync(List<NoticeSection> sections)
    {
        if (sections is [{ Notices: [var only] }])
        {
            await show.Handle(only).ConfigureAwait(true);
        }
        else if (sections.Count > 0)
        {
            await show.Handle(new NoticeList(Strings.BuildNoticesTitle, Strings.BuildNoticesIntro, [], sections)).ConfigureAwait(true);
        }
    }

    private sealed class Run(Notices notices) : IAsyncDisposable
    {
        private bool _ended;

        public ValueTask DisposeAsync()
        {
            if (_ended)
            {
                return ValueTask.CompletedTask;
            }
            _ended = true;
            return new(notices.EndAsync());
        }
    }
}
