// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using PatchStudio.Resources;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Views;

public sealed class SuggestionClashesWindowTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public Task ListsEachClashAndAnswersWhetherToFlag(bool flag) => Headless.Run(async () =>
    {
        using var errors = BindingErrors.Capture();
        var owner = new Window();
        owner.Show();
        var window = new SuggestionClashesWindow(["Top: covered and exposed clash, so neither was applied", "Cape: warm and cold clash, so neither was applied"]);

        var answer = window.ShowDialog<bool>(owner);
        await Ui.Until(() => window.GetVisualDescendants().OfType<SelectableTextBlock>().Count() == 2, "both clashes listed").ConfigureAwait(true);
        window.GetVisualDescendants().OfType<SelectableTextBlock>().Select(t => t.Text)
            .ShouldBe(["Top: covered and exposed clash, so neither was applied", "Cape: warm and cold clash, so neither was applied"]);
        var pressed = flag ? Strings.SuggestionClashesFlag : Strings.ExportClose;
        window.GetVisualDescendants().OfType<Button>().Single(b => Equals(b.Content, pressed)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        (await answer.ConfigureAwait(true)).ShouldBe(flag);
        owner.Close();
        errors.Logged.ShouldBeEmpty();
    });
}
