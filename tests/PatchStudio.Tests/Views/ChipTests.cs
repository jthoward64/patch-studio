// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Automation;
using Avalonia.Controls;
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
}
