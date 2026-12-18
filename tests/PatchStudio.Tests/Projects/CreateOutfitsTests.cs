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
using PatchStudio.Resources;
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
        await project.ApplySettingsAsync(project.Project.Name, project.Project.OutputNames, null, false, "PS_").ConfigureAwait(true);
        var row = project.Records!.Rows.Single(r => r.Record.FormKey == blackArmor.FormKey);
        ProjectSetup.Select(project, row);
        project.Records.ActsOnArmors(row).ShouldBeTrue();
        using var handler = project.AskCreateOutfits.RegisterHandler(async context =>
        {
            var asked = context.Input;
            var window = new CreateOutfitsWindow(asked);
            window.Show();
            await Ui.Until(() => window.GetVisualDescendants().OfType<ComboBox>().Any(), "the cards on screen").ConfigureAwait(true);
            window.GetVisualDescendants().OfType<ToggleButton>().Where(t => t.Content as string is { } text && (text == Strings.Mesh3DLinkCamera || text == Strings.PanelPin))
                .ShouldAllBe(t => !t.IsVisible);
            window.Close();
            asked.Focused.ShouldBe(asked.Cards[0]);
            IEnumerable<string> Drawn() => asked.Preview.Files.Select(f => Path.GetFileName(f.Path)).Distinct().Order(StringComparer.Ordinal);
            await Ui.Until(() => Drawn().SequenceEqual(["armor.nif", "boots.nif", "hood.nif"]), "the complete outfit drawn", () => string.Join(", ", Drawn())).ConfigureAwait(true);
            asked.Cards[0].Previewed = asked.Cards[0].Variants[1];
            await Ui.Until(() => Drawn().SequenceEqual(["armor.nif", "boots.nif"]), "the outfit without head drawn", () => string.Join(", ", Drawn())).ConfigureAwait(true);

            asked.Empty.ShouldBeNull();
            var card = asked.Cards[0];
            card.Title.ShouldBe("Black Leather Armor");
            var (complete, noHead) = (card.Variants[0], card.Variants[1]);
            (complete.Take, complete.EditorId, complete.Shown).ShouldBe((true, "PS_LeatherOutfit", Punctuation.List("Black Leather Armor", "Black Leather Hood", "Leather Boots")));
            (noHead.Offered, noHead.Take, noHead.Label).ShouldBe((true, false, Strings.CreateOutfitsWithoutHead));
            card.Variants[2].Offered.ShouldBeFalse();
            asked.Cards.Single(c => c.Mixed).Roles.Single(r => r.Filled).Tip.ShouldBe(Strings.CreateOutfitsFilledTip);

            var hood = card.Roles.Single(r => r.Selected.Pieces.Contains(blackHood.FormKey));
            hood.Choices[0].Label.ShouldBe(Strings.CreateOutfitsNone);
            hood.Selected = hood.Choices.Single(c => c.Pieces.Contains(redHood.FormKey));
            complete.Shown.ShouldBe(Punctuation.List("Black Leather Armor", "Red Leather Hood", "Leather Boots"));
            noHead.Take = true;
            noHead.Problem.ShouldBe(Strings.NewRecordEditorIdTaken);
            noHead.EditorId = "PS_LeatherOutfit";
            (noHead.Problem, asked.CanCreate).ShouldBe((Strings.CreateOutfitsEditorIdTwice, false));
            noHead.EditorId = "PS_Bare";
            complete.EditorId = "PS_RedHood";
            (noHead.Problem, complete.Problem, asked.CanCreate).ShouldBe((null, null, true));
            context.SetOutput(true);
        });

        await project.CreateOutfits.Execute([row]).ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Active!.Created.Count == 2, "both outfits made").ConfigureAwait(true);

        project.Records.Selected!.Record.FormKey.ShouldBe(blackArmor.FormKey);
        project.Records.Kind = project.Records.Kinds.Single(k => k.Name == "Outfit");
        IEnumerable<string?> Listed() => project.Records.Rows.Select(r => r.Record.EditorId).Order(StringComparer.Ordinal);
        await Ui.Until(() => Listed().SequenceEqual(["PS_Bare", "PS_LeatherOutfitNoHelmet", "PS_RedHood"]), "the outfits listed", () => string.Join(", ", Listed())).ConfigureAwait(true);
        var made = project.Session!.Active!.Created.ToDictionary(c => c.EditorId, c => c.Record);
        made.Keys.ShouldBe(["PS_RedHood", "PS_Bare"], ignoreOrder: true);
        Items(project, made["PS_RedHood"]).ShouldBe([redHood.FormKey, blackArmor.FormKey, boots.FormKey], ignoreOrder: true);
        Items(project, made["PS_Bare"]).ShouldBe([blackArmor.FormKey, boots.FormKey], ignoreOrder: true);
        await project.Undo.Execute().ToTask().ConfigureAwait(true);
        await Ui.Until(() => project.Session!.Active!.Created.Count == 0, "undo to take both outfits away").ConfigureAwait(true);
        errors.Logged.ShouldBeEmpty();
    });

    private static IEnumerable<FormKey> Items(ViewModels.Projects.ProjectViewModel project, FormKey outfit) =>
        project.Session!.Replay.Edits.Where(e => e.Edit.Target == outfit).Select(e => e.Edit.Change).OfType<DistributeItem>().Select(d => d.Item);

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
