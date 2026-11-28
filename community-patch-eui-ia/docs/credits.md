# Credits and terms

This page lists who made each part, what this project changed, and what the terms are. It is the
long version of the credits in the README, and it ships in every release as `CREDITS.md`.

## Who made what

**Enhanced User Interface (EUI)** - by bc1. EUI replaces the game's user interface with a denser,
more informative one. This project ships the EUI files from the Community Patch Project's 5.5 release
and changes them as described under "What this project changed" below. EUI itself is distributed
through [CivFanatics](https://forums.civfanatics.com/resources/enhanced-user-interface.19915/) and
the Steam Workshop; support bc1 there.

**Community Patch and Vox Populi** - by Gazebo and the Community Patch Project team. The Community
Patch is the base mod with the gamecore DLL, bug fixes and AI work; Vox Populi builds on it. This
project consumes the Community Patch and the compatibility files from the
[Community-Patch-DLL repository](https://github.com/LoneGazebo/Community-Patch-DLL) at release 5.5.
The Community Patch itself is not modified and is not redistributed here: players install it with
the official Vox Populi installer.

**The `(3a) VP - EUI Compatibility Files` mod** - part of the Community Patch Project. Those files
adapt the Community Patch's screens to EUI. This project merges them into the EUI DLC instead of
asking players to enable a separate mod.

**InfoAddict (v 22)** - by Rob K (robk). InfoAddict records historical data and shows it as graphs,
a world factbook and a relationship map. The files in `InfoAddict\Mods\InfoAddict (v 22)` are
byte for byte the Workshop release, including the author's `InfoAddictReadMe.txt`. Original thread:
<https://forums.civfanatics.com/showthread.php?t=391069>. Workshop item:
<https://steamcommunity.com/sharedfiles/filedetails/?id=77002732>.

**zero-nine** - whose Community Patch + EUI pack for 5.4.8 established the pieces this project
continues: the CP only happiness display in `TopPanel`, the EUI option label fallback in
`OptionsMenu`, the highlight styles file, and the general shape of the merged screen set. The merge
was re-ported to release 5.5 here.

**Firaxis Games and 2K** - Civilization V and all of its art, text and audio belong to them. This is
an unofficial fan project. It is not affiliated with, endorsed by or supported by Firaxis, 2K, Steam,
bc1, Gazebo or robk.

## What this project changed

The merged EUI package is the 5.5 EUI release plus the following. Everything else in `UI_bc1` is
upstream and unchanged.

Copied from `(3a) VP - EUI Compatibility Files` (the full list is in
`community-patch-eui-ia/eui/merge.json`): the compatibility versions of `CityBannerManager`,
`CityStateDiploPopup`, `CityStateStatusHelper`, `CityView`, `DiploCorner.xml`, the EUI libraries,
`IconSupport`, `LeaderHeadRoot.xml`, `NotificationPanel`, `PlotHelpManager`, `TradeLogic`,
`UnitFlagManager`, `UnitPanel`, `TopPanel.xml`, the improved tech tree, four `DC45_*.dds` icons, and
the EUI and top panel text files.

Patched (the diffs are in `community-patch-eui-ia/eui/patches`):

- `CPEUI/DiploCorner.lua` - keeps the Force Resync button usable: it no longer disables itself when
  the DLL refuses, it refreshes on every event that can change the answer, and it reappears after a
  resync reload. Adds the build stamp.
- `LeaderHead/LeaderHeadRoot.lua` - starts the InfoAddict screens, because a DLC never runs the mod
  entry point that would normally start them.
- `TopPanel/TopPanel.lua` - classic happiness number and tooltip for a Community Patch only game,
  behind the existing Vox Populi check.
- `Options/OptionsMenu.lua` - readable labels for EUI options when the text keys are missing.
- `GameSetup/LoadScreen.lua` - clears `MapModData` on the load screen, as the compatibility layer
  does, so includes do not cache into a table the game replaces later.

Added by this project: `CPEUI.Civ5Pkg` (the package that loads this project's own folder and text),
`Core/Highlights.xml` (highlight styles), `Text/CPEUI_vp_keys.xml` (English fallback keys), and the
build stamp data file `CPEUI/CPEUI_BuildInfo.lua` generated at build time.

Adapted for the InfoAddict DLC: `InfoAddict.Civ5Pkg`, which makes the game load the untouched mod
folder inside the DLC, and the leader screen start-up hook above. InfoAddict's own files are
unmodified.

## Terms

- The Community Patch Project repository is licensed under the GNU General Public License version 3,
  with the project EULA reproduced in `License.rtf`. This repository is a fork of it and follows the
  same terms.
- EUI is free to use and redistribute with credit to bc1.
- InfoAddict is redistributed unmodified with its author's readme included. If robk asks for it to be
  removed, it will be removed from this repository and from future releases.
- Nothing here is for sale. Do not repackage these releases for sale, and keep the authors' names and
  links with any copy you share.
- The releases contain data only: Lua, XML, textures and text. They contain no executables, batch
  files or scripts.
