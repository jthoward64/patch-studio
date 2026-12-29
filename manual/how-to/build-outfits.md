# Build Outfits and Patch Meshes

PatchStudio can build your BodySlide outfits, and for Skyrim SE it can then run PGPatcher on the results. Both come with
PatchStudio, so you do not need to install them.

## Build a Group of Outfits

1. In the **Layers** panel, click **Run Tool** and choose **BodySlide > Batch Layer**. The record list changes to a list
   of outfits.
2. Choose a **Preset**.
3. Under **Groups**, tick the groups you want to build. Tick **Supports this preset** to list only the groups your preset
   is made for. **Select All** and **Select None** tick or untick every group in the list, so you can also search for a
   body type first and select everything it finds. To tick several groups in a row, click the first one, then hold Shift
   and click the last.
   The **Body types** above the list have every outfit made for a body, including outfits whose mod did not put them in a
   group. PatchStudio works out the body from the sliders and name of each outfit.
4. If you use a mod which changes body shapes in game, such as RaceMenu or OBody, tick **Build morphs**.
5. If there is a number on the **Conflicts** tab, some outfits build the same file. Open the tab and choose which outfit
   to use for each file. **Use Mod Order** chooses for you, using the outfit from the last mod in your mod order.
   If your mods have outfits for several bodies, click **Resolve by Body** instead and choose your **Body type**, and
   whether you want physics. It shows how many conflicts it can resolve before you click **Resolve**.
   Files you have already chosen an outfit for stay in the list, so you can change your mind later, or tick **Unresolved
   only** to hide them. The magnifying glass selects the outfit so you can look at it in the 3D view.
6. Right-click the layer and choose **Build**.

![A BodySlide batch layer with a preset and groups chosen](../images/bodyslide-batch.webp)

The meshes are saved to a mod in your mod manager. PatchStudio asks before it creates the mod.

## Customize an Outfit

Outfits in a batch layer all use the same preset. To use different sliders or zaps for an outfit, move it to a custom
layer:

1. Right-click the outfit in the batch layer and choose **Customize**. You can select several at once.
2. In the new layer, select the outfit and change its **Preset**, **Sliders** or **Zaps**. Ticking a zap removes that part
   of the outfit.
3. Right-click the layer and choose **Build**.

## Patch the Meshes

PGPatcher patches meshes to work with parallax, complex material and PBR textures.

1. In the **Layers** panel, click **Run Tool** and choose **PGPatcher…**.
2. Under **Patches**, tick the types of patch you want. **TruePBR** and **Add hair flow maps** need Community Shaders, and
   **Fix mesh lighting** needs ENB.
3. To patch only some meshes, or to skip some, open the **Meshes** tab.
4. When several mods have textures for the same mesh, PGPatcher uses your mod order to choose one. To choose a different
   one, open the **Mod Order** tab and click **Add Exception**.
5. Click **Add and Build**.

![The PGPatcher Settings window on its Patches tab](../images/pgpatcher-settings.webp)

The PGPatcher layer needs to be above your BodySlide layers, or the outfits will not be patched. If you also
[generate LOD](generate-lod.md), the DynDOLOD layer goes above both.

## Rebuild After a Change

If you change a preset, an outfit or your mod order, choose **Edit > Build All** (see [Update Outdated
Layers](update-layers.md)).

PGPatcher only patches what has changed since its last run. To patch everything again, right-click its layer and choose
**Patch Meshes From Scratch**.

## Use the Meshes in Game

1. Export the project to the same mod the meshes were saved to.
2. In your mod manager, enable the mod and its plugins.
3. Disable any mods with output from running BodySlide or PGPatcher yourself.
