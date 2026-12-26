# Man's Last Stand: where it stands

Date: 26 December 2026. Version 0.1.0, first playable version.

Start the game: `Game\Builds\Windows\MansLastStand.exe`. The design and the reasons behind it are in `docs\GAME-DESIGN.md`.

## What works

- **One whole game, from the first furnace to the last battle above Earth.** About an hour on Normal. It ends in victory or defeat.
- **Earth:** build a base, dig metal, make power, grow a city, command vehicles, two rival nations, fog of war.
- **Research:** 34 technologies in five ages, from the Industrial Age to the Interstellar Age.
- **Space:** the solar system and 13 other stars, colonies, surveys and discoveries, trade and pacts, friendly and hostile civilizations.
- **Ship designer:** six hulls, every slot is chosen by the player, the ship on the screen changes with it.
- **Space battles** the player commands or leaves to the officers. If orbit is lost, the armada lands and the fight goes on on the ground.
- **Everything is our own work:** models, textures, icons, sound effects and five pieces of music are made by the scripts in `Art\`. Nothing was downloaded or bought. The one exception is the lettering: that is Bahnschrift, a font that is part of Windows.
- Save, load, autosave, settings, three levels of difficulty, a page with the keys.

## What was checked, and how

| Check | Result on 26 December |
|---|---|
| Tests of the rules (`tools\bench.sh 0 x -test`) | 129 passed, 0 failed |
| Virtual mouse and keyboard through the real screen (`tools\ui.sh`) | 51 passed, 0 failed |
| Whole games played by the scripted player in the real build (`tools\play.sh`) | 4 games, 0 errors: Normal won three times, Hard lost once. The last one ran on the final build, the others on builds from the same day |
| Difficulty, scripted player, rules only (`tools\bench.sh`) | Easy 12 of 12 won, Normal 16 of 16, Hard 8 of 16 |
| Fixed pictures of 40 scenes (`tools\round.sh`) | 0 errors, looked at. The last two small fixes came after the full round; the space scenes were taken again |
| Plain start, no test options | Opens full screen (2560 x 1600), no errors |
| Speed at 2560 x 1600, best pictures | 75 to 206 frames per second in the scenes tried |

## What was not checked

- **Nobody has listened to the sound.** Loudness, loops and frequencies were measured. Whether it sounds good is for a person to say.
- **No person has played it yet.** The scripted player knows the rules, so a new player will find it harder than the numbers say.
- Only tried on this PC (RTX 5050 Laptop), in a 1600 x 900 window and full screen. Other screens and slower computers are untested.
- The interface is in English only.

## Open questions for the owner

1. The name. It was heard by voice as "humans man's last stand"; the game now says "Man's Last Stand" (one place to change: `GameInfo.Title`, plus the menu).
2. The third game they had in mind as an example and could not remember.

## Ideas for later

Troops on other worlds, walking on planets, more alien civilizations, a longer campaign, more maps for Earth, Dutch texts, an installer.

## How to work on it

- `tools\unity.sh setup|build` prepares the project and makes the Windows build (about 20 seconds after the first time).
- `tools\shots.sh <scenes> [name]`, `tools\ui.sh`, `tools\play.sh [name] [difficulty] [seed]`: pictures and logs land in `Logs\`. Test runs keep their saves in a folder of their own.
- Rules: `Game\Assets\Game\Sim` (no Unity in it). Numbers: `Game\Assets\Game\Resources\Data`.
- Models: `Art\*.py` with Blender. Sound: `Art\make_sfx.py`, `Art\make_music.py`.
