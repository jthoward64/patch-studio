<!-- Written by manual/patchers.sh; edit the page which includes this instead -->

### Traits

#### Covering or revealing

The New Gentleman shows genitals unless covering armor hides them. At game start, TNG sets slot 32 armor without a status to covering, or to revealing if the armor's mod has slot 52 pieces and TNG is set to treat such mods as revealing. Armor in slot 52 hides genitals because of its slot. A status you set here takes priority.

One of: Covering, Revealing, Revealing on women only, Revealing on men only.

### Rule Files

Reads: Covering and revealing armor from TNG's ini files and in-game settings.

Writes: SKSE/Plugins/TNG ini file listing covering and revealing armor.
