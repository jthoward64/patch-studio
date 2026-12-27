// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Globalization;
using System.Reactive.Threading.Tasks;
using PatchStudio.Contract.Edits;
using PatchStudio.ViewModels.Traits;
using Shouldly;

namespace PatchStudio.Tests.Traits;

public sealed class StatRangeRowTests
{
    [Fact]
    public Task TypedNumbersSetTheRangeWithTheFrameworksBiasAndMultiplierWhenLeftOutAndEmptyingThemTakesItBack() => Headless.Run(async () =>
    {
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        try
        {
            List<StatRange?> set = [];
            var row = new StatRangeViewModel(NpcStat.FireResist, range =>
            {
                set.Add(range);
                return Task.FromResult(true);
            });
            row.Show(true, new StatRange(-10, 25.5, 0.7, 2), false);
            (row.Label, row.Min, row.Max, row.Bias, row.Mult, row.Rolled).ShouldBe((Resources.Strings.StatFireResist, "-10", "25.5", "0.7", "2", true));

            await row.Commit.Execute().ToTask().ConfigureAwait(true);
            (row.Min, row.Max, row.Bias, row.Mult) = ("0", "40", "", "");
            await row.Commit.Execute().ToTask().ConfigureAwait(true);
            (row.Bias, row.Mult).ShouldBe(("0.5", "1"));
            row.Rolled = false;
            await row.Commit.Execute().ToTask().ConfigureAwait(true);
            (row.Min, row.Max, row.Bias, row.Mult) = ("", "", "", "");
            await row.Commit.Execute().ToTask().ConfigureAwait(true);

            set.ShouldBe([new StatRange(0, 40), new StatRange(0, 40, Enabled: false), null]);
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    });

    [Fact]
    public Task AMaximumThatIsNotANumberIsRefusedNamingItAndKeptForCorrecting() => Headless.Run(async () =>
    {
        var row = new StatRangeViewModel(NpcStat.Health, _ => throw new InvalidOperationException("nothing is set"));
        List<Exception> shown = [];
        using var errors = row.Commit.ThrownExceptions.Subscribe(shown.Add);
        row.Show(true, null, true);
        row.Placeholder.ShouldBe(Resources.Strings.TraitsMixed);

        (row.Min, row.Max) = ("50", "lots");
        var refused = await Should.ThrowAsync<FormatException>(row.Commit.Execute().ToTask()).ConfigureAwait(true);

        refused.Message.ShouldContain(Resources.Strings.StatRangeMax);
        await Ui.Until(() => shown.Count == 1, "the refusal to reach the panel's message").ConfigureAwait(true);
        row.Max.ShouldBe("lots");
    });

    [Fact]
    public Task ARangeNoRecordTookGoesBackToWhatTheyHold() => Headless.Run(async () =>
    {
        var row = new StatRangeViewModel(NpcStat.Scale, _ => Task.FromResult(false));
        row.Show(true, null, false);

        (row.Min, row.Max) = ("0.9", "1.1");
        await row.Commit.Execute().ToTask().ConfigureAwait(true);

        (row.Min, row.Max, row.Bias, row.Mult).ShouldBe(("", "", "", ""));
    });
}
