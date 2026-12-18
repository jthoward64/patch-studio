# Find Records

The **Records** panel lists one type of record at a time. Choose the type from the drop-down at the top, which you can
type in to search.

## Search

Type in the search box to narrow the list by name, form ID or plugin.

You can also press Enter to turn what you typed into a filter, which stays while you search for something else. For
example, `kw:ArmorHeavy` keeps the records with that keyword, `slot:32` those using slot 32 and `in:Skyrim.esm` those
defined there. A `-` in front excludes instead, as in `-kw:ArmorHeavy`. Hover over the search box to see more.

## Filter

Click **Filters** to see what you can filter by, along with how many records each value would keep. Click a value once
to include it, again to exclude it and once more to clear it.

> [!TIP]
> Many lists are cluttered with records no player will ever see, such as creature skins and weapons. Turning on the
> **Playable** filter hides what the game marks as non-playable, in armor, weapons, ammunition and more. For armor,
> **Fits Race** also narrows the list to what is built for a particular race. You can type these as `playable:`, and as
> `race:nord` in Skyrim or `race:human` in Fallout 4.

![The Filters menu with Fits Race unfolded, showing how many records fit each race](../images/record-filters.webp)

Each filter shows above the list, and a record has to pass all of them. Click a filter to reverse it where it can be,
remove it with its ×, or use **Clear All**.

![The record list narrowed by two filters, one keeping light armor and one excluding slot 37](../images/record-list.webp)

If you find yourself setting up the same filters often, save them under **Saved Filters**. They are available in every
project.

### Armor That Fits Poorly

Outfits made for a different body often let the wearer's skin show through the cloth. With **Mesh shape checks** turned
on in [Settings](../reference/settings.md), the **Poor Fit** filter finds these, for women or for men.

Nothing is measured until you pick it, and the first time can take a minute or two on a large modlist. You can see how
far it has got beside the search box, and it is quick from then on. Only the armor your other filters leave is
measured, so narrowing the list to a plugin first makes it faster.

It looks for armor worn over the naked body. Outfits which come with a body of their own are left out, as are hats and
other headwear. It can miss small gaps, so treat it as a list of armor to look at rather than a guarantee about the
rest.

> [!TIP]
> Select what it finds and flag it as **Suspect** to come back to it later.

## Sort and Group

Click a column header to sort by it, or right-click one to choose which columns show.

Many mods ship several records which share a model. Turn on **Group Records Sharing Meshes** in the **⋯** menu to show
them as one row, or choose **Show Only Records Sharing These Meshes** to look at the matches for your selection.

## Flag Records

To keep track of your progress, right-click one or more records and set a flag under **Flag**, such as **Done** or
**Suspect**. You can filter by flag like anything else.
