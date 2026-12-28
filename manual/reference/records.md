# Records

The **Records** panel lists the records of your modlist, one type at a time. The other panels show what you select here
(see [Find Records](../how-to/find-records.md)).

## The List

Choose the type from the drop-down at the top. **All Types** lists everything together, with a **Record Type** column.
The other columns depend on the type, and you can choose which ones show by right-clicking a header. Click a header to
sort by it.

A row is tinted when your project changes the record. When you hover over a name your project has changed, you can see
what the plugins call it.

## Searching and Filtering

The search box matches names, form IDs and plugins, and suggests filters as you type. You can also type a filter out as
below and press Enter, or pick values from the **Filters** menu. A `-` in front of a typed filter excludes instead.

| Type | Keeps records |
| --- | --- |
| `in:Skyrim.esm` | defined in that plugin |
| `kw:ArmorHeavy` | with that keyword |
| `slot:32`, `slot:limbs` | using that slot, or one of that group |
| `only:body` | using no slots outside those |
| `race:nord` | with a model for that race |
| `outfit:GuardOutfit` | which are part of that outfit |
| `game:KID` | which that framework changes in game |
| `trait:SAKR` | with Traits from that group |
| `flag:done` | with that flag |
| `named:` | which have a name |
| `playable:` | which the game marks as playable |
| `poorfit:women`, `poorfit:men` | which the naked body shows through, with **Mesh shape checks** on |
| `edited:` | which your project changes |

Some framework rules only have a chance of applying, such as a SPID line which gives a keyword to a quarter of the
bandits. A record which matches your filters only if such a rule applies is still listed, with "(possible)" after its
name. This goes for excluding filters as well, since the rule might not apply.

Not every filter applies to every type. **Saved Filters** in the **Filters** menu keeps a set of filters under a name
for use in any project. **Clear All** removes the ones in effect.

## Shared Meshes

The **⋯** menu has options for records which look the same. **Group Records Sharing Meshes** shows them as one row, and
**Require Matching Textures** also keeps apart those whose textures differ. **Show Only Records Sharing These Meshes**
narrows the list to the matches of your selection.

## Armor Sets

To see the rest of an armor set, select one of its pieces and choose **Show Only These Armors' Sets** in the **⋯** menu.
Hover over the filter this adds to see which parts of the body the set has no armor for.

## Right-Click Menu

| Item | What it does |
| --- | --- |
| **Open in a New Editor Tab** | keeps an Editor on these records while you select others |
| **Run Recipes…** | [runs Recipes](../how-to/run-recipes.md) on the selection |
| **Clear Edits** | removes your individual changes to these records |
| **Replace Links…** | swaps one record these link to for another |
| **Replace Everywhere With…** | replaces links to this record with another record |
| **Create Outfits…** | creates outfits from the armor sets the selected pieces belong to |
| **Add to Loot Lists…** | adds the selected items to the game's loot, using a new leveled list |
| **Filter By** | filters the list by something this record has, such as its plugin or a keyword |
| **Flag** | marks the records as **Done**, **Suspect** or **Important**, or clears the flag |
| **Copy Name**, **Copy Editor ID**, **Copy Form ID and Plugin** | copies to the clipboard |
| **Invert Selection** | selects everything else in the list |

## New Records

Your project can create outfits, leveled item lists, keywords, form lists and locations. Use the **+** button beside the
type. Locations are made from the right-click menu on some cells instead. **Create Outfits…** and **Add to Loot Lists…**
also make new records, starting from the items you selected (see [Add Items to the
World](../how-to/add-items-to-the-world.md)). **Delete Record** removes a record your project created.

## Keyboard Shortcuts

| Keys | What they do |
| --- | --- |
| Ctrl+E, Ctrl+Q | select the next or previous record |
| Ctrl+Shift+E, Ctrl+Shift+Q | flag as **Done** and move to the next or previous record |

These are in the **Edit** menu too. When an edit takes the selected record out of a filtered list, the next one is
selected in its place, and the first Ctrl+E stays on it so you do not skip it.
