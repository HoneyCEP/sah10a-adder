# SAH-10A Adder

A light two-seat attack helicopter for **Nuclear Option**: slim, on skids, quick to turn. A Viper for 2082; its looks nod to the AH-1Z.

![SAH-10A Adder](media/hero.jpg)

**Pre-release.** Made for game version 0.35. Multiplayer is **not tested yet**; expect that everyone on the server needs the mod.

**[Download the newest version](https://github.com/HoneyCEP/sah10a-adder/releases)**: open the release and take `SAH10A_Adder.zip` under "Assets".

## What you get

- Rank 1, price 32M, crew of two. It is in the same hangars as the Chicane
- Its own flight model, tail rotor and fixed skids
- Two choices in the chin turret: a 20 mm rotary cannon with 1200 rounds, or a drum with two guns, a 12.7 mm rotary gun with 2000 rounds and a 40 mm grenade launcher with 360. Both turn 110 degrees to each side and follow the sight
- Four pylons under the wings and a rail on each wing tip, for the game's own missiles, rockets, gun pods and jammer
- Radar pod for the right wing tip. Without it the Adder has no radar and cannot carry radar guided missiles
- AAM-21 Estoc, its own small radar guided air-to-air missile for helicopters; needs the radar pod
- Five ready loadouts: Tank hunt, Close support, Rockets, Escort, Escort with radar
- Own cockpit with one wide screen, start-up film, weapon page and damage picture
- Doors that open, and damage and break-up in the style of the game
- Eight skins: four for Boscali, four for Primeva

![Skins](media/skins.jpg)

![Close up](media/near.jpg)

![From behind](media/rear.jpg)

![Cockpit](media/cockpit.jpg)

The pictures were taken in the editor, not in the game. The glass is darkened in them.

**More weapons:** if [Kuznia Arsenal](https://github.com/HoneyCEP/kuznia-arsenal) is installed, the Adder can carry weapons from it too. It is optional.

## Install

**You need:** Nuclear Option 0.35, BepInEx 5 and [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases) 2.2.2 or newer.

1. Close the game.
2. Download `SAH10A_Adder.zip` from Releases.
3. Unpack it into `BepInEx/plugins/SAH10A_Adder/`. Keep the `.nobp` and the `.dll` together.
4. Updating? Delete the old `.nobp` first, so only one version is there.

## Known limits

- Multiplayer has not been tested.
- This is an early version. Flight model, price and weapons may still change.

Found a problem? Open an issue and add your `BepInEx/LogOutput.log`.

## How it was made

- **AI-assisted.** The model, textures, code and builds were made with substantial help from an AI agent (Claude), directed and flight-tested by HoneySelect.
- The airframe, the chin guns, the radar pod, the Estoc and all textures in the mod were made for it. Drawings and photos of the real AH-1Z were used for looking and measuring only and are not included.
- Seats, crew, cockpit instruments, sounds, effects and other stock parts are the game's own. They are linked through Blueprinter and are not included as files. Some settings and prefabs are edited copies of the game's, made with Blueprinter.
- `AdderRules.dll` is a small helper. It is written to act on the Adder only and leaves the game's own aircraft and weapons as they are. Its full source is in [`src`](src).

## Credits

- HoneySelect: idea, design direction, testing
- nikkorap: [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases)
- Shockfront Studios: Nuclear Option

A fan project, not affiliated with Shockfront Studios. Terms of use: [LICENSE.md](LICENSE.md).
