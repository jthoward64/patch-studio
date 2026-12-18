// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.VisualTree;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class NoticeListWindowTests
{
    [Fact]
    public Task AGroupShowsItsHelpPageAndFoldedLinesAndAPlainLineOnlyItself() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var window = new NoticeListWindow(new NoticeList("Title", "Intro", [
            new NoticeRow("plain"),
            new NoticeRow("Deleted reference (error): 2", "Clean them.", new Uri("https://dyndolod.info/Messages/Deleted-Reference"), ["one", "two"]),
        ])
        { Link = new("Open Summary", new Uri("file:///s/index.html")) });
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<Expander>().Count() == 2, "both rows").ConfigureAwait(true);
        var rows = window.GetVisualDescendants().OfType<StackPanel>().Where(p => p.DataContext is NoticeRow && p.Parent is ContentPresenter).ToList();
        static string[] Shown(StackPanel row) => [.. row.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible)
            .Select(c => c switch { SelectableTextBlock t => t.Text, Button b => b.Content as string, Expander e => e.Header as string, _ => null }).OfType<string>()];

        Shown(rows[0]).ShouldBe(["plain"]);
        Shown(rows[1]).ShouldBe(["Deleted reference (error): 2", "Clean them.", Strings.NoticeOpenPage, Strings.NoticeDetails]);
        var details = rows[1].GetVisualDescendants().OfType<Expander>().Single();
        details.IsExpanded = true;
        await Ui.Until(() => details.GetVisualDescendants().OfType<SelectableTextBlock>().Count() == 2, "the folded lines").ConfigureAwait(true);
        details.GetVisualDescendants().OfType<SelectableTextBlock>().Select(t => t.Text).ShouldBe(["one", "two"]);
        window.GetVisualDescendants().OfType<Button>().Where(b => b.IsEffectivelyVisible && b.DataContext is not NoticeRow).Select(b => b.Content).ShouldBe(["Open Summary", Strings.ExportClose]);
        window.Close();
    });

    [Fact]
    public Task ARunShowsEachPartUnderItsNameWithItsNoticesAndTheirRows() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        var window = new NoticeListWindow(new NoticeList("Run", "What the run left", [], [
            new NoticeSection("Terrain", [new NoticeList("Terrain notes", "Terrain intro", ["odd dirt"])]),
            new NoticeSection("Grass", [
                new NoticeList("Modlist Changed", "Changed intro", ["a mod"]),
                new NoticeList("Grass notes", "Grass intro", [new NoticeRow("odd grass", "Look at it.", new Uri("https://dyndolod.info/Messages"))])
                {
                    Link = new NoticeLink("Open Summary", new Uri("file:///summary.html")),
                },
            ]),
        ]));
        window.Show();
        await Ui.Until(() => window.GetVisualDescendants().OfType<SelectableTextBlock>().Any(t => t.Text == "odd grass"), "the last row").ConfigureAwait(true);

        window.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible)
            .OfType<TextBlock>().Select(t => t.Text)
            .ShouldBe(["What the run left", Strings.ExportClose, "Terrain", "Terrain notes", "Terrain intro", "odd dirt", "Grass", "Modlist Changed", "Changed intro", "a mod",
                "Grass notes", "Grass intro", "odd grass", "Look at it.", Strings.NoticeOpenPage, "Open Summary"]);
        errors.Logged.ShouldBeEmpty();
        window.Close();
    });
}
