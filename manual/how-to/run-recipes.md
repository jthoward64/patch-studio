# Run Recipes

A Recipe applies Traits or other changes to many records at once. It decides what to change from things like an item's
name, its keywords or its model.

## Run a Recipe

1. Select the records you want to change in the **Records** panel, then right-click them and choose **Run Recipes…**. To
   run on every record instead, choose **Edit > Run Recipes…**.
2. Choose a type of Recipe from the list on the left. The number under each type is how many of your records it can be used
   on.
3. Tick the patchers or Recipes to include, and change their **Settings** if you want to.
4. Under **Trait Groups**, choose what to do when a record already has Traits from a group:
   - **Merge** adds the new Traits and keeps the old ones.
   - **Skip** does not change that group.
   - **Replace** removes the old Traits and adds the new ones.
5. Choose the type of **New layer** to save the changes in, then click **Run**.

![The Run Recipes dialog with Apply Suggestions picked for three selected records](../images/run-recipes.webp)

Two types of Recipe are always available. **Apply Suggestions** accepts the suggestions you would see in the **Editor**.
**Copy From Mesh Siblings** copies outfit Traits from other records with the same meshes. The rest come from your
patchers (see [Patchers](../patchers/index.md)).

Recipes which measure armor also have a **Meshes to measure** setting, for using only the women's or only the men's
meshes.

## Follow-On Suggestions

Adding Traits can cause PatchStudio to suggest more of them. If this happens, the **Apply Follow-on Suggestions** window
opens after the run. Untick any groups you do not want and click **Apply**. If you click **Cancel**, the whole run is
cancelled.

## Read the Results

When the run finishes, **Recipe Run Results** shows how many records were changed or created.

If two Recipes chose conflicting Traits for the same record, neither is applied and the record is listed under **Not
applied due to clashes**. Click **Flag These Records as Suspect** if you want to [filter for them](find-records.md) and
fix them later.

Meshes PatchStudio could not measure are listed under **Meshes not read**. Records which use them may be missing
suggestions.

## Undo Part of a Run

Each run is saved in its own layer. To undo all of it, disable or delete the layer in the **Layers** panel.

To undo one change, select the record, open **Edits** in the **Editor** and choose **Remove From Layer**. The change is
not added back if you run the layer again.

You cannot edit a Recipe's layer directly. If you change a record while one is the active layer, PatchStudio asks which
other layer to use.

## Run a Layer Again

If your load order or a lower layer changes, the Recipe's layer may be marked **Stale**. To update it:

1. Right-click the layer and choose **Build**. The **Run Recipes** window opens with the settings you used last time.
2. Click **Run**. The Recipe runs on the same records as before, or on every record if you chose that the first time.
3. If the result is different, PatchStudio shows how many records were added, removed and changed. Click **Keep** to
   accept it, or cancel to go back to the old result.

To update all of your layers at once, choose **Edit > Build All** (see [Update Outdated Layers](update-layers.md)).
