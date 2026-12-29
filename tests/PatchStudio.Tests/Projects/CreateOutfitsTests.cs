// SPDX-FileCopyrightText: 2026 Tag Howard <tag@jthoward.dev>
// SPDX-License-Identifier: GPL-3.0-only

using System.Reactive.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.VisualTree;
using Mutagen.Bethesda;
using Mutagen.Bethesda.Plugins;
using Mutagen.Bethesda.Skyrim;
using PatchStudio.Contract.Edits;
using PatchStudio.Core.Records.Sets;
using PatchStudio.Resources;
using PatchStudio.ViewModels.Projects.Proposals;
using PatchStudio.Views.Projects;
using Shouldly;

namespace PatchStudio.Tests.Projects;

public sealed class CreateOutfitsTests
{
    [Fact]
    public Task OutfitsProposedFromAnArmorAreLookedOverInAWindowAndThoseTakenMadeAsTheProjectsOwnInOneUndoStep() => Headless.Run(async () =>
    {
        using var errors = Views.BindingErrors.Capture();
        using var game = new SkyrimMo2();
        var mod = game.Mod("Wardrobe");
        var blackHood = Piece(mod, "LeatherHoodBlack", "Black Leather Hood", "armor/leather/hood.nif", 31);
        var redHood = Piece(mod, "LeatherHoodRed", "Red Leather Hood", "armor/leather/hood.nif", 31);
        var blackArmor = Piece(mod, "LeatherArmorBlack", "Black Leather Armor", "armor/leather/armor.nif", 32);
        Piece(mod, "LeatherArmorRed", "Red Leather Armor", "armor/leather/armor.nif", 32);
        var boots = Piece(mod, "LeatherBoots", "Leather Boots", "armor/leather/boots.nif", 37);
        Piece(mod, "SilkGloves", "Silk Gloves", "clothes/silk/gloves.nif", 33);
        mod.Outfits.AddNew("PS_LeatherOutfitNoHelmet");
        using var project = ProjectSetup.Open(game.Write(), kind: "Armor");
        await Ui.Until(() => project.Session is not null && project.Records!.Rows.Count == 6, "the armors to be listed").ConfigureAwait(true);
        await project.ApplySettingsAsync(project.Project.Name, project.Project.OutputNames, null, false, "PS_", true).ConfigureAwait(true);
        var row = project.Records!.Rows.Single(r => r.Record.FormKey == blackArmor.FormKey);
        ProjectSetup.Select(project, row);
        project.Records.ActsOnArmors(row).ShouldBeTrue();
        IReadOnlyList<string> expected = [];
        using var handler = project.AskCreateOutfits.RegisterHandler(async context =>
        {
            var asked = context.Input;
            var window = new CreateOutfitsWindow(asked);
            window.Show();
            await Ui.Until(() => window.GetVisualDescendants().OfType<DropDownButton>().Any(), "the cards on screen").ConfigureAwait(true);
            window.GetVisualDescendants().OfType<ToggleButton>().Where(t => t.Content as string is { } text && (text == Strings.Mesh3DLinkCamera || text == Strings.PanelPin))
                .ShouldAllBe(t => !t.IsVisible);
            window.Close();
            asked.Focused.ShouldBe(asked.Cards[0]);
            IEnumerable<string> Drawn() => asked.Preview.Files.Select(f => Path.GetFileName(f.Path)).Distinct().Order(StringComparer.Ordinal);
            await Ui.Until(() => Drawn().SequenceEqual(["armor.nif", "boots.nif", "hood.nif"]), "the complete outfit drawn", () => string.Join(", ", Drawn())).ConfigureAwait(true);
            var card = asked.Cards[0];
            var (complete, noHead) = (card.Variants[0], card.Variants[1]);
            (card.HasHelmet, card.Helmet, card.Chance, noHead.Offered).ShouldBe((true, HelmetWear.Sometimes, "50", false));
            card.Helmet = HelmetWear.Separate;
            card.Previewed = noHead;
            await Ui.Until(() => Drawn().SequenceEqual(["armor.nif", "boots.nif"]), "the outfit without head drawn", () => string.Join(", ", Drawn())).ConfigureAwait(true);

            asked.Empty.ShouldBeNull();
            card.Title.ShouldBe("Black Leather Armor");
            (complete.Take, complete.EditorId, complete.Shown).ShouldBe((true, "PS_LeatherOutfit", Punctuation.List("Black Leather Armor", "Black Leather Hood", "Leather Boots")));
            (noHead.Offered, noHead.Take, noHead.Label).ShouldBe((true, false, Strings.CreateOutfitsWithoutHead));
            card.Variants[2].Offered.ShouldBeFalse();
            var mixed = asked.Cards.Single(c => c.Mixed);
            mixed.Roles.Single(r => r.Filled).Tip.ShouldBe(Strings.CreateOutfitsFilledTip);
            noHead.Take = true;
            noHead.Problem.ShouldBe(Strings.NewRecordEditorIdTaken);
            noHead.EditorId = "PS_LeatherOutfit";
            (noHead.Problem, asked.CanCreate).ShouldBe((Strings.CreateOutfitsEditorIdTwice, false));
            noHead.Take = false;

            var hood = card.Roles.Single(r => r.Head);
            hood.Summary.ShouldBe("Black Leather Hood");
            hood.Choices.Single(c => c.Pieces.Contains(redHood.FormKey)).Tick = true;
            hood.Summary.ShouldBe(Punctuation.List("Black Leather Hood", "Red Leather Hood"));
            complete.Shown.ShouldBe(Punctuation.List("Black Leather Armor", "Black Leather Hood", "Leather Boots"));
            var own = card.Roles[0].Choices.Single(c => c.Tick);
            own.Tick = false;
            (card.Problem, asked.CanCreate).ShouldBe((Strings.CreateOutfitsOwnRoleEmpty, false));
            own.Tick = true;
            card.Helmet = HelmetWear.Sometimes;
            card.Chance = "120";
            (card.Problem, asked.CanCreate).ShouldBe((Strings.CreateOutfitsChanceBad, false));
            card.Chance = "30";
            (card.Problem, noHead.Offered, asked.CanCreate).ShouldBe((null, false, true));

            (mixed.Variants[0].Take, mixed.Variants[0].EditorId) = (true, "PS_Mixed");
            asked.Join = true;
            asked.JoinedId.ShouldBe("PS_LeatherOutfitLeveled");
            asked.JoinedId = "PS_LeatherOutfitNoHelmet";
            (asked.Problem, asked.CanCreate).ShouldBe((Formats.Format(Formats.CreateOutfitsNameClash, "PS_LeatherOutfitNoHelmet"), false));
            asked.JoinedId = "PS_Leather";
            complete.Level = "0";
            complete.Problem.ShouldBe(Formats.Format(Formats.DistributeBadNumber, Strings.DistributeLevel, short.MaxValue));
            (complete.Level, mixed.Variants[0].Level) = ("2", "9");
            (asked.Problem, complete.Problem, asked.CanCreate).ShouldBe((null, null, true));
            expected = OutfitRecords.Names(asked.Taken, asked.Joined, asked.EditorIdOf);
            context.SetOutput(true);
        });

        await project.CreateOutfits.Execute([row]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Active!.Created.Count == expected.Count, "the outfit and its lists made").ConfigureAwait(true);

        project.Records.Selected!.Record.FormKey.ShouldBe(blackArmor.FormKey);
        project.Records.Kind = project.Records.Kinds.Single(k => k.Name == "Outfit");
        IEnumerable<string?> Listed() => project.Records.Rows.Select(r => r.Record.EditorId).Order(StringComparer.Ordinal);
        await Ui.Until(() => Listed().SequenceEqual(["PS_Leather", "PS_LeatherOutfitNoHelmet"]), "the outfits listed", () => string.Join(", ", Listed())).ConfigureAwait(true);
        var made = project.Session!.Active!.Created.ToDictionary(c => c.EditorId, c => c.Record);
        made.Keys.ShouldBe(expected, ignoreOrder: true);
        Items(project, made["PS_Leather"]).ShouldBe([made["PS_LeatherList"]]);
        ItemsAt(project, made["PS_LeatherList"]).ShouldBe([(made["PS_LeatherOutfit"], (short)2), (made["PS_Mixed"], (short)9)], ignoreOrder: true);
        Items(project, made["PS_LeatherOutfit"]).ShouldBe([made["PS_LeatherOutfitHood"], blackArmor.FormKey, boots.FormKey], ignoreOrder: true);
        Items(project, made["PS_LeatherOutfitHood"]).ShouldBe([blackHood.FormKey, redHood.FormKey], ignoreOrder: true);
        Changes(project, made["PS_LeatherOutfitHood"]).OfType<SetField>().ShouldHaveSingleItem().ShouldBe(new SetField(RecordField.ChanceNone, 30));
        Changes(project, made["PS_LeatherOutfit"]).OfType<SetRecordFlag>().ShouldHaveSingleItem().ShouldBe(new SetRecordFlag(RecordFlagKind.UseAll, true));
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Active!.Created.Count == 0, "undo to take the outfit and its lists away").ConfigureAwait(true);
        errors.Logged.ShouldBeEmpty();
    });

    private static IEnumerable<Change> Changes(ViewModels.Projects.ProjectViewModel project, FormKey record) =>
        project.Session!.Replay.Edits.Where(e => e.Edit.Target == record).Select(e => e.Edit.Change);

    private static IEnumerable<FormKey> Items(ViewModels.Projects.ProjectViewModel project, FormKey record) => Changes(project, record).OfType<DistributeItem>().Select(d => d.Item);

    private static IEnumerable<(FormKey, short)> ItemsAt(ViewModels.Projects.ProjectViewModel project, FormKey record) =>
        Changes(project, record).OfType<DistributeItem>().Select(d => (d.Item, d.Level));

    private static Armor Piece(SkyrimMod mod, string editorId, string name, string model, int slot)
    {
        var flags = (BipedObjectFlag)(1u << (slot - 30));
        var addon = mod.ArmorAddons.AddNew(editorId + "AA");
        addon.BodyTemplate = new BodyTemplate { FirstPersonFlags = flags };
        addon.WorldModel = new Mutagen.Bethesda.Plugins.Records.GenderedItem<Model?>(new Model { File = model }, new Model { File = model });
        var armor = mod.Armors.AddNew(editorId);
        armor.Name = name;
        armor.BodyTemplate = new BodyTemplate { FirstPersonFlags = flags };
        armor.Armature.Add(addon.ToLink());
        return armor;
    }
}
