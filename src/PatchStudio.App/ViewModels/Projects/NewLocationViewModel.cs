// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Records;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>What a new location is called and where it sits, as the user gives it.</summary>
internal sealed class NewLocationViewModel : ReactiveObject
{
    private readonly HashSet<string> _taken;

    /// <param name="locations">Every location, the project's own included.</param>
    /// <param name="cells">How many cells it is for.</param>
    public NewLocationViewModel(IReadOnlyList<RecordSummary> locations, int cells)
    {
        _taken = locations.Select(l => l.EditorId).OfType<string>().ToHashSet(StringComparer.OrdinalIgnoreCase);
        Parents = [new LinkChoice(null, Strings.EditLinkNone), .. locations.Select(l => new LinkChoice(l.FormKey, LinkChoice.Of(l))).OrderBy(c => c.Label, StringComparer.CurrentCultureIgnoreCase)];
        Parent = Parents[0];
        Cells = cells == 0 ? null : string.Format(CultureInfo.CurrentCulture, Formats.NewLocationCells, cells);
    }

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

    public string Name
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    /// <summary>None, then every location.</summary>
    public IReadOnlyList<LinkChoice> Parents { get; }

    public LinkChoice? Parent
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value ?? Parents[0]);
    }

    /// <summary>Which cells it is for; null when it is for none.</summary>
    public string? Cells { get; }

    /// <summary>Why the editor ID cannot name it; null when it can.</summary>
    public string? Problem => EditorId.Trim() switch
    {
        "" => Strings.NewLocationEditorIdMissing,
        var id when !id.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') => Strings.NewLocationEditorIdInvalid,
        var id when _taken.Contains(id) => Strings.NewLocationEditorIdTaken,
        _ => null,
    };

    public bool CanCreate => Problem is null;

    /// <summary>The name given; null for none.</summary>
    public string? GivenName => Name.Trim() is { Length: > 0 } name ? name : null;

    public FormKey? GivenParent => Parent?.Form;
}
