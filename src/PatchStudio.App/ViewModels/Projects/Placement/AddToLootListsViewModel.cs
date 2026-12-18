// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive.Linq;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records.Placement;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects.Placement;

/// <summary>A new leveled list holding the selected items, and the broad loot lists to add it to at a level.</summary>
internal sealed class AddToLootListsViewModel : ReactiveObject, IDisposable
{
    private readonly HashSet<string> _existing;
    private readonly IDisposable _changes;

    /// <param name="lists">The broad lists, the most fed by mods first.</param>
    /// <param name="editorId">The new list's editor ID proposed.</param>
    /// <param name="existing">Every leveled list's editor ID, the project's own included.</param>
    public AddToLootListsViewModel(IReadOnlyList<LootList> lists, string editorId, IEnumerable<string> existing)
    {
        _existing = existing.ToHashSet(StringComparer.OrdinalIgnoreCase);
        Lists = [.. lists.Select(l => new LootListChoice(l))];
        EditorId = editorId;
        _changes = Lists.Select(l => l.WhenAnyValue(x => x.Tick).Select(_ => System.Reactive.Unit.Default))
            .Append(this.WhenAnyValue(x => x.EditorId, x => x.Level).Select(_ => System.Reactive.Unit.Default))
            .Merge()
            .Subscribe(_ => Check());
    }

    public IReadOnlyList<LootListChoice> Lists { get; }

    /// <summary>Says that no leveled list holds lists of the items' type; null when some do.</summary>
    public string? Empty => Lists.Count == 0 ? Strings.AddToLootListsEmpty : null;

    public string EditorId
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Level
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "1";

    /// <summary>Why the list cannot be made as it stands; null when it can.</summary>
    public string? Problem
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool CanCreate
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The editor ID, level and lists taken.</summary>
    public (string EditorId, short Level, IReadOnlyList<FormKey> Lists) Taken =>
        (EditorId.Trim(), Parsed() ?? 1, [.. Lists.Where(l => l.Tick).Select(l => l.List.List)]);

    public void Dispose() => _changes.Dispose();

    private short? Parsed() => short.TryParse(Level.Trim(), NumberStyles.Integer, CultureInfo.CurrentCulture, out var level) && level >= 1 ? level : null;

    private void Check()
    {
        Problem = EditorId.Trim() switch
        {
            "" => Strings.NewRecordEditorIdMissing,
            var id when !id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') => Strings.NewRecordEditorIdInvalid,
            var id when _existing.Contains(id) => Strings.NewRecordEditorIdTaken,
            _ when Parsed() is null => Formats.Format(Formats.DistributeBadNumber, Strings.DistributeLevel, short.MaxValue),
            _ => null,
        };
        CanCreate = Problem is null && Lists.Any(l => l.Tick);
    }
}
