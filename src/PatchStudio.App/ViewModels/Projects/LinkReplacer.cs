// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels.Projects;

/// <summary>Links records to another form wherever they link to one: the forms some rows link to, or everything linking to one row's record.</summary>
/// <param name="session">The open session; null while none is.</param>
/// <param name="act">Records actions as one undo step.</param>
/// <param name="showNotice">Shows the records that may still link to the form.</param>
internal sealed class LinkReplacer(Func<ProjectSession?> session, Func<IReadOnlyList<ProjectAction>, Task> act, Interaction<NoticeList, Unit> showNotice)
{
    /// <summary>Asks for the form to replace, then for its replacement.</summary>
    public Interaction<PickRecordViewModel, bool> AskForm { get; } = new();

    /// <summary>Asks which records linking to a form to change.</summary>
    public Interaction<ReplaceScopeViewModel, bool> AskScope { get; } = new();

    /// <summary>Asks which form the rows' records link to and what replaces it, and replaces it in them.</summary>
    public async Task InRowsAsync(IReadOnlyList<RecordRowViewModel> rows)
    {
        if (session() is not { } open || rows.Count == 0)
        {
            return;
        }
        var (records, targets) = await Task.Run(() =>
        {
            IReadOnlyList<IRecordContext> read = [.. rows.GroupBy(r => r.Kind).SelectMany(g => open.Contexts(g.Key, g.Select(r => r.Record)))];
            return (read, Choices(open, [.. read.SelectMany(r => RecordLinkTargets.Links(r.Record)).Distinct()]));
        }).ConfigureAwait(true);
        var pick = new PickRecordViewModel(Strings.ReplaceLinksFrom, targets, Strings.ReplaceLinksNext);
        if (await AskForm.Handle(pick).ConfigureAwait(true) && pick.Picked?.Form is { } from)
        {
            await ReplaceAsync(open, records, from, pick.Picked.Label, []).ConfigureAwait(true);
        }
    }

    /// <summary>Asks which records linking to the row's record to change and what replaces it, and replaces it in them.</summary>
    public async Task EverywhereAsync(RecordRowViewModel? row)
    {
        if (session() is not { } open || row is null)
        {
            return;
        }
        var from = row.Record.FormKey;
        var label = LinkChoice.Of(row.Record);
        var linking = await LinkingRecords.FindAsync(open, from).ConfigureAwait(true);
        var scope = new ReplaceScopeViewModel(label, linking);
        if (!await AskScope.Handle(scope).ConfigureAwait(true))
        {
            return;
        }
        var records = await Task.Run(() => linking.Contexts(open, scope.Everything)).ConfigureAwait(true);
        await ReplaceAsync(open, records, from, label, linking.Unread).ConfigureAwait(true);
    }

    private async Task ReplaceAsync(ProjectSession open, IReadOnlyList<IRecordContext> records, FormKey from, string label, IReadOnlyList<UnreadLinks> unread)
    {
        var types = records.SelectMany(r => RecordLinkTargets.Types(r.Record, from)).ToHashSet();
        var kinds = open.Records.Kinds.Where(k => RecordLinkTargets.Fits(k.Getter, types)).ToList();
        var choices = await Task.Run(() => (IReadOnlyList<LinkChoice>)[.. kinds.SelectMany(k => open.Catalog(k).Records)
            .Where(r => r.FormKey != from).Select(r => new LinkChoice(r.FormKey, LinkChoice.Of(r))).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)]).ConfigureAwait(true);
        var pick = new PickRecordViewModel(Formats.Format(Formats.ReplaceLinksTo, label), choices, Strings.ReplaceLinksReplace);
        if (!await AskForm.Handle(pick).ConfigureAwait(true) || pick.Picked?.Form is not { } to)
        {
            return;
        }
        var step = await Task.Run(() => open.Records.ResolveAmong([to], kinds).TryGetValue(to, out var replacement)
            ? ManualEdits.ReplaceLinks(records, open.Replay, from, replacement.Record, open.Writers)
            : new ManualEditStep([], [.. records.Select(r => r.FormKey)])).ConfigureAwait(true);
        if (step.Actions.Count > 0)
        {
            await act(step.Actions).ConfigureAwait(true);
        }
        var skipped = step.Skipped.ToHashSet();
        List<string> lines =
        [
            .. records.Where(r => skipped.Contains(r.FormKey)).Select(r => Formats.Format(Formats.ReplaceLinksSkipped, r.EditorId ?? r.FormKey.ToString(), pick.Picked.Label)),
            .. unread.Select(u => Formats.Format(Formats.ReplaceLinksUnread, u.Record?.ToString() ?? $"{u.Plugin} {u.Kind}", u.Message)),
        ];
        if (lines.Count > 0)
        {
            await showNotice.Handle(new NoticeList(Strings.ReplaceLinksNoticeTitle, Formats.Format(Formats.ReplaceLinksNoticeIntro, label), lines)).ConfigureAwait(true);
        }
    }

    // the forms linked to, by name where a type their links take lists them
    private static List<LinkChoice> Choices(ProjectSession open, IReadOnlyList<(FormKey Form, Type Type)> links)
    {
        var types = links.Select(l => l.Type).ToHashSet();
        var forms = links.Select(l => l.Form).Distinct().ToList();
        var found = open.Records.ResolveAmong(forms, open.Records.Kinds.Where(k => types.Any(t => t.IsAssignableFrom(k.Getter))));
        return
        [
            .. forms.Select(f => new LinkChoice(f, found.TryGetValue(f, out var r) && open.Catalog(r.Kind).Find(f) is { } summary ? LinkChoice.Of(summary) : f.ToString()))
                .OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase),
        ];
    }
}
