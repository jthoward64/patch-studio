# Add Items to the World

You can add items to NPCs, outfits, leveled lists and containers with **Distribute**. PatchStudio can also create
outfits from sets of armor, and add several items to the game's loot at once.

## Distribute Records

1. Select one or more records of the same type in the **Records** panel.
2. In the **Traits** view of the **Editor**, open the **Distribute** section.
3. Under **Add to**, choose **NPC groups**, **Worn (outfits and their lists)**, **Leveled lists**, **Containers** or
   **Form lists**. You will only see the ones which can be used with the records you selected.
4. Set the **Level** and **Count** if they are shown.
5. Choose where to add the records under **Given to**.

Everything the records have been added to is listed under **Given to**. Click the × beside an entry to remove it.

An NPC group is a faction, race, class or keyword. You can also give factions, perks, spells and outfits to an NPC
group.

### Suggestions

PatchStudio looks for places which already have similar items and lists them under **Suggested**. Hover over a
suggestion to see which items are similar. Click **Add** to use it. The level is filled in from the similar items, and
the **Count** is the one you set above.

If you select an outfit, PatchStudio suggests NPC groups who wear similar outfits. It also suggests similar outfits
which NPCs already wear. Click **Join** on one of those to have its wearers use either their own outfit or yours.

## Create Outfits

1. Select a piece of armor from each set you want an outfit for.
2. Right-click and choose **Create Outfits…**.
3. Tick the outfits you want to create. Hover over an outfit to see it in 3D.
4. To change a piece, open its drop-down. If you tick more than one, they are put in a leveled list.
5. Click **Create**.

Some armor sets are missing pieces. Outfits marked **With pieces from the mod's other armors** use other armor from the
same mod to complete the set.

The **Helmet** setting controls how often helmets are worn. **Always** includes the helmet in every outfit, and
**Sometimes** uses the **Chance of none** to leave it out. **As separate outfits** lets you create outfits with and
without the helmet.

Tick **Join Selected Outfits by Level** to also create an outfit which uses one of the others depending on level. Set the
level for each outfit beside it.

NPCs do not wear the new outfits until you distribute them. Select an outfit in the **Records** panel, then follow the
steps in [Distribute Records](#distribute-records) to add it to an NPC group.

## Add to Loot Lists

This puts the items you select in a new leveled list, and adds that list to the game's loot.

1. Select the items, then right-click them and choose **Add to Loot Lists…**.
2. Enter an **Editor ID** for the new leveled list and the **Level** it should start to appear at.
3. Tick the loot lists to add it to. Lists which more mods add items to are shown first.
4. Click **Add**.

> [!TIP]
> If another mod changes the same loot list, only the last plugin's version is used in game. Add a
> [Merged Lists](../reference/tools.md#merged-lists) layer to combine them.
