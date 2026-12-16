// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Concurrent;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using PatchStudio.Contract;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Modlists;
using PatchStudio.Core.Patching;
using PatchStudio.Core.Projects;
using Shouldly;

namespace PatchStudio.Core.Tests.Patching;

/// <summary>What the session's runtime frameworks run again, and what they keep, as the project changes.</summary>
public sealed class RuntimeRunsTests
{
    [Fact]
    public void ARecordARecipeLooksUpIsOneObjectAcrossRunsSoTheFrameworksRunItOnce()
    {
        using var game = new SkyrimMo2();
        var armory = game.Mod("Armory");
        armory.Armors.AddNew("Cuirass");
        var other = armory.Armors.AddNew("Other");
        var expanded = new ConcurrentDictionary<FormKey, int>();
        var session = new ProjectSession(GameData.Load(game.Write().Open().Source), Project.New("P", null), [new Looking(other.FormKey, expanded)]);
        var armor = session.Records.Kind("Armor");
        var asked = session.Contexts(armor, session.Records.Catalog(armor).Records.Where(r => r.FormKey != other.FormKey));
        var ask = new SuggestionAsk([.. session.Patchers.Recipes], Running: true);

        session.RunRecipes(asked, ask, TestContext.Current.CancellationToken);
        session.RunRecipes(asked, ask, TestContext.Current.CancellationToken);

        expanded[other.FormKey].ShouldBe(1);
        session.Modlist.Record(other.FormKey, "Armor").ShouldBeSameAs(session.Modlist.Record(other.FormKey, "Armor"));
    }

    // a framework counting the records it runs on, and a Recipe looking up another armor by its form
    private sealed class Looking(FormKey other, ConcurrentDictionary<FormKey, int> expanded) : IPatcher
    {
        public PatcherManifest Manifest { get; } = new("looking", "Looking", new Version(1, 0), HostContract.Version);

        public PatcherOpening Open(IModlistContext modlist, Microsoft.Extensions.Logging.ILogger log) => PatcherOpening.Opened(new Session(other, expanded));

        private sealed class Session(FormKey other, ConcurrentDictionary<FormKey, int> expanded) : IPatcherSession
        {
            public IReadOnlyList<ITrait> Traits => [];

            public IReadOnlyList<IRecipe> Recipes { get; } = [new Recipe(other)];

            public IReadOnlyList<IRuntimeLayer> RuntimeLayers { get; } = [new Counting(expanded)];
        }

        private sealed class Counting(ConcurrentDictionary<FormKey, int> expanded) : IRuntimeLayer
        {
            public RuntimeLayerInfo Info { get; } = new("counting", new HashSet<Type> { typeof(SetName) }, new RuntimeStage(ExtenderMessage.SkseDataLoaded, "counting.dll"));

            public IReadOnlyList<string> Problems => [];

            public IEnumerable<RuntimeEdit> Expand(IRecordContext record)
            {
                expanded.AddOrUpdate(record.FormKey, 1, (_, n) => n + 1);
                return [];
            }
        }

        private sealed class Recipe(FormKey other) : IRecipe
        {
            IReadOnlySet<string> IRecipe.Traits { get; } = new HashSet<string>();

            public RecipeInfo Info { get; } = new("looks", "Looks");

            public IReadOnlySet<string> RecordTypes { get; } = new HashSet<string> { "Armor" };

            public IEnumerable<Suggestion> Suggest(IRecordContext record, RecipeAsk ask) => [];

            public IEnumerable<Edit> Edits(IRecordContext record, RecipeAsk ask) =>
                [new Edit(record.FormKey, new SetName($"Beside {ask.Modlist.Record(other, "Armor")?.Name}"))];
        }
    }
}
