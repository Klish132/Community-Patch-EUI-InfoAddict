## What is in the release

| File/folder | What it is |
|---|---|
| `UI_bc1\` | EUI with the Community Patch compatibility layer merged in. |
| `InfoAddict\` | InfoAddict (v 22) by robk, unmodified, packaged as a DLC. |
| `INSTALL.md` | This page. |
| `CREDITS.md` | Authors and terms. |
| `SHA256SUMS.txt` | Checksums of files. |

## Part 0 - requirements

- Civilization V with all expansions and DLC, Brave New World included.
- The release archive of this project, which contains `UI_bc1\`, `InfoAddict\`, `INSTALL.md`, `CREDITS.md` and `SHA256SUMS.txt`.
- **Single player:** the official Vox Populi installer for release 5.5, or an existing Community Patch 5.5 installation.
- **Multiplayer:** the community "CP Only" modpack of Community Patch 5.5, which installs the Community Patch as a DLC. See Part 1.

Paths used below:

- Game folder example: `C:\Program Files (x86)\Steam\steamapps\common\Sid Meier's Civilization V`
- User folder example: `C:\Users\<your user>\Documents\My Games\Sid Meier's Civilization 5`

## Part 1 - install the Community Patch

Single player and multiplayer install the Community Patch differently. Pick one path: the Community Patch mod and the modpack both contain the Community Patch, so do not install both at the same time.

### Single player

Run the Vox Populi installer and choose **Community Patch only**.

Do **NOT** choose "Vox Populi (with EUI)" or "Vox Populi (no EUI)". Those options install their own `UI_bc1` and `VPUI` packages and the `(3a)` compatibility mod, which this project replaces.

### Multiplayer

Civilization V does not load normal mods in multiplayer. The Community Patch has to be installed as a DLC instead: a modpack, packed by the community, that contains the Community Patch.

1. Download the **CP Only** modpack for **5.5** from the community thread:
   [VoxPopuli Modpacks (Designed to be used primarily in multiplayer)](https://forums.civfanatics.com/threads/voxpopuli-modpacks-can-be-used-to-play-multiplayer-games-last-update-5-5.685164/).
2. Install it the way that thread describes: extract the modpack folder into `...\Sid Meier's Civilization V\Assets\DLC`. Do not put it in `MODS`.
3. Do not enable the Community Patch in `MODS` when you play multiplayer.

The modpack is a separate community download. This project does not include it or support it; ask in that thread if the modpack itself does not work.

## Part 2 - stop Community Patch from replacing the EUI screens

**Single player only.** Skip this part if you installed the multiplayer modpack.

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

Delete the folder `Documents\My Games\Sid Meier's Civilization 5\cache`. The game rebuilds it on the next start. Skipping this step is the most common reason for a black screen or a stale interface. Delete it before every multiplayer session.

## Part 6 - start the game

1. Start Civilization V through Steam and choose **DirectX 10 & 11**.
2. **Single player:** open `MODS` and enable `(1) Community Patch (v. 152)`. Do **NOT** enable `(3a)`, Vox Populi or InfoAddict.
3. **Multiplayer:** do not open `MODS`. Choose `Multiplayer` from the main menu.
4. Start a game to check the setup: a single player game if you installed the Community Patch mod, a multiplayer game if you installed the modpack.

You should see:

- The usual EUI interface layout.
- InfoAddict button (if installed). Clicking it opens InfoAddict graphs.
- The Community Patch features, such as the Worker Planner button, which work as usual.

## Playing multiplayer

Multiplayer runs the Community Patch from the modpack DLC, not from the `MODS` menu.

1. Every player installs the same CP Only 5.5 modpack, the same release of `UI_bc1` and `InfoAddict`, and deletes the `cache` folder.
2. Do not enable any mod in `MODS`. The modpack DLC loads on its own.
3. The host creates the multiplayer game, and the other players join.
4. Compare `SHA256SUMS.txt` on every machine to confirm that all players run identical files.
5. When the game drifts out of sync, the **host** presses the **Force Resync** button in the diplomacy corner. The Community Patch DLL schedules a resync at the next turn roll, every client reloads and rejoins the same turn.

Clients do not have the button; CP 5.5 refuses resync requests from clients by design.

## Rollback

1. Delete `Assets\DLC\UI_bc1` and `Assets\DLC\InfoAddict`.
2. **Single player:** rename `MODS\(1) Community Patch\LUA.disabled` back to `LUA`.
3. **Multiplayer:** delete the CP Only modpack folder from `Assets\DLC`.
4. Delete the `cache` folder.
