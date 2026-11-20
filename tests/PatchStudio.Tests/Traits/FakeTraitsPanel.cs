// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;
using Avalonia.Controls;
using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.Tests.Traits;

/// <summary>The Traits panel for one armor and a fake patcher, shown in a window.</summary>
internal sealed class FakeTraitsPanel : IDisposable
{
    private readonly SkyrimMo2 _game;
    private readonly ReactiveCommand<IReadOnlyList<ProjectAction>, System.Reactive.Unit> _act;
    private readonly BehaviorSubject<TraitsTarget> _targets;
    private readonly TraitsTab _tab;

    private FakeTraitsPanel(
        SkyrimMo2 game, ReactiveCommand<IReadOnlyList<ProjectAction>, System.Reactive.Unit> act, BehaviorSubject<TraitsTarget> targets, TraitsTab tab, Window window, List<ProjectAction> acted)
    {
        _game = game;
        Acted = acted;
        _act = act;
        _targets = targets;
        _tab = tab;
        Window = window;
    }

    public Window Window { get; }

    public ViewModels.Traits.TraitsViewModel Traits => _tab.Traits;

    /// <summary>What the panel acted, in order.</summary>
    public List<ProjectAction> Acted { get; }

    public static async Task<FakeTraitsPanel> Show(FakePatcher patcher, double width = 800)
    {
        var game = new SkyrimMo2();
        game.Mod("Armory").Armors.AddNew("Cuirass");
        var modlist = game.Write();
        var session = await Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), new Project(modlist.Id, []), [patcher])).ConfigureAwait(true);
        var armor = session.Records.Kind("Armor");
        var row = new RecordRowViewModel(armor, session.Records.Catalog(armor).Records.Single(), new Dictionary<int, string>());
        List<ProjectAction> acted = [];
        var act = ReactiveCommand.Create<IReadOnlyList<ProjectAction>>(acted.AddRange);
        var targets = new BehaviorSubject<TraitsTarget>(new([row]));
        var icons = new IconFiles(_ => Task.FromResult<Core.Assets.Swf.SwfMovie?>(null), _ => Task.FromResult<string?>(null));
        var tab = new TraitsTab("Traits", Task.FromResult(session), targets, act, icons, _ => { });
        var window = new Window { Width = width, Height = 900, Content = new TraitsView { DataContext = tab.Traits } };
        window.Show();
        return new FakeTraitsPanel(game, act, targets, tab, window, acted);
    }

    public void Dispose()
    {
        Window.Close();
        _tab.Dispose();
        _targets.Dispose();
        _act.Dispose();
        _game.Dispose();
    }
}
