// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Previsibine;
using PatchStudio.ViewModels.Tools;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Previsibine;

/// <summary>Asks which cells a previs layer builds.</summary>
/// <param name="cells">What the layer builds so far.</param>
internal sealed class PrevisViewModel(PrevisCells cells) : ReactiveObject
{
    /// <summary>How the window was left.</summary>
    public SaveChoice Saving { get; init; } = new(adding: false);

    public PrevisCells Cells
    {
        get;
        set
        {
            this.RaiseAndSetIfChanged(ref field, value);
            this.RaisePropertyChanged(nameof(AllCells));
            this.RaisePropertyChanged(nameof(ProjectCells));
            this.RaisePropertyChanged(nameof(BrokenCells));
        }
    } = cells;

    public bool AllCells
    {
        get => Cells == PrevisCells.All;
        set
        {
            if (value)
            {
                Cells = PrevisCells.All;
            }
        }
    }

    public bool ProjectCells
    {
        get => Cells == PrevisCells.Project;
        set
        {
            if (value)
            {
                Cells = PrevisCells.Project;
            }
        }
    }

    public bool BrokenCells
    {
        get => Cells == PrevisCells.Broken;
        set
        {
            if (value)
            {
                Cells = PrevisCells.Broken;
            }
        }
    }
}
