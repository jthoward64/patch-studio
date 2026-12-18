// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Subjects;
using Avalonia.Controls;
using Avalonia.Styling;
using Mutagen.Bethesda;
using PatchStudio.Contract;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;
using PatchStudio.Views.Traits;
using ReactiveUI.Reactive;

namespace PatchStudio.Tests.Traits;

/// <summary>The Traits panel for one armor and the given patchers, shown in a window.</summary>
internal sealed class TraitsWindow : IDisposable
{
    private readonly SkyrimMo2 _game;
    private readonly ReactiveCommand<IReadOnlyList<ProjectAction>, System.Reactive.Unit> _act;
    private readonly ReactiveCommand<Func<ProjectSession, IReadOnlyList<ProjectAction>>, System.Reactive.Unit> _plan;
    private readonly BehaviorSubject<TraitsTarget> _targets;
    private readonly TraitsTab _tab;

    private TraitsWindow(
        SkyrimMo2 game,
        ReactiveCommand<IReadOnlyList<ProjectAction>, System.Reactive.Unit> act,
        ReactiveCommand<Func<ProjectSession, IReadOnlyList<ProjectAction>>, System.Reactive.Unit> plan,
        BehaviorSubject<TraitsTarget> targets,
        TraitsTab tab,
        Window window,
        List<ProjectAction> acted)
    {
        _plan = plan;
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

    public static Task<TraitsWindow> Show(FakePatcher patcher, double width = 800) => Show([patcher], width: width);

    public static async Task<TraitsWindow> Show(
        IReadOnlyList<IPatcher> patchers, SessionOptions? options = null, double width = 800, double height = 900, ThemeVariant? theme = null, IReadOnlyList<string>? applied = null,
        Action<Mutagen.Bethesda.Skyrim.Armor>? shape = null, IReadOnlyList<string>? keywords = null)
    {
        var game = new SkyrimMo2([.. keywords ?? []]);
        var made = game.Mod("Armory").Armors.AddNew("Cuirass");
        shape?.Invoke(made);
        var cuirass = made.FormKey;
        var modlist = game.Write();
        var session = await Task.Run(() =>
        {
            var session = new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), game.Tree.Path("project"), patchers, options: options);
            session.Do([.. (applied ?? []).Select(t => new ApplyTrait(t, [cuirass]))]);
            return session;
        }).ConfigureAwait(true);
        var armor = session.Records.Kind("Armor");
        var row = new RecordRowViewModel(armor, session.Records.Catalog(armor).Records.Single(), new Dictionary<int, string>());
        List<ProjectAction> acted = [];
        var act = ReactiveCommand.Create<IReadOnlyList<ProjectAction>>(acted.AddRange);
        var plan = ReactiveCommand.Create<Func<ProjectSession, IReadOnlyList<ProjectAction>>>(p => acted.AddRange(p(session)));
        var targets = new BehaviorSubject<TraitsTarget>(new([row]));
        var icons = new IconFiles(_ => Task.FromResult<Core.Assets.Swf.SwfMovie?>(null), _ => Task.FromResult<string?>(null));
        var tab = new TraitsTab("Traits", () => Task.FromResult(session), targets, act, plan, icons, _ => { }, new ViewModels.Traits.Folds(), PatchStudio.Settings.UserPresets.Load(Path.Combine(Path.GetTempPath(), "patchstudio-presets-" + Guid.NewGuid().ToString("N"), "presets.xml")));
        var window = new Window { Width = width, Height = height, RequestedThemeVariant = theme, Content = new TraitsView { DataContext = tab.Traits } };
        window.Show();
        return new TraitsWindow(game, act, plan, targets, tab, window, acted);
    }

    public void Dispose()
    {
        Window.Close();
        _tab.Dispose();
        _targets.Dispose();
        _act.Dispose();
        _plan.Dispose();
        _game.Dispose();
    }
}
