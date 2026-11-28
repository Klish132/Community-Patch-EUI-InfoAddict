# Installation

This page installs the Community Patch, the merged EUI DLC and the InfoAddict DLC so they all work
together. Follow the parts in order; each part says what you should see before you continue.

Two folders change the game: `UI_bc1` replaces the user interface, and `InfoAddict` adds the graphs.
The Community Patch stays a normal mod in your `MODS` folder, exactly as the Vox Populi project ships
it.

## Part 0 - before you start

- Civilization V with all expansions and DLC, Brave New World included.
- The game launched at least once in **DirectX 11**. CP 5.5's executable hooks are proven on the
  DirectX 11 build, and this setup is tested there only.
- The release archive of this project, which contains `UI_bc1\`, `InfoAddict\`, `INSTALL.md`,
  `CREDITS.md` and `SHA256SUMS.txt`.
- The official Vox Populi installer for release 5.5, or an existing Community Patch 5.5.0
  installation.

Paths used below:

- Game folder example: `C:\Program Files (x86)\Steam\steamapps\common\Sid Meier's Civilization V`
- User folder: `C:\Users\<your name>\Documents\My Games\Sid Meier's Civilization 5`

## Part 1 - install the Community Patch

Run the Vox Populi installer and choose **Community Patch only**. That option installs:

- `MODS\(1) Community Patch` - the mod, its database changes and its DLL.
- `MODS\(5) Modpack Maker for VP` - not used by this project; harmless if present.
- A modified `Assets\DLC\Expansion2\Expansion2.Civ5Pkg` - the Vox Populi variant of the base
  package, which fixes city-state audio and adds text. It does not replace any game code.

Do **not** choose "Vox Populi (with EUI)" or "Vox Populi (no EUI)". Those options install their own
`UI_bc1` and `VPUI` packages and the `(3a)` compatibility mod, which this project replaces.

If you already have a Vox Populi installation of any kind, remove the parts listed in Part 5 after
installing this project's files.

## Part 2 - stop CP from replacing the EUI screens

The Community Patch mod ships its own copies of about a dozen vanilla screens. They load after any
DLC, so they would replace EUI's screens with plain ones. Rename CP's `LUA` folder:

1. Open `Documents\My Games\Sid Meier's Civilization 5\MODS\(1) Community Patch`.
2. Rename the folder `LUA` to `LUA.disabled`.

The screens CP needs for a Community Patch only game live in `Core Files\New UI`, not in `LUA`, so
this loses nothing except the plain screens.

If the folder is already called `LUA.disabled`, you are done with this part.

## Part 3 - remove old user interface packages

The game can only run one set of these screens at a time. In the **game folder**, delete or move out
of `Assets\DLC`:

- `UI_bc1` - a previous EUI installation, including the one from the official Vox Populi installer.
- `VPUI` - the Vox Populi user interface package from the official installer.
- `VP_MODPACK` or any other `*MODPACK*` folder - modpack outputs.
- `InfoAddict DLC` or `InfoAddict DLC (with dll)` - older attempts at packaging InfoAddict.

In the **user folder**, also do this:

- Remove `MODS\(3a) VP - EUI Compatibility Files` if it exists. This project contains those files
  already, and an enabled `(3a)` would replace the merged screens with a different version.
- If you subscribed to **InfoAddict** on the Steam Workshop, unsubscribe from it or delete
  `MODS\InfoAddict (v 22)`. This project installs its own copy, and two copies of InfoAddict would
  both try to run.
- Delete `Text\VPUI_tips_en_us.xml` if it exists.

## Part 4 - copy the two DLC folders

1. Open the release archive and copy the folders `UI_bc1` and `InfoAddict`.
2. Paste them into `...\Sid Meier's Civilization V\Assets\DLC`.

You should end up with `Assets\DLC\UI_bc1\` and `Assets\DLC\InfoAddict\`, each containing its
`.Civ5Pkg` file at the top level.

## Part 5 - clear the game cache

Delete the folder `Documents\My Games\Sid Meier's Civilization 5\cache`. The game rebuilds it on the
next start. Skipping this step is the most common reason for a black screen or a stale interface.

## Part 6 - first start

1. Start Civilization V through Steam and choose **DirectX 10 & 11**. Starting
   `CivilizationV_DX11.exe` directly can make the game fall back to DirectX 9.
2. Open `MODS` and enable **only** `(1) Community Patch`. Leave `(3a)`, Vox Populi and every other mod
   disabled.
3. Start a single player game to check the setup before you play multiplayer.

You should see:

- The EUI interface: an icon based top panel, the EUI city banners, and the EUI minimap corner.
- A green alert at the end of the load screen:
  `[CP-EUI] 0.1.0 | files <fingerprint> | built <date>`. The same line appears in `Lua.log`.
- The information drop down (the scroll button under the turn counter) contains **InfoAddict** with
  its own icon. Opening it shows the historical graphs.
- The Community Patch extras, such as the Worker Planner button, work as usual.

If any of that is missing, see the troubleshooting table below.

## Playing multiplayer

1. Every player installs the same release, the same game version and the same Community Patch
   version.
2. The host enables `(1) Community Patch` in `MODS`, then creates the multiplayer game.
3. Compare the build stamp on every machine. Same version and same file fingerprint means the
   installs match; `SHA256SUMS.txt` in the release confirms the files themselves.
4. When a game drifts out of sync, the **host** presses the Force Resync button in the diplomacy
   corner. The Community Patch DLL schedules a resync at the next turn roll, every client reloads and
   rejoins the same turn.
5. Clients do not have the button. CP 5.5 refuses resync requests from clients by design, so recovery
   is host driven.

## Rollback

1. Delete `Assets\DLC\UI_bc1` and `Assets\DLC\InfoAddict`.
2. Rename `MODS\(1) Community Patch\LUA.disabled` back to `LUA`.
3. Delete the `cache` folder.
4. If you want the official setup back, run the Vox Populi installer again and choose the component
   you want.

Nothing in the user folder or in your saves is changed by this project.

## Troubleshooting

| What you see | What to do |
|---|---|
| The interface looks like the plain game, not EUI | CP's `LUA` folder is still active. Rename it to `LUA.disabled` (Part 2). |
| The interface looks almost right but some screens are plain | An old `UI_bc1`, `VPUI` or `(3a)` is still installed or enabled. See Parts 3. |
| No InfoAddict entry in the drop down | The `InfoAddict` folder is not in `Assets\DLC`, or a Workshop copy of InfoAddict is still in `MODS`. Check `Lua.log` for a line starting with `[CP-EUI]`. |
| InfoAddict opens but its graphs are empty | InfoAddict only records data for games started after it was installed. Start a new game. |
| No Force Resync button | You are the client, or you are in single player. Only the host can schedule a resync. |
| The game crashes while loading | The game version and CP version do not match, or two user interface packages are installed. Check `Lua.log` and `Database.log`, then re-read Parts 1 to 3. |
| Black screen at launch | Delete the `cache` folder (Part 5) and delete any old `UI_bc1`/`VPUI` from `Assets\DLC`. |
| Raw `TXT_KEY_` text on screen | The text package did not load. Report it with `Lua.log` and `Database.log`. |
| Multiplayer desyncs immediately | The players run different files. Compare the build stamp and `SHA256SUMS.txt`. |

The game writes `Lua.log` and `Database.log` to `Documents\My Games\Sid Meier's Civilization 5\Logs`.
Attach both files when you report a problem, together with the build stamp line.
