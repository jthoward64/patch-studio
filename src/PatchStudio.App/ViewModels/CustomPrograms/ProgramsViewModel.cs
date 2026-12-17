// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.ObjectModel;
using System.Reactive;
using System.Reactive.Linq;
using PatchStudio.Core.Settings;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.CustomPrograms;

/// <summary>The user's programs: added, changed, removed, and one picked to run.</summary>
internal sealed class ProgramsViewModel : ReactiveObject
{
    public ProgramsViewModel(IReadOnlyList<CustomProgram> programs)
    {
        Rows = [.. programs.Select(p => new ProgramRow(p))];
        Selected = Rows.FirstOrDefault();
        Add = ReactiveCommand.Create(() =>
        {
            var row = new ProgramRow(new("", "", ""));
            Rows.Add(row);
            Selected = row;
        });
        Remove = ReactiveCommand.Create(
            () =>
            {
                var at = Rows.IndexOf(Selected!);
                Rows.RemoveAt(at);
                Selected = Rows.ElementAtOrDefault(Math.Min(at, Rows.Count - 1));
            },
            this.WhenAnyValue(p => p.Selected).Select(s => s is not null));
    }

    public ObservableCollection<ProgramRow> Rows { get; }

    public ProgramRow? Selected
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(HasSelected));
        }
    }

    public bool HasSelected => Selected is not null;

    public ReactiveCommand<Unit, Unit> Add { get; }

    public ReactiveCommand<Unit, Unit> Remove { get; }

    /// <summary>What keeps them from being used; null when nothing does, or not yet checked.</summary>
    public string? Error
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The programs as set up.</summary>
    public IReadOnlyList<CustomProgram> Programs => [.. Rows.Select(r => r.Program)];

    /// <summary>Whether they can be kept, and the picked one run when asked for; <see cref="Error"/> tells why not.</summary>
    public bool Check(bool run)
    {
        var programs = Programs;
        Error = programs.Any(p => p.Name.Length == 0 || p.Path.Length == 0) ? Strings.ProgramsIncomplete
            : programs.GroupBy(p => p.Name, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1) is { } twice ? Formats.Format(Formats.ProgramsTwice, twice.Key)
            : !run ? null
            : Selected is not { Program: var picked } ? Strings.ProgramsNone
            : File.Exists(picked.Path) ? null
            : Formats.Format(Formats.ProgramGone, picked.Name, picked.Path);
        return Error is null;
    }
}
