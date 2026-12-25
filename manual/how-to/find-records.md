# Find Records

The **Records** panel lists one type of record at a time. Choose the type from the drop-down at the top, which you can
type in to search.

## Search

Type in the search box to narrow the list by name, form ID or plugin.

As you type, filters which match are suggested under the box, such as the keywords and plugins with those letters in
their name. Click one to use it, or reach it with the arrow keys and press Enter. A filter stays while you search for
something else. If you only wanted to search for the text, carry on typing or press Escape to close the suggestions.

If you know what you are after, you can also type a filter out and press Enter. For example, `kw:ArmorHeavy` keeps the
records with that keyword, `slot:32` those using slot 32 and `in:Skyrim.esm` those defined there. A `-` in front
excludes instead, as in `-kw:ArmorHeavy`. Hover over the search box to see more.

## Filter

Click **Filters** to see what you can filter by. Choose a kind of filter on the left, and its values show on the right
along with how many records each would keep. Click a value or its check mark to include it, or the crossed circle beside
it to exclude it. Clicking the same mark again clears it. The box at the top searches the values of every kind at once,
which helps when you know the name of something but not where to look for it.

> [!TIP]
> Many lists are cluttered with records no player will ever see, such as creature skins and weapons. Turning on the
> **Playable** filter, under **Status**, hides what the game marks as non-playable, in armor, weapons, ammunition and
> more. For armor, **Fits Race** also narrows the list to what is built for a particular race. You can type these as
> `playable:`, and as `race:nord` in Skyrim or `race:human` in Fallout 4.

![The Filters menu with Fits Race chosen, showing how many records fit each race](../images/record-filters.webp)

Each filter shows above the list, and a record has to pass all of them. Click a filter to reverse it where it can be,
remove it with its ×, or use **Clear All**. Several values of one kind share a filter, and the arrow on it opens a list
where you can add or remove values, and for some kinds choose whether a record needs any of them or all of them. When
there are more filters than fit on the line, the rest are under a link at its end, such as "+2 More".

![The record list narrowed by two filters, one keeping playable armor and one excluding slot 37](../images/record-list.webp)

When you come across a record and want to see others like it, right-click it and open **Filter By**. It lists what that
record has, such as its plugin, slots and keywords, and picking one filters the list by it. To hide the records with it
instead, pick it under **Exclude**.

If you find yourself setting up the same filters often, save them under **Saved Filters**, at the bottom of the
**Filters** menu. They are available in every project.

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
