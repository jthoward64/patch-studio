// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using PatchStudio.Views.Controls;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class ChipTests
{
    [Fact]
    public Task OffersRemovingWhatEveryRecordHasAndGivingWhatSomeLackEachWithItsOwnCommand() => Headless.Run(() =>
    {
        var ran = new List<object?>();
        var remove = ReactiveCommand.Create<object?>(p => ran.Add(("remove", p)));
        var give = ReactiveCommand.Create<object?>(p => ran.Add(("give", p)));
        Chip Chip(bool partial) => new()
        {
            Content = "Body",
            IsPartial = partial,
            RemoveCommand = remove,
            RemoveParameter = 1,
            RemoveName = "Remove Body",
            GiveCommand = give,
            GiveParameter = 2,
            GiveName = "Give Body",
        };
        var (whole, part) = (Chip(false), Chip(true));
        var window = new Window { Content = new StackPanel { Children = { whole, part } } };
        window.Show();
        Button Shown(Chip chip) => chip.GetVisualDescendants().OfType<Button>().Single(b => b.IsVisible);

        Shown(whole).Content.ShouldBe("×");
        AutomationProperties.GetName(Shown(whole)).ShouldBe("Remove Body");
        ToolTip.GetTip(Shown(whole)).ShouldBe("Remove Body");
        Shown(part).Content.ShouldBe("+");
        AutomationProperties.GetName(Shown(part)).ShouldBe("Give Body");
        Shown(whole).Command!.Execute(Shown(whole).CommandParameter);
        Shown(part).Command!.Execute(Shown(part).CommandParameter);

        ran.ShouldBe([("remove", (object?)1), ("give", (object?)2)]);
        window.Close();
        return Task.CompletedTask;
    });

    [Fact]
    public Task TintsWhatTheProjectPutThereOutlinesWhatSomeRecordsLackAndMarksWhatWasTakenOutInDanger() => Headless.Run(() =>
    {
        Chip Chip(bool partial, params string[] tones)
        {
            var chip = new Chip { Content = "Body", IsPartial = partial };
            chip.Classes.AddRange(tones);
            return chip;
        }
        var (plain, own, partial, removed) = (Chip(false), Chip(false, "own"), Chip(true), Chip(true, "removed"));
        var window = new Window { Content = new StackPanel { Children = { plain, own, partial, removed } } };
        window.Show();
        object Resource(string key) => window.TryFindResource(key, window.ActualThemeVariant, out var found) ? found! : throw new KeyNotFoundException(key);
        static Border Frame(Chip chip) => chip.GetVisualDescendants().OfType<Border>().First();

        Frame(own).Background.ShouldBeSameAs(Resource("RowEdited"));
        Frame(own).BorderBrush.ShouldBe(Brushes.Transparent);
        Frame(partial).BorderBrush.ShouldBeSameAs(Resource("TextWarning"));
        Frame(removed).Background.ShouldBeSameAs(Resource("SemiColorDangerLight"));
        Frame(removed).BorderBrush.ShouldBeSameAs(Resource("TextDanger"));
        Frame(plain).Background.ShouldBeSameAs(Resource("SemiColorFill2"));
        // the outline is there, unseen, on every chip, so one gaining it does not grow
        Frame(plain).BorderThickness.ShouldBe(Frame(partial).BorderThickness);
        window.Close();
        return Task.CompletedTask;
    });
}
