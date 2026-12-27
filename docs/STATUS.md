# Man's Last Stand: where it stands

Date: 27 December 2026. Version 0.8.2: how to send ships through the Great Ring. 0.8.1: orders for whole fleets, and a list of all ships. 0.8.0: every new game is another world. The expansion of four parts (`docs\EXPANSION.md`) was finished with 0.6.0.

Start the game: `Game\Builds\Windows\MansLastStand.exe`. The design and the reasons behind it are in `docs\GAME-DESIGN.md`.

## New in 0.8.2

- **The owner got stuck at the Great Ring:** it was built, two ships stood beside it, and nothing said how to send one through. The only way was to open the star map, choose the other galaxy at the bottom and right click its first star. The goal still said "find the fifth sign", which was found long before.
- **The ring can be clicked.** Its panel names every place it leads to, new places first, with a button for each ship at home: "Send Bulwark". A right click on the ring sends the chosen fleet, or shows the panel when there is more than one place to go.
- **Every fleet with a Warp Drive has "Fly to The Garden" and "Fly to The Lantern" in its panel,** wherever it is. It finds the way to the ring by itself.
- **The ship is seen to fly into the ring, and we come out with it** under the other sun, in the star system and on the star map.
- **The goal changes its text when its first part is done,** and every goal has a button "Show me" that goes to the place where it is done.
- When the ring leads to a place no ship of ours has seen, a message says so, every five minutes until one is on its way.

Checked on 27 December: rules 224350 checks passed, 0 failed (14 new, on a copy of the owner's game with the ring open); the way through the ring and home clicked in that copy, 16 of 16; the fleet orders of 0.8.1 again, 0 errors; virtual mouse 165 of 165; the tutorial pupil finishes in six runs, 0 errors; difficulty unchanged: Easy 16, Normal 12, Hard 9 of 16 won; two whole Normal games in the real build, one to minute 80 and one lost to the armada at minute 60. Not checked: no person has used the ring this way yet, and the scripted player did not reach it in the real build.

## New in 0.8.1

The owner, after playing 0.8.0: "When I'm splitting the home fleet into a task force and they get at their destination, I need to have a button when I press the task force to go home. And then also another one to rejoin home fleet. Also, I have no way to look at what all my ships are doing."

- **Go home** and **Rejoin Home Fleet** stand in the panel of a fleet, right under its name, on the star map and in the star system, at a star and on the way. "Go home" flies back to our own sun and stays a fleet of its own. "Rejoin" flies to the Home Fleet wherever it is, follows when that flies on, and becomes a part of it. A fight on the way that is won does not end the order; a lost one does. The hint says how long it takes and warns when enemy ships are on the way. An explorer without a warp drive comes back from another planet with the same button.
- **All ships** (L, the button with the three ships on the left, or the button above the list of fleets): every ship and fleet with what it does and how long that still takes, those without orders on top, then the busy ones, then what is on the slipway. Buttons on top show only the ones without orders, the warships, the colony ships, the explorers or the barges. Go home, Rejoin and Show stand in every row.
- **A number on that button** counts barges and colony ships that wait for orders. Warships and explorers do not count, they may stand still on purpose.
- **The Home Fleet stays the Home Fleet when it flies away.** Before, the game forgot which one it was, and the next warship started a second fleet with the same name. Now warships that are built meanwhile wait at home as the Home Guard. Task forces are numbered from 1; two ships of one design get different names.
- "Join all here" keeps the Home Fleet's name, whichever fleet asks for it.
- Repaired: "go to that ship" did not choose the ship when it was at a star we were not looking at.
- Games that are going on continue; the largest fleet called Home Fleet is the Home Fleet again.

Checked on 27 December: rules 224336 checks passed, 0 failed (77 of them new: orders home and back, a Home Fleet that flies on, a fight on the way won and lost, and a copy of the owner's game with 11 fleets); the new buttons and the list clicked in that copy, 18 of 18; virtual mouse 164 of 164 on a random world; the tutorial pupil finishes all phases in six runs, 0 errors; one whole Normal game in the real build to minute 80, 0 errors; difficulty with the scripted player, 16 games each, rules only: Easy 16 won, Normal 12, Hard 9, the same as 0.8.0. Not checked: no person has used the new buttons yet.

## New in 0.8.0

- **Every new game has its own land,** drawn by the game itself: eight kinds (a mountain chain, straits, an inland sea, rivers, table mountains, lakes, a crater, fjords), with the three powers in other corners each time. Every land is checked before you get it: all bases can reach each other, and there is room and ore to start.
- **Home is not always Earth.** The world, its moon, its sun and the other planets get their own names and order. Nine climates change the ground, the trees, the water, the sky and how the world looks from space: green, autumn, dry, savanna, snow, jungle, ash, violet, teal. About one game in seven is still Earth, with a new land. Every home has one small gift, for example towns that grow 20% faster.
- **All 23 peoples of other stars are in every game** (it was a draw of 19 before), at 50 stars instead of 44, most of them with new places and names.
- **The New game window shows the world first:** the globe, its name and sun, the land as a map, its gift. "Another world" draws a new one, "Earth" gives Earth.
- The film, the tutorial and every text use the names of the new home.
- **Games that are already going on keep exactly their map, stars and peoples.** The old land comes out bit for bit the same.

Checked on 26 December: rules 224259 checks passed, 0 failed (240 new games: 240 different lands, 197 other homes, 43 times Earth; saved games of 0.3.0 to 0.6.0 played on, and a copy of the owner's game); virtual mouse 147 of 147 on random worlds; the tutorial pupil finishes on 9 random worlds, 0 errors; two whole games in the real build played to minute 80 with the armada beaten; difficulty with the scripted player, 16 games each, rules only: Easy 16 won, Normal 12, Hard 9 (0.7.0: 16, 13, 11). Every climate looked at in pictures. Not checked: no person has played a new world yet; in long games the scripted player still stops at the Great Ring for want of credits, so the second chapter was not played to its end on a new world.

## New in 0.7.1

- **The owner got stuck for want of ice:** four barges, none of them at a world that has it, and the colony ship needs 25. Nothing in the game said where to look. Now the telescopes see the main goods of worlds near the Sun before anybody has been there (never exotics, those stay a surprise): the list "Dig at:" of a barge shows their icons, the panel of a world names them, and where a price cannot be paid the hint names the places.
- **Advice by itself:** when a part we know how to build needs ice, helium-3 or rare metals that nobody has found, and no barge is on its way, a message says where to send one. Again every four minutes, no more.
- Checked with a copy of the owner's game: the message comes, a barge brings 25 ice from the Moon in about a minute and a half, the colony ship is built and settles. Rules 88938 checks passed, 0 failed; virtual mouse 147 of 147.
- The cities of the peoples, measured at last: 91 to 195 pictures a second at 1920 x 1080, with another copy of the game running beside it.

## New in 0.7.0

- **All 23 peoples of other stars build in their own way:** five ships each (interceptor to battleship), with their own gun and their own drive, three soldiers each (one that walks, one heavy, one that flies), and four kinds of building. 322 models; no two peoples share one. The two rivals on Earth, Volkar and Meridian, are human and use the machines everybody on Earth uses.
- **Every people has a city on its own world,** laid out its own way (rings, avenues, clusters, spirals, streets), on its own ground and under its own sky, with walkers in the streets and ships above it.
- **Where to see it:** "The peoples" in the main menu shows all of them, with pages for the city, the ships and the army. In a game: "See their city" in Diplomacy (G), in the panel of their home world and on the star map, for everybody we have met. A people that is angry with us does not let us in; an agent or a fleet of ours above their world can still look. The first visit pleases them a little.
- **Their soldiers come to Earth.** An alliance brings a guard of honour of three that follows our orders. Allies land soldiers when the Sarrakh land. Raiders whom nobody stops in orbit come down with two to six machines near our base.
- Peoples of our own level fly nothing larger than a frigate; the large ones are drawings until they are further. Peoples who cannot leave their world have drawings only.
- Games of 0.2 to 0.6 go on; their fleets get the new ships.
- For testing: the click test, the tutorial pupil, whole games and picture series run without a window (`QUIET=1`, `tools/quiet.sh`) and hardly touch the graphics card, so they can run while somebody plays.

Checked on 26 December: rules 88918 checks passed, 0 failed (with 57 saved games of 0.3.0 to 0.6.0 played on, and a copy of the owner's game of that evening); virtual mouse 147 of 147; the tutorial pupil finishes all phases, 0 errors; one whole Normal game in the real build played to minute 80 with the armada beaten; difficulty with the scripted player, 16 games each, rules only: Easy 16 won, Normal 13, Hard 11, the same as 0.6.0. Every city, ship and soldier was looked at in pictures. All of this without a window, because the owner was playing. Not checked: how fast the cities run with the graphics card to themselves, how the new parts sound, and no person has played 0.7.0. Known: in some long games the scripted player stops at the Great Ring because it has no credits left and does not sell its exotics; that was so in 0.6.0 as well.

## New in 0.6.0

- **The owner's twenty aliens** from their Alien Species Atlas are in the game: the face as portrait, the whole picture at a first contact and with a click on the face in Diplomacy. `GAME-DESIGN.md` has the list of which species became which people. One people is new for it (the Ilyxi), and there are now twelve peoples around us in every game instead of nine.
- **Somebody was here before us.** The barge on the Moon hits a black stone with a sign. Three more signs lie at other stars; together they are an address, and people dig a door out of the Moon. Press R to stand in front of it.
- **Teams walk through the door,** explore, and carry goods home. You can go along and see where they are. **The Great Ring** beside Earth does the same for fleets.
- **Two other galaxies,** nine stars each, with the same fog: the Lantern (star glass) and the Garden (living amber). They give the Glass Spire, the Prism Lance, Mirror Shields, Heartwood hulls, and **green worlds**: a dead colony can be made to bloom.
- **They notice us.** Every trip counts. First the old ones ask, then they demand, then they come through the ring. Friendship, Quiet Steps or a shut door keep them calm.
- **A second chapter.** Beating the armada ends the first one. Seven signs open the last door, and that is the end of the story; you can play on after it.
- **Research has 72 technologies in seven lines,** in seven ages. The tutorial has an eighth phase about the door (51 steps).
- Repaired: a right click on a world did nothing when a ship or the shipyard floated in front of it. The lists in Diplomacy and Intelligence stay where they were.
- Games of 0.2 to 0.5 go on. A game begun in 0.5 keeps its own nine peoples.


## New in 0.5.0

- **44 stars instead of 14, and 30 of them are different in every game.** Stars nobody has come near are lights in the mist; a star shows its name when a ship of ours has been next door.
- **Fifteen peoples in every game:** the two rivals on Earth, the four that were there, and nine more drawn from fourteen. Some are behind us (they cannot leave their world), some our equals, some far ahead. Each has a face, a temper, something it needs, something it sells, and one secret nobody else knows.
- **Diplomacy (G):** what they think of us, and why, line by line. Gifts, embassies, trade routes, pacts, alliances, teaching those who are behind, learning from those who are ahead, and war and peace with anybody. They speak first when you meet, and they ask for help now and then.
- **Intelligence (I):** build the agency, train agents, send them to watch, whisper, steal or sabotage, or keep them home against the spies of others. The chance to be caught is on the button. Whoever is caught makes people angry; you choose what to say then.
- **The Sarrakh hear us.** Every treaty and every secret makes their armada larger, and the panel says by how much.
- **Research has 57 technologies in six lines;** Espionage is new. Diplomacy and Espionage have levels that give more embassies, alliances and agents.
- The tutorial has a new phase about other peoples (seven phases, 45 steps).
- Games of 0.2, 0.3 and 0.4 go on; the new stars and peoples appear in them.

Checked on 26 December: rules 69076 checks passed, 0 failed (with 31 saved games of 0.3.0 and 0.4.0 played on); virtual mouse 101 of 101; the tutorial pupil finishes all phases; one whole Normal game in the real build won after 60 minutes; the owner's own save continued through the tutorial to the end, on a copy; difficulty with the scripted player, 16 games each, rules only: Easy 16 won, Normal 15, Hard 10. Not checked: no person has played 0.5.0, and nobody has listened to the sound.

## New in 0.4.0

- **The game starts earlier:** a town hall by a river, a windmill, homesteads and a school, before coal and engines. Six ages: Pioneer, Industrial, Electronic, Space, Interplanetary, Interstellar.
- **Every age asks three things of you, and then you choose a road** (one of three, for example Miners' Town, Scholars' Town, Market Town). The road stays for the rest of the game and opens the next age. The name of the age at the top shows how far you are; click it or press N.
- **Research has 51 technologies in five lines:** Industry, Society, Defence, Space, Diplomacy. The window shows all of it at once, with threads to what each one needs.
- **Bases you can visit** on the Moon, Mars, Europa, Titan and every other world you settle. Seven buildings to put there: Drill Hall, Greenhouses, Star Lab, Trade Hall, Barge Port, Shield Tower, Assembly Dome. A base gets one more place with every level.
- **The Orbital City** above Earth, in three levels. Friends and free traders dock there with offers: goods, science, a star chart, a good word.
- The tutorial teaches the town, the first graduation and the first base (six phases, 39 steps).
- Repaired: a click could get lost when a panel drew itself again at that moment. Panels now wait until the mouse button is up.
- Games of 0.2 and 0.3 go on. Ages that went by without a choice can still be given a road.

Checked on 26 December: rules 15062 checks passed, 0 failed; virtual mouse 79 of 79; the tutorial pupil finishes all phases with 0 errors; one whole Normal game in the real build won after 58 minutes; the owner's two saved games open, on copies; difficulty with the scripted player, 16 games each, rules only: Easy 16 won, Normal 15, Hard 9. Thirteen saved games of 0.3.0 played on by the scripted player: 11 won, and the 2 that were saved latest lost, because the armada is stronger now. Not checked: no person has played 0.4.0, and nobody has listened to the sound.

## New in 0.3.0

- **Rock** on Earth, dug by a Quarry on the grey places. Buildings cost metal and rock.
- **The first ship is a Mining Barge.** It costs nothing from space, so nobody can get locked in. Send it to a world and it goes round by itself: fly, look around, dig, bring home, again. A chosen ship is followed by the camera.
- **Worlds are a question mark until somebody has been there.** Then you see what is in the ground.
- **Three asteroid fields** (Vesta, Ceres, Hilda), each with its own mix. Ground gets poorer while you dig and recovers slowly.
- **Four goods from space:** ice (settlers need it), helium-3 (warp and fusion), rare metals (lasers, shields, large hulls), exotics. Each shows in the bar from the day it is found, and says where it comes from.
- **Exotic Metals**: finding exotics opens that research. Hulls of exotic alloy or starsteel are chosen in the ship designer, with new plating and the Lattice Shield.
- **Mines, quarries and industrial plants have three levels,** and the building grows with them.
- The tutorial teaches the quarry and the barge (32 steps). Saved games of 0.2.x go on: both saves of the owner were played to the end of the tutorial on copies.

Checked on 26 December: rules 12398 checks passed, 0 failed; virtual mouse 60 of 60; tutorial pupil through all phases, 0 errors; a whole Normal game in the real build won after 57 minutes; difficulty with the scripted player, 16 games each, rules only: Easy 16 won, Normal 14, Hard 9. Not checked: no person has played 0.3.0 yet, and nobody has listened to the sound.

## New in 0.2.1

- **The owner got locked in and that is repaired.** With everything learned and no exotics, every ship the designer proposed asked for exotics, and exotics only came from a colony. The buttons For war, Explore and Colony now stay within the exotics you have; Explore and Colony never need any before you have plenty. Their own saved game goes on: tested on a copy, to the end of the tutorial.
- The designer opens on a hull you can build, says how many exotics you miss, and the purple stone at the top says where exotics come from.
- Tests: with every number of technologies and 0 exotics each button gives a ship that can be built (967 rule checks).

## New in 0.2.0

- **Opening film**, 113 seconds, played by the game itself with its own piece of music. It tells what the game is about and ends with the four things to do. It starts before the tutorial and before the first new game; "Watch the intro" in the menu shows it again. Space skips it. There is no voice, the words are on the screen.
- **Tutorial in six phases, 31 steps:** First look, Industry, Knowledge, Neighbours, Leaving Earth, To the stars. The guide points at the button or the place, a step is done when the player did it. Skip step, Skip phase and Leave are always there. It saves like a normal game, and at the end you can go on in the same world.
- **Research works better:** a click puts a technology in line behind the one being studied, a click on one in the line does it first.
- Easy to change: the film is in `Resources/Data/intro.json`, the tutorial in `Resources/Data/tutorial.json`.
- The owner's plans for the expansion are written down in `docs/VISION.md`. Nothing of that is built yet; the ring in the film is only a picture of the idea.

## What works

- **One whole game, from the first furnace to the last battle above Earth.** About an hour on Normal. It ends in victory or defeat.
- **Earth:** build a base, dig metal, make power, grow a city, command vehicles, two rival nations, fog of war.
- **Research:** 57 technologies in six ages and six lines, from the Pioneer Age to the Interstellar Age.
- **Space:** the solar system and 43 other stars, mining barges, bases, an Orbital City, surveys and discoveries, fifteen peoples with diplomacy, war and espionage.
- **Ship designer:** six hulls, every slot is chosen by the player, the ship on the screen changes with it.
- **Space battles** the player commands or leaves to the officers. If orbit is lost, the armada lands and the fight goes on on the ground.
- **Everything is our own work:** models, textures, icons, sound effects and six pieces of music are made by the scripts in `Art\`. Nothing was downloaded or bought. The one exception is the lettering: that is Bahnschrift, a font that is part of Windows.
- Save, load, autosave, settings, three levels of difficulty, a page with the keys.

## What was checked, and how

| Check | Result on 26 December, version 0.2.0 |
|---|---|
| Tests of the rules (`tools\bench.sh 0 x -test`) | 258 passed, 0 failed |
| A pupil with a virtual mouse who does only what the guide points at (`tools\tut.sh`) | Finishes all six phases, also at 2560 x 1600, 0 errors |
| Film to tutorial: let it run out, or skip it in three different scenes | The tutorial opens every time, with its own music and the normal picture |
| Stop in the middle of the tutorial, main menu, Continue | Comes back at the same step |
| Virtual mouse and keyboard through a normal game (`tools\ui.sh`) | 51 passed, 0 failed |
| Opening film at its real speed (`tools\film.sh`) | Played from start to end at 2560 x 1600, 73 to 218 frames per second, ends in the menu, 0 errors; picture and music run together within a twentieth of a second; every shot looked at in pictures, not as a moving film |
| Normal game, 8 games on Normal, rules only | 8 of 8 won, as in 0.1.0 |
| Going on in the same world after the tutorial, scripted player, rules only | 4 of 4 games won, after 64 to 67 minutes |
| Whole game by the scripted player in the real build (`tools\play.sh`) | 1 game on Normal, won after 54 minutes of game time, 0 errors |
| Difficulty, scripted player, rules only (measured on 0.1.0) | Easy 12 of 12 won, Normal 16 of 16, Hard 8 of 16 |

## What was not checked

- **Nobody has listened to the sound,** also not to the music of the film. Loudness, loops and frequencies were measured. Whether it sounds good is for a person to say.
- **We do not know of a person who has played it.** The pupil is a program: it finishes the tutorial in about three and a half minutes, a person will need ten to fifteen.
- The film before the first Easy, Normal or Hard game: it uses the same code as the tutorial, but no test starts it that way.
- Only tried on this PC (RTX 5050 Laptop), in a 1600 x 900 window and full screen. Other screens and slower computers are untested.
- The interface is in English only.

## The name

"Man's Last Stand", confirmed by the owner on 26 December 2026.

## Open question for the owner

The third game they had in mind as an example and could not remember.

## Ideas for later

Troops on other worlds, walking on planets, more alien civilizations, a longer campaign, more maps for Earth, Dutch texts, an installer.

## How to work on it

- `tools\unity.sh setup|build` prepares the project and makes the Windows build (about 20 seconds after the first time).
- `tools\fleets.sh <new name> [save]`: only the list of ships and the orders for fleets, clicked in a saved game, 45 seconds, without a window. `tools\bench.sh 0 x -test -part fleets`: one part of the rules test.
- `tools\ringtrip.sh <new name> [save]`: the Great Ring in a saved game, from the goal through the ring and home, without a window.
- `tools\film.sh`, `tools\tut.sh <new name>`: the film and the tutorial, with pictures. `QUIET=1` in front of `tut.sh`, `ui.sh` or `play.sh` runs them without a window.
- `tools\quiet.sh worlds <new name> -seeds 1,2,3 [-short 1]`: pictures of new worlds; `tools\quiet.sh intro <new name> -home 3`: the film for the home of that seed.
- `tools\quiet.sh kin|kinearth|kinfleet <new name> [-races a,b]`: pictures of what the peoples build, without a window.
- `tools\shots.sh <scenes> [name]`, `tools\ui.sh`, `tools\play.sh [name] [difficulty] [seed]`: pictures and logs land in `Logs\`. Test runs keep their saves in a folder of their own.
- Rules: `Game\Assets\Game\Sim` (no Unity in it). Numbers: `Game\Assets\Game\Resources\Data`.
- Models: `Art\*.py` with Blender. Sound: `Art\make_sfx.py`, `Art\make_music.py`.
