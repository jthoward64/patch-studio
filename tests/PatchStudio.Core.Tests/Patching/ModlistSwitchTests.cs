// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Runtime.CompilerServices;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Contract.Projects;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

/// <summary>An open project moving to its modlist read again, with what the user did to it.</summary>
public sealed class ModlistSwitchTests
{
    private const string Profile = $"{TestAmethyst.Skyrim}/profiles/P";
    private static readonly FormKey Boots = new(ModKey.FromFileName("Base.esm"), 0x800);
    private static readonly FormKey Gloves = new(ModKey.FromFileName("A.esp"), 0x800);
    private static readonly FormKey Hat = new(ModKey.FromFileName("B.esp"), 0x800);

    [Fact]
    public void NothingIsOpenedWhileTheModlistIsTheSame()
    {
        using var list = new Modlist();
        var session = list.Open();
        session.Do([Named(Boots, "Mine")]);

        ModlistSwitch.Prepare(session, list.Now, new Unexpected<OpenStage>(), TestContext.Current.CancellationToken).ShouldBeNull();
    }

    [Fact]
    public void EditsUndoAndRedoCarryOnOverTheModlistAsItIsNow()
    {
        using var list = new Modlist();
        var session = list.Open();
        session.Do([Named(Boots, "First")]);
        session.Do([Named(Gloves, "Second")]);
        session.Do([Named(Hat, "Third")]);
        session.Undo();
        var (step, before, version) = (session.LatestStep, session.Project, session.EditVersion);

        list.Plugin("Base.esm", "Changed");
        list.Plugin("New.esp", "Scarf");
        list.Loads("*Base.esm\n*B.esp\n*A.esp\n*New.esp\n");
        list.Tree.File($"{Profile}/mods/Extra/meshes/a.nif", "replaced");
        list.Order = "+Base\n+Extra\n";
        var moved = Moved(session, list);

        moved.Changes.ShouldSatisfyAllConditions(
            c => c.ModsMoved.ShouldBeTrue(), c => c.PluginsMoved.ShouldBeTrue(),
            c => c.Plugins.ShouldBe([ModKey.FromFileName("Base.esm"), ModKey.FromFileName("New.esp")], ignoreOrder: true), c => c.Files.ShouldBe(["meshes/a.nif"]));
        moved.Gone.ShouldBeEmpty();
        var next = moved.Next;
        next.Project.ShouldBeSameAs(before);
        next.Folder.ShouldBe(session.Folder);
        next.EditVersion.ShouldBeGreaterThan(version);
        next.Resolved([Boots]).Single().Name.ShouldBe("Changed");
        next.Catalog(next.Records.Kind("Armor")).Records.Select(r => r.Plugin.FileName.String).ShouldBe(["Base.esm", "B.esp", "A.esp", "New.esp"], ignoreOrder: true);
        Text(next, "meshes/a.nif").ShouldBe("base");

        next.LatestStep.ShouldBeSameAs(step);
        Names(next).ShouldBe([(Boots, "First"), (Gloves, "Second")], ignoreOrder: true);
        next.Redo();
        Names(next).ShouldContain((Hat, "Third"));
        next.Undo();
        next.UndoStep(step!).ShouldBeTrue();
        Names(next).ShouldBe([(Boots, "First")]);
        next.Undo();
        (Names(next).Count, next.CanUndo, next.CanRedo).ShouldBe((0, false, true));
        ModlistSwitch.Prepare(next, list.Now, cancel: TestContext.Current.CancellationToken).ShouldBeNull();
    }

    [Fact]
    public void EditsOnAPluginSwitchedOffAreKeptAndReportedAsOnOpeningAndWorkAgainOnceItIsBack()
    {
        using var list = new Modlist();
        var session = list.Open();
        session.Do([Named(Boots, "Mine"), Named(Gloves, "Gone for now")]);

        list.Loads("*Base.esm\nA.esp\n*B.esp\n");
        var off = Moved(session, list);

        off.Gone.ShouldBe([Gloves]);
        off.Next.Project.ShouldBeSameAs(session.Project);
        var opened = list.Open(session.Project);
        off.Next.Replay.Problems.ShouldBe(opened.Replay.Problems);
        Names(off.Next).ShouldBe(Names(opened), ignoreOrder: true);
        Names(off.Next).ShouldNotContain((Gloves, "Gone for now"));

        list.Loads("*Base.esm\n*A.esp\n*B.esp\n");
        var back = Moved(off.Next, list);
        back.Gone.ShouldBeEmpty();
        back.Next.Replay.Problems.ShouldBeEmpty();
        Names(back.Next).ShouldContain((Gloves, "Gone for now"));
    }

    [Fact]
    public void AModSwitchedOffTakesItsPluginAndFilesWithIt()
    {
        using var list = new Modlist();
        var session = list.Open();
        session.Do([Named(Boots, "Mine")]);
        Text(session, "meshes/a.nif").ShouldBe("extra");

        list.Order = "-Extra\n+Base\n";
        list.Loads("*Base.esm\n*A.esp\n");
        var next = Moved(session, list).Next;

        Text(next, "meshes/a.nif").ShouldBe("base");
        next.Modlist.Data.LoadOrder.Active.Select(p => p.ModKey.FileName.String).ShouldBe(["Base.esm", "A.esp"]);
        Names(next).ShouldBe([(Boots, "Mine")]);
    }

    [Fact]
    public void AnEnabledPluginTheEditsNeedThatNoLongerLoadsIsRefusedAndOneTheyDoNotNeedIsNot()
    {
        using var list = new Modlist();
        var session = list.Open();
        session.Do([Named(Gloves, "Mine")]);

        File.Delete(list.Tree.Path($"{Profile}/mods/Base/A.esp"));
        Refused<NeededPluginNotLoading>(session, list).Plugin.ShouldSatisfyAllConditions(
            p => p.ModKey.ShouldBe(Gloves.ModKey), p => p.Problem.ShouldBe(PluginProblem.Missing));
        list.Plugin("A.esp", "Gloves", master: "Gone.esm");
        Refused<NeededPluginNotLoading>(session, list).Plugin.Problem.ShouldBe(PluginProblem.MasterNotLoaded);
        list.Tree.File($"{Profile}/mods/Base/A.esp", "half a plugin");
        Refused<NeededPluginNotLoading>(session, list).Plugin.Problem.ShouldBe(PluginProblem.Unreadable);

        session.Undo();
        session.Do([Named(Boots, "Still works")]);
        Names(session).ShouldBe([(Boots, "Still works")]);
        Names(Moved(session, list).Next).ShouldBe([(Boots, "Still works")]);
    }

    [Fact]
    public void AModlistThatCannotBeReadLeavesTheSessionWorking()
    {
        using var list = new Modlist();
        var session = list.Open();
        session.Do([Named(Boots, "Mine")]);

        Should.Throw<IOException>(() => ModlistSwitch.Prepare(session, () => throw new IOException("the manager holds it"), cancel: TestContext.Current.CancellationToken));
        list.Plugin("Base.esm", "Changed");
        using var stopped = new CancellationTokenSource();
        Should.Throw<OperationCanceledException>(() => ModlistSwitch.Prepare(session, list.Now, new Stopping(stopped), stopped.Token));

        session.Undo();
        session.Redo();
        Names(session).ShouldBe([(Boots, "Mine")]);
        Names(Moved(session, list).Next).ShouldBe([(Boots, "Mine")]);
    }

    [Fact]
    public void AModlistStillBeingWrittenIsReadAgainUntilItStaysAndRefusedWhenItNeverDoes()
    {
        using var list = new Modlist();
        var session = list.Open();
        session.Do([Named(Boots, "Mine")]);
        var reads = 0;
        DataSource Writing(int until)
        {
            if (++reads <= until)
            {
                // a size of its own each time, as Windows can give writes this close the same time
                list.Plugin("Base.esm", $"Written {new string('!', reads)}");
            }
            return list.Now();
        }

        var settled = ModlistSwitch.Prepare(session, () => Writing(2), cancel: TestContext.Current.CancellationToken).ShouldNotBeNull();
        settled.Next.Resolved([Boots]).Single().Name.ShouldBe("Written !!");
        settled.Next.Close();

        reads = 0;
        Should.Throw<ProblemException>(() => ModlistSwitch.Prepare(session, () => Writing(int.MaxValue), cancel: TestContext.Current.CancellationToken))
            .Problem.ShouldBeOfType<ModlistStillChanging>();
        Names(session).ShouldBe([(Boots, "Mine")]);
    }

    [Fact]
    public void WhatWasDoneWhileTheNextSessionOpenedGoesWithItAndTheOldOneTakesNothingAfterButPlacesFormsThere()
    {
        using var list = new Modlist();
        var session = list.Open();
        session.Do([Named(Boots, "Before")]);
        list.Plugin("New.esp", "Scarf");
        list.Loads("*Base.esm\n*A.esp\n*B.esp\n*New.esp\n");
        var ready = ModlistSwitch.Prepare(session, list.Now, cancel: TestContext.Current.CancellationToken).ShouldNotBeNull();

        session.Do([Named(Gloves, "Meanwhile")]);
        session.HandOver(ready.Next);

        Names(ready.Next).ShouldBe([(Boots, "Before"), (Gloves, "Meanwhile")], ignoreOrder: true);
        Should.Throw<InvalidOperationException>(() => session.Do([Named(Hat, "Too late")]));
        Should.Throw<InvalidOperationException>(() => session.Undo());
        var placed = 0;
        ready.Next.Kept += (_, _) => placed++;
        session.Keep(IdRegistry.Empty with { Records = new Dictionary<uint, PartId> { [0x800] = new(0, 0x801) } });
        (placed, ready.Next.Project.Ids.Records[0x800]).ShouldBe((1, new PartId(0, 0x801)));
        ready.Next.Undo();
        Names(ready.Next).ShouldBe([(Boots, "Before")]);
    }

    [Fact]
    public void LayersKeepTheirFilesAlsoOnesOnlyUndoOrRedoBringsBack()
    {
        using var list = new Modlist();
        var session = list.Open();
        session.Generate("kept", RunFiles.Step(RunFiles.Made(session.LayerRoot, ("textures/kept.dds", "kept"))));
        session.Generate("undone", RunFiles.Step(RunFiles.Made(session.LayerRoot, ("textures/undone.dds", "undone"))));
        session.Undo();

        list.Plugin("Base.esm", "Changed");
        var next = Moved(session, list).Next;

        next.Project.Layers.Single(l => l.Id == "kept").Files.Texts()["textures/kept.dds"].ShouldBe("kept");
        next.Redo();
        next.Project.Layers.Single(l => l.Id == "undone").Files.Texts()["textures/undone.dds"].ShouldBe("undone");
        Directory.GetDirectories(session.LayerRoot).Length.ShouldBe(2);
        next.Close();
        Directory.GetDirectories(session.LayerRoot).ShouldBeEmpty();
    }

    [Fact]
    public void ARunBeforeTheSwitchIsStaleAfterItAndOneAfterItIsFreshAlsoOnceSavedAndOpenedAgain()
    {
        using var list = new Modlist();
        var session = list.Open();
        Run(session, "before");
        list.Plugin("Base.esm", "Changed");
        Run(session, "late");

        var next = Moved(session, list).Next;
        Run(next, "after");

        ProjectFolder.Create(list.Tree.Path("Saved"), next.Project);
        var opened = list.Open(ProjectFolder.Load(list.Tree.Path("Saved")).Unwrap().Project);
        foreach (var on in new[] { next, opened })
        {
            on.StalenessOf("before").Reasons.ShouldContain(StaleReason.LoadOrder);
            on.StalenessOf("late").Reasons.ShouldContain(StaleReason.LoadOrder);
            on.StalenessOf("after").Reasons.ShouldNotContain(StaleReason.LoadOrder);
        }
    }

    [Fact]
    public async Task TheOldModlistIsLetGo()
    {
        using var list = new Modlist();
        var (old, next) = Switched(list);

        for (var i = 0; i < 100 && old.Any(o => o.IsAlive); i++)
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        old.Select(o => o.IsAlive).ShouldBe([false, false, false]);
        Names(next).ShouldBe([(Boots, "Mine")]);
    }

    // apart, so no local of the test holds the old session
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static (WeakReference[] Old, ProjectSession Next) Switched(Modlist list)
    {
        var session = list.Open();
        session.Do([Named(Boots, "Mine")]);
        session.Catalog(session.Records.Kind("Armor")).Records.Count.ShouldBe(3);
        list.Plugin("Base.esm", "Changed");
        return ([new(session), new(session.Modlist.Data), new(session.Records)], Moved(session, list).Next);
    }

    private static ModlistSwitch Moved(ProjectSession session, Modlist list)
    {
        var ready = ModlistSwitch.Prepare(session, list.Now, cancel: TestContext.Current.CancellationToken).ShouldNotBeNull();
        session.HandOver(ready.Next);
        return ready;
    }

    private static T Refused<T>(ProjectSession session, Modlist list)
        where T : Contract.Problem =>
        Should.Throw<ProblemException>(() => ModlistSwitch.Prepare(session, list.Now, cancel: TestContext.Current.CancellationToken)).Problem.ShouldBeOfType<T>();

    private static void Run(ProjectSession session, string id) => session.Generate(id, new GeneratedStep(
        id, Core.Export.EspWriter.Id, new LayerRun("x:tool", "1", new Dictionary<string, object>(), DateTimeOffset.UnixEpoch) { Inputs = session.NewLayerInputs() }, []));

    private static AddRule Named(FormKey record, string name) => new(new Edit(record, new SetName(name)));

    private static List<(FormKey, string)> Names(ProjectSession session) => [.. session.Replay.All.Select(e => (e.Edit.Target, ((SetName)e.Edit.Change).Name))];

    private static string Text(ProjectSession session, string path)
    {
        using var reader = new StreamReader(session.Modlist.OpenFile(path)!);
        return reader.ReadToEnd();
    }

    private sealed class Unexpected<T> : IProgress<T>
    {
        public void Report(T value) => throw new InvalidOperationException($"{value}");
    }

    private sealed class Stopping(CancellationTokenSource stop) : IProgress<OpenStage>
    {
        public void Report(OpenStage value) => stop.Cancel();
    }

    private sealed class Modlist : IDisposable
    {
        public Modlist()
        {
            Plugin("Base.esm", "Boots");
            Plugin("A.esp", "Gloves");
            Plugin("B.esp", "Hat", mod: "Extra");
            Tree.File($"{Profile}/mods/Base/meshes/a.nif", "base");
            Tree.File($"{Profile}/mods/Extra/meshes/a.nif", "extra");
            Loads("*Base.esm\n*A.esp\n*B.esp\n");
        }

        public TempTree Tree { get; } = new();

        public string Order { get; set; } = "+Extra\n+Base\n";

        public DataSource Now() => TestAmethyst.Profile(Tree, Order);

        public ProjectSession Open(Project? project = null) =>
            ProjectSession.Open(Now(), project ?? Project.New("P", null), Tree.Path("project"), [], options: SessionOptions.Default);

        public void Loads(string plugins) => Tree.File($"{Profile}/plugins.txt", plugins);

        public void Plugin(string name, string armor, string mod = "Base", string? master = null)
        {
            var plugin = new SkyrimMod(ModKey.FromFileName(name), SkyrimRelease.SkyrimSE);
            plugin.Armors.AddNew("Armor").Name = armor;
            if (master is not null)
            {
                plugin.FormLists.AddNew("List").Items.Add(new FormLink<ISkyrimMajorRecordGetter>(new FormKey(ModKey.FromFileName(master), 0x800)));
            }
            Tree.Dir($"{Profile}/mods/{mod}");
            var path = Tree.Path($"{Profile}/mods/{mod}/{name}");
            // an open session reads ahead, and on Windows a file being read cannot be written
            SpinWait.SpinUntil(() => Free(path), TimeSpan.FromSeconds(20)).ShouldBeTrue();
            plugin.WriteToBinary(path);
        }

        private static bool Free(string path)
        {
            try
            {
                using var file = new FileStream(path, FileMode.OpenOrCreate, FileAccess.Write, FileShare.None);
                return true;
            }
            catch (IOException)
            {
                return false;
            }
        }

        public void Dispose() => Tree.Dispose();
    }
}
