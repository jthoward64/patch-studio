// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Projects;
using PatchStudio.Core.Records;
using PatchStudio.ViewModels.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class RelistTests
{
    private static readonly string[] Names = ["Plate", "Hood", "Boots"];

    [Fact]
    public Task AChangeReadsAgainAndMarksOnlyTheListedRecordsItChanged() => Headless.Run(async () =>
    {
        var (project, plate, hood) = await Opened([]).ConfigureAwait(true);
        using var _ = project;
        hood.Flag = FlagKind.Suspect;

        await Rename(project, plate, "Second").ConfigureAwait(true);

        hood.Name.ShouldBe("stale");
        hood.Flag.ShouldBe(FlagKind.Suspect);
        hood.Edited.ShouldBeFalse();
        plate.Edited.ShouldBeTrue();
        await project.Act.Execute([new SetFlag(FlagKind.Done, [hood.Record.FormKey])]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => hood.Flag == FlagKind.Done, "the hood's flag to be marked").ConfigureAwait(true);
    });

    [Fact]
    public Task AFrameworkLayerEditReadsAgainOnlyTheRecordsItTouchedOnceTheFrameworksReadIt() => Headless.Run(async () =>
    {
        var (project, plate, hood) = await Opened([.. BuiltPatchers.All]).ConfigureAwait(true);
        using var _ = project;
        var session = project.Session!;
        await project.Session!.Settled().ConfigureAwait(true);
        var keyword = session.Modlist.FindKeyword("RelistShiny")!.Value;
        session.Edit(p => LayerOperations.Activate(LayerOperations.Add(p, new RulesLayer(LayerOperations.NewId(p), "Keywords", "kid")), p.Layers[^1].Id));
        session.Edit(p => LayerOperations.Activate(p, p.Layers[^1].Id));
        hood.Name = "stale";

        await project.Act.Execute([new AddRule(new Edit(plate.Record.FormKey, new AddKeyword(new KeywordForm(keyword))))]).ToTask().ConfigureAwait(true);
        await session.Settled().ConfigureAwait(true);
        await Ui.Until(() => !session.FrameworksPending && project.Records!.ListSettled, "the frameworks to read the layer").ConfigureAwait(true);
        await Pump().ConfigureAwait(true);

        session.Replay.Written.ShouldHaveSingleItem().Edit.Edit.Target.ShouldBe(plate.Record.FormKey);
        session.Baseline(session.Resolved([plate.Record.FormKey])[0]).Select(e => e.Edit.Change).ShouldContain(new AddKeyword(new KeywordForm(keyword)));
        hood.Name.ShouldBe("stale");
    });

    [Fact]
    public Task WithAListedRuntimeLayerReadingOtherRecordsAChangeReadsEveryListedRecordAgain() => Headless.Run(async () =>
    {
        var (project, plate, hood) = await Opened([new ReadingLayerPatcher()]).ConfigureAwait(true);
        using var _ = project;

        await Rename(project, plate, "Second").ConfigureAwait(true);

        await Ui.Until(() => hood.Name == "Hood" + ReadingLayerPatcher.Tag, "the hood to be read again").ConfigureAwait(true);
    });

    [Fact]
    public Task RequestsCutShortStillReadEveryRecordAskedForAndOutfitsAreReadOnlyWhenAsked() => Headless.Run(async () =>
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        List<FormKey> armors = [.. Names.Select(n => armory.Armors.AddNew(n).FormKey)];
        var data = GameData.Load(game.Write().Open().Source);
        var armor = RecordKinds.For(GameRelease.SkyrimSE).Single(k => k.Name == "Armor");
        var asked = new List<IReadOnlyList<FormKey>>();
        var held = new TaskCompletionSource();
        var outfits = 0;
        using var records = new RecordListViewModel(
            kind => Task.FromResult(RecordCatalog.Read(data, kind)),
            async (_, wanted) =>
            {
                asked.Add([.. wanted.Select(w => w.FormKey)]);
                if (asked.Count == 2)
                {
                    await held.Task.ConfigureAwait(false);
                }
                return [];
            },
            new Dictionary<int, string>(), [],
            (_, _, _) => Task.FromResult<IReadOnlyList<IReadOnlyList<FormKey>>>([]),
            _ => { },
            StubLookups.With(outfits: () =>
            {
                outfits++;
                return Task.FromResult<IReadOnlyList<OutfitGroup>>([]);
            }),
            System.Reactive.Linq.Observable.Return(true), Projects.TestFilters.New());
        records.Offer([armor]);
        records.Kind = armor;
        await Ui.Until(() => records.Rows.Count == 3 && asked.Count == 1, "the armors to be listed", () => $"rows {records.Rows.Count} asked {asked.Count} status {records.Status} error {records.Error}").ConfigureAwait(true);
        await Pump().ConfigureAwait(true);
        asked[0].ShouldBe(armors, ignoreOrder: true);
        var outfitsRead = outfits;

        records.RefreshListed(new HashSet<FormKey> { armors[0] }, outfits: false);
        records.RefreshListed(new HashSet<FormKey> { armors[1] }, outfits: false);
        await Ui.Until(() => asked.Count == 3, "the second request to cut the first short").ConfigureAwait(true);
        held.SetResult();
        await Pump().ConfigureAwait(true);
        records.RefreshListed(new HashSet<FormKey>(), outfits: false);
        records.RefreshListed(new HashSet<FormKey> { armors[2] }, outfits: false);
        await Ui.Until(() => asked.Count == 4, "the last request").ConfigureAwait(true);
        await Pump().ConfigureAwait(true);
        records.RefreshListed(null);
        await Ui.Until(() => asked.Count == 5, "every record to be asked for").ConfigureAwait(true);
        await Pump().ConfigureAwait(true);

        asked[1].ShouldBe([armors[0]]);
        asked[2].ShouldBe([armors[0], armors[1]], ignoreOrder: true);
        asked[3].ShouldBe([armors[2]]);
        asked[4].ShouldBe(armors, ignoreOrder: true);
        outfits.ShouldBe(outfitsRead + 1);
    });

    // a project of a plate and a hood, the plate renamed once so the first reads have all shown, and the hood's listed name made stale
    private static async Task<(ProjectViewModel Project, RecordRowViewModel Plate, RecordRowViewModel Hood)> Opened(IReadOnlyList<IPatcher> patchers)
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Plate").Name = "Plate";
        armory.Armors.AddNew("Hood").Name = "Hood";
        armory.Keywords.AddNew("RelistShiny");
        var project = ProjectSetup.Open(game.Write(), patchers: patchers);
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 2, "the armors to be listed").ConfigureAwait(true);
        var rows = project.Records!.Rows;
        var (plate, hood) = (rows.Single(r => r.Record.EditorId == "Plate"), rows.Single(r => r.Record.EditorId == "Hood"));
        await Rename(project, plate, "First").ConfigureAwait(true);
        hood.Name = "stale";
        return (project, plate, hood);
    }

    private static async Task Rename(ProjectViewModel project, RecordRowViewModel row, string name)
    {
        await project.Act.Execute([new AddRule(new Edit(row.Record.FormKey, new SetName(name)))]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => row.Name.StartsWith(name, StringComparison.Ordinal) && !project.Busy!.Working, $"{name} to be listed").ConfigureAwait(true);
        // a read of other rows the change asked for would come in this time
        await Pump().ConfigureAwait(true);
    }

    // lets answers already on their way show
    private static async Task Pump()
    {
        for (var i = 0; i < 20; i++)
        {
            Avalonia.Threading.Dispatcher.UIThread.RunJobs();
            await Task.Delay(10, TestContext.Current.CancellationToken).ConfigureAwait(true);
        }
    }

    // a runtime layer tagging every armor's name that reads every armor to do so
    private sealed class ReadingLayerPatcher : IPatcher, IPatcherSession, IRuntimeLayer
    {
        public const string Tag = " [R]";

        public PatcherManifest Manifest { get; } = new("reading", "Reading", new Version(1, 0), HostContract.Version);

        public RuntimeLayerInfo Info { get; } = new(
            "Reading", new HashSet<Type> { typeof(AddNameTag) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "Reading.dll"), Reads: new HashSet<string> { "Armor" });

        public IReadOnlyList<ITrait> Traits => [];

        public bool HasRuntimeLayers => true;

        public IReadOnlyList<IRuntimeLayer> RuntimeLayers => [this];

        public IReadOnlyList<string> Problems => [];

        public PatcherOpening Open(IModlistContext modlist, ILogger log) => PatcherOpening.Opened(this);

        public IEnumerable<RuntimeEdit> Expand(IRecordContext record) =>
            [new RuntimeEdit(new Edit(record.FormKey, new AddNameTag(NameTagPosition.Suffix, Tag.Trim())), new RuleSource("Reading.dll", 1))];
    }
}
