# Apply Traits

A Trait describes what an item is, such as the material of a piece of armor. Instead of adding keywords and writing
rules yourself, you choose Traits and each patcher works out the changes that go with them. You can set them on one
record or on many at once.

## Set a Trait

1. In the **Records** panel, select a record.
2. In the **Editor** panel, find the Trait. Each patcher has its own section, and you can type in **Filter Traits** to
   search all of them.
3. Tick its box or choose a value.

The **Inspector** panel shows what changed, and Ctrl+Z undoes your last change.

Traits that the record already has are shown in bold color, and the ones your project set are also tinted like edited
rows in the record list. Hover over a Trait to read what it does. If PatchStudio knows which rule or mod gave it to the
record, the tooltip says that too.

A warning sign beside a Trait means it needs a mod you do not have installed. You can still set it (for example to make
a patch for other people), but it has no effect in game without that mod.

## Kinds of Controls

Tick boxes are for Traits which can be combined freely. A drop-down is used where only one choice makes sense, so
picking another value replaces the one before it, and choosing **None** takes off the one the item has. Some
drop-downs have a few related tick boxes on the same line.

Where there are too many Traits to show as tick boxes, you get a list of the ones the record has. Add to it with
**Add…**, which you can type in to search, and remove an entry with its ×.

A few Traits take a number or some text instead of being on or off, such as the **Heel height** of Fallout 4 shoes. Type
the value into the box and press Enter to set it. Emptying the box takes off the one your project set, so the box goes
back to whatever your load order gives the item.

Some patchers nest their choices, showing more controls depending on what you pick. For example, FallUI Item Sorter asks
for a **Tab** first and then narrows down to a **Tag**. Its **Guess** button picks the tab for you from the item. The
tags are listed in sections, and you can type the name of a section as well as a tag to search for it. Where an item can
take two tags in either order, you will see a **Second tag** drop-down under the first, with a **Swap** button beside it
to change which one comes first.

> [!TIP]
> You can also untick a Trait which comes from your load order, and PatchStudio will take its keywords off the item. A
> few cannot be unticked, such as those a framework like KID gives the item in game. Their tooltips say so. Where one of
> those is a drop-down's choice, you can still pick a different one.

## Set Traits on Many Records

Hold Ctrl or Shift to select several records, and the **Editor** shows the Traits of all of them together. Setting one
applies it to every selected record that it fits. All the records need to be of the same type.

Where the records differ, a tick box is partly filled, a drop-down or box reads **Mixed** and a list entry has a + to
give it to the rest of them. Beside each Trait which only some of the records have, you can see how many do, such as *3
of 8*. The entries of a drop-down show this too, so you can open one which reads **Mixed** to see what the records have.

If you have filtered the list by a Trait and then take it off, the records no longer match your filter. They stay listed
and selected but are dimmed, so that you can carry on and give them another Trait. Each of them leaves the list once you
deselect it, flag it or change the filters.

![Two pieces of armor selected in the Editor, with the Slot and Armor material drop-downs reading Mixed](../images/apply-traits-mixed.webp)

## Accept Suggestions

Some Traits are highlighted as suggestions, based on things like the item's name, keywords or meshes. Click ✓ or
**Accept** to take one, or ✕ or **Dismiss** to reject it. **Accept All** takes every suggestion for the selected records
as a single undo step, leaving out any that conflict with each other. While you filter the Traits, it only takes the
suggestions of the ones shown. It says how many it takes, and you can hover over it to see which.

![A suggested slot under the Slot drop-down, with Accept and Dismiss beside it](../images/apply-traits-suggestion.webp)

> [!TIP]
> Since a suggestion can be wrong, you may want to hover over it first to see why it was made and how many of the
> selected records it is for.

## Use a Preset

A preset sets several common Traits in one go. Choose one from **Apply preset…** at the top of the **Editor**, or press
Ctrl+K. A preset replaces your choices for anything it defines and leaves other Traits alone. You can make your own with
**Edit Presets…**.

## Keep Records in Their Own Tab

The **Editor** follows your selection. If you want to come back to some records while working on others, right-click
them in the **Records** panel and choose **Open in a New Editor Tab**.
