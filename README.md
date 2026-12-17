# Dr K's Perk Beverages

The perk machines and perk bottles for **Dr K's SPZombies**: Jugger-Nog, Speed Cola, Double Tap Root Beer, Deadshot Daiquiri, Stamin-Up, Quick Revive, Mule Kick, Widow's Wine and PHD Flopper. Each machine hums, lights up with the power, plays its jingle, and sells its perk with the full drink in first person.

Version 0.2.0, for **SPT 4.1.6**. Made by **Kenner**.

> **On its own this mod adds nothing to your game.** It's the perk side of Dr K's SPZombies: the machines stand on the zombies maps and only work there. Nothing appears in your hideout, at traders, in loot or on the flea market. The only way a perk bottle reaches your normal character is Dr. K's Lab in SPZombies.

## Perk bottles in normal raids

Bottles bought in Dr. K's Lab are mailed to your normal character. Take one into a raid and drink it there (it can't be drunk anywhere else); its effect lasts that one raid.

| Bottle | In a raid |
|---|---|
| Jugger-Nog | Every limb takes 20% less damage |
| Speed Cola | Mag Drills +20 (faster mag loading and unloading) |
| Double Tap Root Beer | Every weapon skill +20 |
| Deadshot Daiquiri | Recoil Control and Aim Drills +20 |
| Stamin-Up | More stamina, and it comes back faster |
| Quick Revive | Your health slowly comes back |
| Mule Kick | Carry 25% more weight |
| Widow's Wine | Poison can't touch you (no poisoning or toxins) |
| PHD Flopper | No fall damage |

## Requirements

| Mod | Version | Why |
|---|---|---|
| SPT | 4.1.x (made on 4.1.6) | |

Used by [Dr K's SPZombies](https://github.com/Kennerz77/KennerZombiesSPT), which needs this mod.

## Installing

1. Close the game and the SPT server.
2. Extract the zip into your SPT folder (the one with the `SPT_Runtime` folder). You should end up with:
   - `BepInEx\plugins\PerkBeverages\`
   - `SPT_Runtime\user\mods\PerkBeverages\`
3. Start the server, then the game.

## Settings (F12)

- **Volume:** Jingle, Sting, Hum, Power-on, Sparks (no power), Purchase and Drinking.
- **HUD:** where your perk icons sit on screen, and their size.

## Compatibility

- Never changes another mod's files, settings or load order.
- Works with Fika co-op as it is; Fika itself isn't changed.

## Uninstalling

Delete `BepInEx\plugins\PerkBeverages\` and `SPT_Runtime\user\mods\PerkBeverages\`. Perk bottles are never written into your profile files: the mod keeps them in its own folder and puts them back while it's installed. Without it they're simply gone, and your profile is as if the mod was never there.

## Credits

- **Perk machines, bottles, icons, jingles and sounds:** third-party game assets, exported with Greyhound and GrayWolf. This is a free, non-commercial fan mod; all third-party assets belong to their respective owners.
- Made by Kenner.

## Changelog

- **0.2.1:** brighter perk bottles that look like real drinks; the label faces you while you drink; the Mule Kick machine's bottles look right; fixed a stutter the first time you open a menu in a raid.
- **0.2.0:** perk bottles bought in Dr K's SPZombies (Dr. K's Lab) can be drunk in normal raids, each with its own effect for that raid; the PHD Flopper machine no longer glows in the dark; bottles are kept out of your profile files, so uninstalling leaves nothing behind; new bottle pictures.
- **0.1.0:** first release, as part of Dr K's SPZombies.
