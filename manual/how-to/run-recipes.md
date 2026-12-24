# Run Recipes

A Recipe applies Traits or other changes to many records at once, based on things like an item's name, the keywords it
already has or its model.

## Run a Recipe

1. To run on particular records, select them in the **Records** panel, right-click and choose **Run Recipes…**. To run
   on every record a Recipe handles, choose **Edit > Run Recipes…** instead.
2. Pick a kind of run from the list on the left. **Apply Suggestions** accepts what the **Editor** would suggest, and
   the others come from your patchers.
3. Tick the patchers or Recipes you want included and adjust their settings.
4. Choose the type of **New layer**, then click **Run**.

![The Run Recipes dialog with Apply Suggestions picked for three selected records](../images/run-recipes.webp)

Under **Trait Groups** you can decide what happens to records which already have some of a group's Traits: **Merge**,
**Skip** or **Replace**.

Sometimes one result leads to further suggestions, and PatchStudio asks whether to apply those too. When the run
finishes it shows how many records changed. Where two Recipes wanted conflicting Traits neither is applied, and you can
flag those records as suspect to look at them later.

## Change What a Run Did

Each run has its own layer, so you can disable or delete it in the **Layers** panel without losing your other changes.

To keep a run but leave out one change, select the record, open **Edits** in the **Editor** and choose **Remove From
Layer**. It stays left out if you run the layer again.

A run's layer cannot be edited directly. If it is the active layer when you change something, PatchStudio offers to put
the change in another layer.

## Run a Layer Again

A layer is marked **Stale** when what it was made from has changed, such as your load order or the records in the
layers below it. Hover over the mark to see why.

Right-click the layer and choose **Build** to run it again; its earlier settings are filled in for you. **Edit > Build
All** does so for every layer that needs it, including those made by [tools](../reference/tools.md).
