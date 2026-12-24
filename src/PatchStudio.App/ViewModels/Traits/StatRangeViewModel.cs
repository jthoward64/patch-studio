// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using PatchStudio.Contract.Edits;
using PatchStudio.Core.Patching;
using PatchStudio.Resources;
using ReactiveUI.Reactive;

namespace PatchStudio.ViewModels.Traits;

/// <summary>The range one stat of the selected NPCs is rolled from, set by hand.</summary>
internal sealed class StatRangeViewModel : TypedField<(string Min, string Max, string Bias, string Mult, bool Rolled)>
{
    private readonly Func<StatRange?, Task<bool>> _commit;
    private StatRange? _shown;

    /// <param name="stat">The stat.</param>
    /// <param name="commit">Sets the range on the records, null taking back what was set by hand; false when none took it.</param>
    public StatRangeViewModel(NpcStat stat, Func<StatRange?, Task<bool>> commit)
        : base(RecordLabels.Stat(stat)) => (Stat, _commit) = (stat, commit);

    public NpcStat Stat { get; }

    public string Min
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Max
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Bias
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public string Mult
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = "";

    public bool Rolled
    {
        get;
        set => this.RaiseAndSetIfChanged(ref field, value);
    } = true;

    /// <summary>What the game rolls the stat from, installed ranges and every multiplier included, and what gives it; null when nothing gives it a range.</summary>
    public string? InGame
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <summary>The multipliers <see cref="InGame"/> includes; null when it is not one rolled range.</summary>
    public string? InGameTip
    {
        get;
        private set => this.RaiseAndSetIfChanged(ref field, value);
    }

    /// <inheritdoc />
    public override bool HasTyped => Typed != Texts(_shown);

    protected override (string Min, string Max, string Bias, string Mult, bool Rolled) Typed => (Min.Trim(), Max.Trim(), Bias.Trim(), Mult.Trim(), Rolled);

    /// <param name="applies">Whether an installed writer can give any selected record a range.</param>
    /// <param name="shown">The range they all hold; null when they differ or hold none.</param>
    /// <param name="mixed">Whether they differ.</param>
    public void Show(bool applies, StatRange? shown, bool mixed)
    {
        // what the user is typing stays until it is set
        if (!HasTyped)
        {
            Fill(shown);
        }
        (_shown, Applies, Mixed) = (shown, applies, mixed);
    }

    /// <param name="rolls">What the game rolls the stat from across the records, null for a record given no range.</param>
    public void ShowRolled(IReadOnlySet<StatRoll?> rolls)
    {
        var one = rolls.Count == 1 ? rolls.Single() : null;
        var text = rolls.Count > 1 ? Strings.TraitsMixed
            : one is null ? null
            : Punctuation.Qualified(
                one.Range.Enabled
                    ? Formats.Format(Formats.StatRollRange, RecordLabels.Number(one.Min), RecordLabels.Number(one.Max), RecordLabels.Number(one.Range.Bias))
                    : Strings.ChangeStatRangeOff,
                one.Filter?.ToString() ?? Strings.RulesProject);
        InGame = text is null ? null : Punctuation.Labeled(Strings.StatRollInGame, text);
        InGameTip = one is { Range.Enabled: true } ? Formats.Format(Formats.StatRollTip, RecordLabels.Number(one.Range.Mult), RecordLabels.Number(one.Scale)) : null;
    }

    private static (string, string, string, string, bool) Texts(StatRange? range) => range is null
        ? ("", "", "", "", true)
        : (RecordLabels.Number(range.Min), RecordLabels.Number(range.Max), RecordLabels.Number(range.Bias), RecordLabels.Number(range.Mult), range.Enabled);

    private void Fill(StatRange? range) => (Min, Max, Bias, Mult, Rolled) = Texts(range);

    protected override Task<bool> SetAsync((string Min, string Max, string Bias, string Mult, bool Rolled) typed) => _commit(Read(typed));

    protected override void Hold((string Min, string Max, string Bias, string Mult, bool Rolled) typed) => _shown = Read(typed);

    protected override void ShowHeld() => Fill(_shown);

    // no numbers typed takes the range back; a bias or multiplier left out is the framework's own
    private static StatRange? Read((string Min, string Max, string Bias, string Mult, bool Rolled) typed)
    {
        var (min, max, bias, mult, rolled) = typed;
        if (min.Length == 0 && max.Length == 0 && bias.Length == 0 && mult.Length == 0)
        {
            return null;
        }
        var defaults = new StatRange(0, 0);
        return new StatRange(
            NumberText.Read(min, Strings.StatRangeMin), NumberText.Read(max, Strings.StatRangeMax),
            bias.Length == 0 ? defaults.Bias : NumberText.Read(bias, Strings.StatRangeBias),
            mult.Length == 0 ? defaults.Mult : NumberText.Read(mult, Strings.StatRangeMult), rolled);
    }
}
