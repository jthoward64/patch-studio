// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using PatchStudio.Resources;
using PatchStudio.Settings;
using PatchStudio.ViewModels.Settings;
using ReactiveUI.Reactive;
using Shouldly;

namespace PatchStudio.Tests.Settings;

public sealed class SettingsViewModelTests
{
    [Theory]
    [InlineData(null, false, true)]
    [InlineData(false, true, true)]
    [InlineData(true, true, false)]
    public Task ClosingWithChangesNotAppliedAsksWhetherToApplyThem(bool? answer, bool closes, bool reopensAfter) => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var path = tree.Path("gui.xml");
        var general = new GeneralViewModel(GuiSettings.Load(path));
        using var settings = new SettingsViewModel([general]);
        string? asked = null;
        settings.AskToApply.RegisterHandler(context =>
        {
            asked = context.Input;
            context.SetOutput(answer);
        });

        (await settings.ResolveUnappliedAsync().ConfigureAwait(true)).ShouldBeTrue();
        asked.ShouldBeNull();
        general.ReopenLastProject = false;
        settings.IsDirty.ShouldBeTrue();

        (await settings.ResolveUnappliedAsync().ConfigureAwait(true)).ShouldBe(closes);
        asked.ShouldBe(Strings.SettingsUnapplied);
        GuiSettings.Load(path).ReopenLastProject.ShouldBe(reopensAfter);
    });

    [Fact]
    public Task APageThatCannotApplyIsShownWithWhyAndKeepsTheDialogOpen() => Headless.Run(async () =>
    {
        using var tree = new TempTree();
        var general = new GeneralViewModel(GuiSettings.Load(tree.Path("gui.xml")));
        var failing = new FailingPage();
        using var settings = new SettingsViewModel([general, failing]);
        general.ReopenLastProject = false;
        failing.IsDirty = true;

        (await settings.Ok.Execute().ToTask().ConfigureAwait(true)).ShouldBeFalse();

        settings.Selected.ShouldBe(failing);
        settings.Error.ShouldBe(FailingPage.Why);
        general.IsDirty.ShouldBeFalse();
        settings.IsDirty.ShouldBeTrue();
    });

    private sealed class FailingPage : ReactiveObject, ISettingsPage
    {
        public const string Why = "incomplete";

        public string Title => "Failing";

        public bool IsDirty
        {
            get;
            set => this.RaiseAndSetIfChanged(ref field, value);
        }

        public string? Apply() => Why;
    }
}
