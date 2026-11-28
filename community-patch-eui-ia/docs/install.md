## What is in the release

| File/folder | What it is |
|---|---|
| `UI_bc1\` | EUI with the Community Patch compatibility layer merged in. |
| `InfoAddict\` | InfoAddict (v 22) by robk, unmodified, packaged as a DLC. |
| `INSTALL.md` | The installation steps. Also in [install guide](community-patch-eui-ia/docs/install.md). |
| `CREDITS.md` | Authors, terms. Also in [credits](community-patch-eui-ia/docs/credits.md). |
| `SHA256SUMS.txt` | Checksums of files. |

## Part 0 - requirements

- Civilization V with all expansions and DLC, Brave New World included.
- The release archive of this project, which contains `UI_bc1\`, `InfoAddict\`, `INSTALL.md`, `CREDITS.md` and `SHA256SUMS.txt`.
- The official Vox Populi installer for release 5.5, or an existing Community Patch 5.5 installation.

Paths used below:

- Game folder example: `C:\Program Files (x86)\Steam\steamapps\common\Sid Meier's Civilization V`
- User folder example: `C:\Users\<your user>\Documents\My Games\Sid Meier's Civilization 5`

## Part 1 - install the Community Patch

Run the Vox Populi installer and choose **Community Patch only**.
Do **NOT** choose "Vox Populi (with EUI)" or "Vox Populi (no EUI)". Those options install their own `UI_bc1` and `VPUI` packages and the `(3a)` compatibility mod, which this project replaces.

## Part 2 - stop Community Patch from replacing the EUI screens

1. Open `Documents\My Games\Sid Meier's Civilization 5\MODS\(1) Community Patch`. If it doesn't exist, run Civ V, go into MODS and wait for it to finish downloading. 
2. Rename the folder `LUA` to `LUA.disabled`.

## Part 3 - remove previous UI DLCs

In the **game folder**, delete or move out of `Assets\DLC`:

- `VPUI` - the Vox Populi user interface package from the official installer.
- Any previous EUI installation, including the one from the official Vox Populi installer.
- Any previous InfoAddict-as-DLC installations.

In the **user folder**:

- Remove `MODS\(3a) VP - EUI Compatibility Files` if it exists.
- Delete `Text\VPUI_tips_en_us.xml` if it exists.

## Part 4 - copy the two DLC folders

1. Unpack the release archive and copy the folders `UI_bc1` and `InfoAddict`.
2. Paste them into `...\Sid Meier's Civilization V\Assets\DLC`.

You should end up with `Assets\DLC\UI_bc1\` and `Assets\DLC\InfoAddict\`, each containing its `.Civ5Pkg` file.

## Part 5 - clear the game cache

Delete the folder `Documents\My Games\Sid Meier's Civilization 5\cache`. The game rebuilds it on the next start. Skipping this step is the most common reason for a black screen or a stale interface.

## Part 6 - start the game

1. Start Civilization V through Steam and choose **DirectX 10 & 11**.
2. Open `MODS` and enable `(1) Community Patch (v. 152)`. Do **NOT** enable `(3a)`, Vox Populi or InfoAddict.
3. Start a single player game to check the setup before you play multiplayer.

You should see:

- The usual EUI interface layout.
- InfoAddict button (if installed). Clicking it opens InfoAddict graphs.
- The Community Patch features, such as the Worker Planner button, which work as usual.

## Playing multiplayer

1. Every player installs the same release, the same game version and the same Community Patch version.
2. The host enables `(1) Community Patch (v. 152)` in `MODS`, then creates the multiplayer game.

## Rollback

1. Delete `Assets\DLC\UI_bc1` and `Assets\DLC\InfoAddict`.
2. Rename `MODS\(1) Community Patch\LUA.disabled` back to `LUA`.
3. Delete the `cache` folder.