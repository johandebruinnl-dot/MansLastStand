# Man's Last Stand: game design

Working title, held in one constant (`GameInfo.Title`), so a new name is a one-line change.
Written 26 December 2026. Anything the owner did not say themselves is marked **[choice]**: my decision, open to change.

## What the owner asked for

| Asked for | Where it lives in the game |
|---|---|
| Start as a very basic industrial civilization, on Earth | The game opens with one Command Center, a coal age economy and two rival powers on the same continent |
| The fight and competition start on Earth and move on into space | Rival bases and tanks, a space race, then the Launch Complex, mining barges, the solar system and the stars |
| Research is the main line: progress lets you build a bigger, spacefaring civilization | A tree in seven ages and seven lines. Every new building, ship part and distance you can travel comes from research |
| Discovery, like No Man's Sky | Unknown star systems, planets, and finds that ask you to make a choice |
| Design your own ships from components, like Eve Online; combine industry and mechanics | Ship designer: hull plus parts in slots. Parts come out of your own Industrial Plants |
| Meet other spacefaring civilizations, some hostile, some friendly, and trade | Twenty-five peoples in every game (two at home, 23 at other stars), with trade, pacts, alliances, requests, spies and war |
| An ancient civilization nobody can find, a little like Stargate; ships are not the only way to the stars | Seven signs, a door on the Moon that teams walk through, and a Great Ring for fleets |
| Travel to other galaxies, with other resources and technologies, and the attention of those who live there | The Lantern and the Garden, star glass and living amber, and old peoples who notice every trip |
| The owner's own pictures of the aliens | All twenty are in: portraits, and full pictures when you meet somebody |
| Civilization | Eras, research, diplomacy, growth, one more turn |
| A little Command and Conquer | Place buildings around your base, build tanks, drag a box, right-click to attack |
| Not super hard, not super easy, but doable | Difficulty is measured: a scripted average player plays many games and the numbers are tuned on the result |
| Realistic, beautiful 3D world, ships, buildings and factories | Physically based materials, real-scale-looking terrain, planets with atmospheres |
| Everything made by ourselves: models, sound effects, music | Models from our own Blender scripts, textures, sounds and music computed by our own code. The pictures of the aliens come from the owner. No downloaded assets |

The third reference game was never named.

## Time  [choice]

Real time with a pause and three speeds. Orders can be given while paused. Command and Conquer battles stay
real time, and there is always time to think, as in Civilization. A space battle stops the clock of the rest of the world.

## Four places, one civilization  [choice]

1. **Earth**: base building and ground war, seen from an angled camera that can turn, tilt and zoom.
2. **Star system**: planets, the orbital shipyard, colonies and fleets.
3. **Star map**: 50 stars, different in every game, hidden in mist until a ship has been next door. Fleets travel along jump lanes. Two more galaxies of nine stars open later.
4. **Battle**: your designed ships against theirs, commanded directly or resolved by the same rules without watching.

Two smaller places belong to them: a base on another world, and the door on the Moon (`R`).

`F1` to `F4` switch between Earth, Sol, the star map and the ship designer. Nothing stops while you look elsewhere.

**Who does what (0.8.1).** One fleet is the Home Fleet, wherever it flies. Any other can be told to go home, or to rejoin it, with one click;
the order lasts until it is done. `L` opens the list of all ships: the ones without orders first. A ship that waits for orders says so in
amber, everywhere. A number on the button counts forgotten barges and colony ships.

**A thing we built can be clicked, and says what it does (0.8.2).** The Great Ring shows where it leads and which ships can go. A goal says what
to do now, not what was to be done an hour ago, and "Show me" goes there.

## Another world every time (0.8.0)  [choice]

The owner: "I want you to randomize maps, world maps, because they need to be different every single time. It doesn't necessarily need to
be the Earth Sol system." So one number, the seed, makes the whole game: the land, the home, the sun, the stars and who lives there.

- **Land** (`Sim/WorldMap.cs`): one of eight kinds, then noise, rivers and bays. A land that cannot be played is thrown away and drawn again (at most twelve times; in 240 games never more than twice).
- **Home** (`Sim/Game.Home.cs`, `Resources/Data/home.json`): names, climate, gift, and a chance of 15% for Earth. The texts of the game are written for Earth; `Game.Local` puts the other names in when they are shown.
- **Fair**: every home system has what the first ships need (ice, helium-3, a world to settle), whatever the planets are called. A test proves it.
- **Look** (`View/Climate.cs`, `View/Globe.cs`): colours for ground, trees, water and air; the globe is computed from the same seed.

## Economy

On Earth: **metal** and **rock** from mines and quarries, **power** as a balance (too little and everything slows down),
**parts** from Industrial Plants, **credits** from people, **science** from labs. From space, by barge or by a base: **ice**
(settlers), **helium-3** (fusion, warp), **rare metals** (lasers, shields, large hulls) and **exotics** (the best parts and hulls).
From other galaxies: **star glass** and **living amber**. No market sells those two.
For every good there is always one way to get it that does not need that good, so nobody gets locked in. A test proves it.

## Ages and research

Pioneer, Industrial, Electronic, Space, Interplanetary, Interstellar, Intergalactic. Every age asks three things to be done; then the player
chooses one of three roads, a lasting advantage, and the next age opens. Research has 72 technologies in seven lines: Industry,
Society, Defence, Space, Diplomacy, Espionage, the Old Ones. The levels in Diplomacy and Espionage give embassies, alliances and agents.

## The other powers

| Who | Nature |
|---|---|
| Volkar Combine (Earth) | Heavy industry, aggressive |
| Meridian League (Earth) | Rich, prefers to outbuild you; a pact is possible |
| Ommi Concord | Friendly traders |
| Lumen Choir | Friendly scholars, careful with whom they trust |
| Drovane Clans | Raiders; can be bribed or beaten |
| Sarrakh Dominion | The enemy. They are coming for Earth |
| Pell and Ishari, in the Lantern; Corvane Houses and Rootmind, in the Garden | In each galaxy one people that is glad to see us, and one far ahead who watches what we do |
| Twelve more, drawn from fifteen in every game | From tribes that know no wheel to minds far ahead of us. All in `Resources/Data/peoples.json` |

## Diplomacy and espionage (0.5.0)  [choice]

* **What they think of us** is one number from -100 to 100, and the panel always shows the reasons that made it. A temper (open,
  careful, proud, greedy, warlike) decides what works on them.
* **Treaties need a level of friendship;** an embassy lowers it. Peoples behind us can be taught, or conquered; peoples ahead of us
  can teach us. Whoever befriends one people gets a cold look from its rival.
* **Every people has one secret** that gives a lasting advantage: learn it as a friend, steal it, or win it in a war.
* **Agents** watch, whisper, steal, sabotage, or guard us at home. The chance to work and the chance to be caught are always shown.
  Being caught costs friendship, up to war.
* **The Sarrakh listen:** each treaty with another star and each secret makes their armada larger. Friendship pays, but not for nothing.
* At most two wars at once that we did not start ourselves, and a people that loses too many ships asks for peace.

## The door and the other galaxies (0.6.0)  [choice]

* **Seven signs** tell of a people that was here before anybody. The first lies under the dust of the Moon, where the barge digs.
  Four signs and the technology The Address show where the door is.
* **The door** is for people on foot. A team explores a star, or goes back and forth and carries goods home. **The Great Ring** beside
  Earth does the same for fleets.
* **The Lantern** (gold) gives star glass, **the Garden** (green) gives living amber. With them come the Glass Spire, the Prism Lance,
  Mirror Shields and Heartwood hulls, and **green worlds**: a dead colony can be made to bloom.
* **Being noticed** is one number per galaxy. Trips, colonies and ships raise it; time, Quiet Steps, a friend among the old ones, or a
  shut door lower it. First they ask, then they demand, then they come through the ring in orange light.
* **Two chapters:** breaking the armada ends the first, the last door ends the second. After each one you can go on.

## The peoples and their pictures

The owner sent their own Alien Species Atlas, Volume 1: twenty species, each with a picture and a description (26 December 2026).
The pictures are in the game as they are: the face as a portrait, the whole picture at a first contact and with a click in Diplomacy.
Which people looks like what is my **[choice]**, and easy to change (`Art/owner_art.py` and `Resources/Data/peoples.json`):

| Species in the atlas | People in the game | Where |
|---|---|---|
| 01 Ethereal | Lumen Choir | every game |
| 02 Draconian | Drovane Clans | every game |
| 03 Mantid Insectoid | Kithrik Brood | every game |
| 04 Humanoid Aurelian | Ishari | every game, in the Lantern |
| 05 Grey | Nommari | every game |
| 06 Avian Skyborn | Tamarin Republic | every game |
| 07 Cephalid | Ulumi Reef | every game |
| 08 Crystalline Prism | Sehrin | every game |
| 09 Lithic Titan | Buried of Ghorl | every game |
| 10 Myconid | Rootmind | every game, in the Garden |
| 11 Arboreal Sylvan | Quiet Fields of Oolan | every game |
| 12 Amphibian | Ommi Concord | every game |
| 13 Arachnid | Sarrakh Dominion, the enemy | every game |
| 14 Leviathan | Order of Aum | every game |
| 15 Gelatinous Shapeshifter | Corvane Houses | every game, in the Garden |
| 16 Plasmoid | Ilyxi Current, new for this picture | every game |
| 17 Biomechanical Synth | Tik-Ankar Assembly | every game |
| 18 Serpentine Naga | Throne of Vaskar | every game |
| 19 Felid Nomad | Hurrim Tribes | every game |
| 20 Aerostat | Zefirat Caravans | every game |

Three peoples have no picture in the atlas and keep the portrait I made: Brasshaven, the Rustkin and the Pell. So do the two rivals
on Earth, who are human.

## What the peoples build (0.7.0)  [choice]

The owner asked for own spaceships, own ground units and an own city for each of the twenty species, never the same twice. All 23
peoples of other stars have them, also the three without a picture. The two rivals on Earth are human and share the machines of Earth.

* **The picture decides.** Colour, skin and shape come from the owner's picture: feathered ships for the Skyborn, leaf and wood for
  the Sylvan, stitched scrap for the Rustkin. Four surfaces per people: skin, second skin, trim and light.
* **Five ships** each, from interceptor to battleship, with a gun and a drive nobody else has. How strong a ship is follows from the
  same parts and rules as ours, so a fleet of theirs is worth what its number says.
* **Three soldiers** each: one that walks, one heavy, one that flies. They come as friends (a guard of honour when an alliance is
  signed, help when the Sarrakh land) and as raiders (when nobody stops them in orbit).
* **One city** each: a great hall, towers, homes and what grows there, on the ground of their own world. Five ways to lay out a town.
* Nobody can build the ships or soldiers of others. That keeps them special.

Made by `Art/peoples_a.py` to `peoples_d.py` with the kit in `Art/peoples_kit.py`; names and numbers in `Art/peoples_names.py`.

## The story and how it ends  [choice]

Humanity's first signal into deep space is heard by the Sarrakh. They send raids, then an armada to Sol. That battle is
the last stand the title speaks of.

* **Win** by breaking the armada at Sol, or earlier by destroying the Sarrakh home world.
* If the fleet falls, the Sarrakh land on Earth and the base has to hold: a second chance on the ground.
* **Lose** when the Command Center on Earth falls.

## The opening film and the tutorial (0.2.0)

* **The film** is 113 seconds and is played by the game itself, with its own models and its own music. It tells where we come
  from, that somebody was here before us, who is on the way, and the four things the player has to do. Every shot, word and
  time is in `Resources/Data/intro.json`, so it can change without touching the game. Space, Escape, Enter or a click skips it.
* **The tutorial** is a world of its own in eight phases: first look, the town and its industry, knowledge, neighbours, other ways
  (diplomacy and spying), leaving Earth, to the stars, the door. Each phase has small steps. A step is done when the player did it, never after a waiting time. Building, research and
  travel go two and a half times faster than in a real game, rivals and the armada hold still, and the stores never run dry.
* The guide shows what to do, points at the button or the place, and offers Skip step, Skip phase and Leave. At the end the
  player can go on in the same world as a normal game.
* Words, steps, conditions and hints are in `Resources/Data/tutorial.json`.

## Difficulty

Easy, Normal and Hard change enemy strength and the time before the armada comes, never hidden rules. Target on Normal: the
scripted average player wins about two games in three. Objectives lead a new player from the first power station to the stars.
