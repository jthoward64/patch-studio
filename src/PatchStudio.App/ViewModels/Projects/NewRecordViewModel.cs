// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What a new record is called and links to, as the user gives it.</summary>
/// <param name="kind">Its type.</param>
/// <param name="existing">Every record of the type, the project's own included.</param>
/// <param name="links">The links its type is patched through, each with what it can hold.</param>
/// <param name="cells">How many cells it is for.</param>
internal sealed class NewRecordViewModel(RecordKind kind, IReadOnlyList<RecordSummary> existing, IReadOnlyList<NewRecordLink> links, int cells) : ReactiveObject
{
    private readonly HashSet<string> _taken = existing.Select(r => r.EditorId).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);

    public RecordKind Kind => kind;

    public string Title => Formats.Format(Formats.NewRecordTitle, Kind.Label);

    public string EditorId
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(Problem));
            this.RaisePropertyChanged(nameof(CanCreate));
        }
    } = "";

    /// <summary>Its name, asked only of a type that takes one.</summary>
    public string Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public IReadOnlyList<NewRecordLink> Links => links;

    /// <summary>Which cells it is for; null when it is for none.</summary>
    public string? Cells { get; } = cells == 0 ? null : string.Format(CultureInfo.CurrentCulture, Formats.NewLocationCells, cells);

    /// <summary>Why the editor ID cannot name it; null when it can.</summary>
    public string? Problem => EditorId.Trim() switch
    {
        "" => Strings.NewRecordEditorIdMissing,
        var id when !id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') => Strings.NewRecordEditorIdInvalid,
        var id when _taken.Contains(id) => Strings.NewRecordEditorIdTaken,
        _ => null,
    };

    public bool CanCreate => Problem is null;

    /// <summary>The name given; null for none, or for a type that takes none.</summary>
    public string? GivenName => Kind.Named && Name.Trim() is { Length: > 0 } name ? name : null;

    /// <summary>The links picked.</summary>
    public IReadOnlyDictionary<RecordLink, FormKey> GivenLinks => Links.Where(l => l.Picked?.Form is not null).ToDictionary(l => l.Link, l => l.Picked!.Form!.Value);
}
