// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Mutagen.Bethesda.Plugins;
using PatchStudio.Core.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Projects;

/// <summary>The flags a tab's records can carry, one at a time, as one strip of buttons.</summary>
/// <param name="act">Records project actions as one undo step.</param>
internal sealed class FlagStripViewModel(Action<IReadOnlyList<ProjectAction>> act) : ReactiveObject
{
    private IReadOnlyList<FormKey> _records = [];

    public IReadOnlyList<FlagChoice> Choices { get; } = [.. Enum.GetValues<FlagKind>().Where(f => f != FlagKind.None).Select(f => new FlagChoice(f, act))];

    /// <summary>Whether there are records to flag.</summary>
    public bool HasRecords
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <param name="flags">The records shown and the flag each carries.</param>
    public void Show(IReadOnlyList<(FormKey Record, FlagKind Flag)> flags)
    {
        _records = [.. flags.Select(f => f.Record)];
        HasRecords = _records.Count > 0;
        foreach (var choice in Choices)
        {
            var carrying = flags.Count(f => f.Flag == choice.Flag);
            choice.Show(_records, carrying > 0 && carrying == flags.Count, carrying > 0);
        }
    }
}

/// <summary>One flag; choosing it sets it on the records, and unchoosing it clears theirs.</summary>
/// <param name="flag">The flag.</param>
/// <param name="act">Records project actions as one undo step.</param>
internal sealed class FlagChoice(FlagKind flag, Action<IReadOnlyList<ProjectAction>> act) : ReactiveObject
{
    private IReadOnlyList<FormKey> _records = [];
    private bool _chosen;

    public FlagKind Flag { get; } = flag;

    public string Name { get; } = FlagNames.Of(flag);

    /// <summary>Whether some of the records carry it and others do not.</summary>
    public bool IsPartial
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    public bool IsChosen
    {
        get => _chosen;
        set
        {
            if (value != _chosen && _records.Count > 0)
            {
                act([new SetFlag(value ? Flag : FlagKind.None, _records)]);
            }
        }
    }

    /// <summary>Shows whether the records carry it, a button pressed or not pressed by hand going back to that.</summary>
    /// <param name="records">The records.</param>
    /// <param name="chosen">Whether every one carries it.</param>
    /// <param name="partly">Whether any carries it.</param>
    public void Show(IReadOnlyList<FormKey> records, bool chosen, bool partly)
    {
        (_records, _chosen, IsPartial) = (records, chosen, partly && !chosen);
        this.RaisePropertyChanged(nameof(IsChosen));
    }
}
