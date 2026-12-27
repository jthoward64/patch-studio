# Editor

The **Editor** shows the selected records and is where you change them. It follows your selection, except for tabs you
opened with **Open in a New Editor Tab**, which are outlined and stay on their records.

The buttons at the top left set a flag on the selected records. The buttons at the top right switch between the views
below.

## Traits

The **Traits** view is described in [Apply Traits](../how-to/apply-traits.md). Its **Record** section holds the fields
you can edit directly, such as the name, weight and value, and **Remove Manual Edits** takes back what you changed
there. Below it is a section for each patcher. An icon beside a Trait shows what kinds of record use it in your load
order.

Some types of record have further sections. **Distribute** adds an item to NPC groups, outfits, leveled lists or
containers, **Entries** shows the factions, perks, spells, inventory and outfits an NPC ends up with in game and where
each comes from, and object modifications have a list of **Properties**.

**Apply preset…** (Ctrl+K) sets several common Traits at once, and **Edit Presets…** lets you change them or make your
own.

## Edits

The **Edits** view lists every change made to the selected records, whatever their types: your own, those from Traits and
those which frameworks make in game. **From** says what made a change, and **Mod** names your layer which holds it, or the
mod whose rule makes it in game.

When several records have the same change from the same place, they share one row which says how many there are. Click its
arrow to see the records. Anything you do to the shared row is done to all of them, and anything you do to a record under
it to that one alone.

Changes you made by hand can be edited in place, or taken back with **Remove** (Delete). **Remove From Layer** leaves a
change out of its layer, even if the layer is run again, and **Show Trait** jumps to the Trait responsible.

## Rules

The **Rules** view lists the rules which affect the selected records, both your project's and those in installed rule
files. It shows what each rule changes and whether a later one overrides it. Tick **Show all installed rules** to see
the rest.

**New Rule…** makes a rule of your own. Instead of changing particular records, a rule changes every record which
matches its conditions, such as its keywords, name, slots or plugin, and it can add or remove keywords or apply Traits.

## Outfit

The **Outfit** view appears when an installed mod reads keywords describing what outfits cover. You answer questions
about the piece, such as what its top and bottom are like and which areas are exposed, and PatchStudio writes the
keywords of each installed mod to match.

**Women** and **Men** choose whose model you are describing, and **Sync** answers for both. **Auto** accepts what
PatchStudio worked out from the meshes, and **Reset** puts the keywords back to what your load order has.
