// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using System.Reactive.Linq;
using System.Reactive.Subjects;
using Mutagen.Bethesda;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Previews;
using PatchStudio.ViewModels.Projects;
using ReactiveUI.Reactive;

namespace PatchStudio.Tests.Traits;

/// <summary>A Traits tab over armors, its first Recipe holding on one of them until released, each of its two Recipes noting the armors it is asked about.</summary>
internal sealed class GatedTraitsTab : IDisposable
{
    private readonly SkyrimMo2 _game = new();
    private readonly ManualResetEventSlim _release = new();
    private readonly SemaphoreSlim _held = new(0);
    private readonly SemaphoreSlim _returned = new(0);
    private readonly Subject<TraitsTarget> _targets = new();
    private readonly ReactiveCommand<IReadOnlyList<ProjectAction>, System.Reactive.Unit> _act = ReactiveCommand.Create<IReadOnlyList<ProjectAction>>(_ => { });
    private readonly ReactiveCommand<Func<ProjectSession, IReadOnlyList<ProjectAction>>, System.Reactive.Unit> _plan =
        ReactiveCommand.Create<Func<ProjectSession, IReadOnlyList<ProjectAction>>>(_ => { });
    private RecordKind _armor = null!;
    private Dictionary<string, RecordRowViewModel> _rows = [];

    private GatedTraitsTab()
    {
    }

    public TraitsTab Tab { get; private set; } = null!;

    /// <summary>Whether reading anything of the project fails from now on.</summary>
    public bool Fails { get; set; }

    /// <summary>The armors the first Recipe was asked about, by editor ID.</summary>
    public ConcurrentQueue<string> Asked { get; } = [];

    /// <summary>The armors the second Recipe, asked after the first, was asked about.</summary>
    public ConcurrentQueue<string> AskedAfter { get; } = [];

    /// <param name="held">The armor the Recipe holds on.</param>
    /// <param name="armors">Every armor, by editor ID.</param>
    public static Task<GatedTraitsTab> Open(string held, params string[] armors) => Open(held, armors, []);

    /// <summary>A tab that starts on some of the armors, as a kept tab does, before any is selected.</summary>
    /// <param name="held">The armor the Recipe holds on.</param>
    /// <param name="armors">Every armor, by editor ID.</param>
    /// <param name="first">The armors the tab starts on.</param>
    public static async Task<GatedTraitsTab> Open(string held, IReadOnlyList<string> armors, IReadOnlyList<string> first)
    {
        var gated = new GatedTraitsTab();
        var armory = gated._game.Mod("Armory");
        foreach (var id in armors)
        {
            armory.Armors.AddNew(id);
        }
        var recipe = new FakeRecipe("gated", r =>
        {
            gated.Asked.Enqueue(r.EditorId!);
            if (r.EditorId == held)
            {
                gated._held.Release();
                gated._release.Wait();
                gated._returned.Release();
            }
            return ["p:tag"];
        });
        var after = new FakeRecipe("after", r =>
        {
            gated.AskedAfter.Enqueue(r.EditorId!);
            return [];
        });
        var modlist = gated._game.Write();
        var session = Task.Run(() => new ProjectSession(GameData.Load(modlist.Open().Source), Project.Of([]), gated._game.Tree.Path("project"), [new FakePatcher("p", [new FakeTrait("tag", _ => [])], [recipe, after])]));
        var opened = await session.ConfigureAwait(true);
        gated._armor = opened.Records.Kinds.Single(k => k.Name == "Armor");
        gated._rows = opened.Records.Catalog(gated._armor).Records.ToDictionary(r => r.EditorId!, r => new RecordRowViewModel(gated._armor, r, new Dictionary<int, string>()));
        var icons = new IconFiles(_ => Task.FromResult<Core.Assets.Swf.SwfMovie?>(null), _ => Task.FromResult<Svg.SvgPicture?>(null));
        var targets = first.Count == 0 ? gated._targets : gated._targets.StartWith(gated.Target(first));
        gated.Tab = new TraitsTab("Traits", () => gated.Fails ? Task.FromException<ProjectSession>(new InvalidOperationException("unreadable")) : session, targets, gated._act, gated._plan, icons, _ => { }, new ViewModels.Traits.Folds(), Projects.TestFilters.Presets());
        return gated;
    }

    /// <summary>Selects the armors, by editor ID.</summary>
    public void Show(params string[] armors) => _targets.OnNext(Target(armors));

    /// <returns>Whether the Recipe reached the held armor within 20 seconds.</returns>
    public Task<bool> Holding() => _held.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

    public void Release() => _release.Set();

    /// <returns>Whether the held armor's Recipe returned within 20 seconds of its release.</returns>
    public Task<bool> Returned() => _returned.WaitAsync(TimeSpan.FromSeconds(20), TestContext.Current.CancellationToken);

    public void Dispose()
    {
        Tab.Dispose();
        _targets.Dispose();
        _act.Dispose();
        _plan.Dispose();
        _release.Set();
        _release.Dispose();
        _held.Dispose();
        _returned.Dispose();
        _game.Dispose();
    }

    private TraitsTarget Target(IEnumerable<string> armors) => new([.. armors.Select(id => _rows[id])]);
}
