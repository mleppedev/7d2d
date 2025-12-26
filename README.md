# 7 Days to Die – AutoDepositNpc

Small server-safe mod that deposits items from a player’s **backpack** into nearby storage when talking to a dedicated NPC (a Jen-derived trader).

## What it does

- Trigger: talk to the custom trader `npcAutoDepositJen`
- Action: moves items from the player **bag/backpack** into nearby storage containers
  - fills existing compatible stacks first
  - then uses empty slots (splitting by max stack size)
- Respects secure container permissions server-side
- Supports blacklist by item name and/or item id

## Folder layout

- `mods/AutoDepositNpc/`
  - `ModInfo.xml`
  - `Config/settings.ini`
  - `Config/entityclasses.xml` (defines `npcAutoDepositJen`)
  - `Dlls/` (built output; ignored by git)
- `tools/AsmInspector/` helper tool used to inspect game assemblies

## Build

From `mods/AutoDepositNpc/src`:

- `dotnet build -c Release`

The build produces `AutoDepositNpc.dll` and `0Harmony.dll` and copies them into `mods/AutoDepositNpc/Dlls/`.

## Install (server)

Copy the folder `mods/AutoDepositNpc` into your server’s `Mods` directory:

- `.../7DaysToDie/Mods/AutoDepositNpc/`

Restart the server.

If you see any client-side weirdness, you can also copy the same folder to each client under their local `Mods/`.

## Spawn the dedicated NPC

In game console (`F1`), as admin:

- `dm`
- `spawnentity npcAutoDepositJen 1`

Talk to it to trigger the deposit.

## Configuration

Edit `mods/AutoDepositNpc/Config/settings.ini`:

- `Radius`, `YRadius`
- `FillExistingStacksOnly` (`false` = move everything possible)
- `OnlyPlayerStorage`
- `BlacklistItemNames` (comma-separated)
- `BlacklistItemIds` (comma-separated)
- `AllowedTraderEntityClassName` (comma-separated list; default is `npcAutoDepositJen`)

## Notes

- For singleplayer testing, launch the game **without EAC**.
- The custom NPC name may vary by game version; the mod logs the activated trader entity class name to help troubleshooting.
