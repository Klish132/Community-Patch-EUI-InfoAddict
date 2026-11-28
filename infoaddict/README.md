# InfoAddict (v 22)

This folder holds the InfoAddict files exactly as their author robk published them on the Steam
Workshop. The build copies them into an `InfoAddict` DLC folder next to `UI_bc1`.

What is here:

- `Mods/InfoAddict (v 22)/` - the complete mod folder, byte for byte: the modinfo, its readme, ten
  Lua files, twelve XML files and eight small textures. The game checks the md5 values in the
  modinfo, so do not reformat, rename or re-save these files.
- `InfoAddict.Civ5Pkg` - the package that makes the game load that folder as a user interface only
  DLC. It mirrors the layout of a package that was confirmed to load this exact mod version, with a
  GUID that belongs to this project.

Where the interface comes from:

- The EUI package provides the drop down that can hold the InfoAddict entry, together with the
  `DC45_InfoAddict.dds` icon, so nothing is added to the InfoAddict files themselves.
- The EUI package also starts the InfoAddict screens from `LeaderHead/LeaderHeadRoot.lua`, because a
  DLC never runs the mod entry point that would normally start them.

Credit and terms:

- Author: robk. Original thread: <https://forums.civfanatics.com/showthread.php?t=391069>
- Workshop item: <https://steamcommunity.com/sharedfiles/filedetails/?id=77002732>
- The files are redistributed unmodified, with the author's readme included. If the author asks for
  them to be removed, remove this folder and the release that contains it.
