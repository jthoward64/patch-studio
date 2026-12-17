// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Projects;
using PatchStudio.ViewModels.Traits;

namespace PatchStudio.ViewModels.Synthesis;

/// <summary>The records and plugins a patcher's settings can name.</summary>
/// <param name="session">The open project.</param>
internal sealed class SynthesisModlist(ProjectSession session)
{
    /// <summary>Asks for a record from a list.</summary>
    public Interaction<PickRecordViewModel, bool> AskRecord { get; } = new();

    /// <summary>The active plugins, in load order.</summary>
    public IReadOnlyList<ModKey> Plugins { get; } = [.. session.Records.Data.LoadOrder.Active.Select(p => p.ModKey)];

    /// <summary>Whether records a link takes can be listed; placed references cannot.</summary>
    /// <param name="takes">Mutagen's getter interface for them.</param>
    public bool Lists(Type takes) => Kinds(takes).Any();

    /// <summary>The records a link takes, by label.</summary>
    /// <param name="takes">Mutagen's getter interface for them.</param>
    public Task<IReadOnlyList<LinkChoice>> ChoicesAsync(Type takes) => Task.Run(() => LinkChoices.Among(session, [.. Kinds(takes)]));

    /// <summary>The label of a record; null when the modlist has none of that FormKey a link can take.</summary>
    /// <param name="form">The record.</param>
    /// <param name="takes">Mutagen's getter interface for the records the link takes.</param>
    public Task<string?> LabelAsync(FormKey form, Type takes) => Task.Run(() => Label(form, takes));

    private string? Label(FormKey form, Type takes)
    {
        // a record of a plugin that is not there needs no reading to rule out
        if (form.ModKey != ProjectRecords.Plugin && !Plugins.Contains(form.ModKey))
        {
            return null;
        }
        return Kinds(takes).Select(k => session.Catalog(k).Find(form)).FirstOrDefault(r => r is not null) is { } found ? LinkChoice.Of(found)
            : session.Records.PlacedKinds.Any(k => k.Getter.IsAssignableTo(takes)) && session.Records.Placed([form]).TryGetValue(form, out var placed)
                ? placed.Record.EditorID ?? placed.Kind.Label
            : null;
    }

    private IEnumerable<RecordKind> Kinds(Type takes) => session.Records.Kinds.Where(k => k.Getter.IsAssignableTo(takes));
}
