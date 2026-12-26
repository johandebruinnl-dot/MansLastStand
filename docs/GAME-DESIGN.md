# Man's Last Stand: game design

Working title, held in one constant (`GameInfo.Title`), so a new name is a one-line change.
Written 26 December 2026. Anything the owner did not say themselves is marked **[choice]**: my decision, open to change.

## What the owner asked for

| Asked for | Where it lives in the game |
|---|---|
| Start as a very basic industrial civilization, on Earth | The game opens with one Command Center, a coal age economy and two rival powers on the same continent |
| The fight and competition start on Earth and move on into space | Rival bases and tanks, a space race, then the Launch Complex, the solar system and the stars |
| Research is the main line: progress lets you build a bigger, spacefaring civilization | A tree in five eras. Every new building, ship part and distance you can travel comes from research |
| Discovery, like No Man's Sky | Unknown star systems, planets, and finds that ask you to make a choice |
| Design your own ships from components, like Eve Online; combine industry and mechanics | Ship designer: hull plus parts in slots. Parts come out of your own Industrial Plants |
| Meet other spacefaring civilizations, some hostile, some friendly, and trade | Four alien civilizations, with trade, research pacts, alliances, raids and war |
| Civilization | Eras, research, diplomacy, growth, one more turn |
| A little Command and Conquer | Place buildings around your base, build tanks, drag a box, right-click to attack |
| Not super hard, not super easy, but doable | Difficulty is measured: a scripted average player plays many games and the numbers are tuned on the result |
| Realistic, beautiful 3D world, ships, buildings and factories | Physically based materials, real-scale-looking terrain, planets with atmospheres |
| Everything made by ourselves: models, sound effects, music | Models from our own Blender scripts, textures, sounds and music computed by our own code. No downloaded assets |

The third reference game was never named.

## Time  [choice]

Real time with a pause and three speeds. Orders can be given while paused. Command and Conquer battles stay
real time, and there is always time to think, as in Civilization. A space battle stops the clock of the rest of the world.

## Four places, one civilization  [choice]

1. **Earth**: base building and ground war, seen from an angled camera that can turn, tilt and zoom.
2. **Star system**: planets, the orbital shipyard, colonies and fleets.
3. **Star map**: fourteen real nearby stars. Fleets travel along jump lanes.
4. **Battle**: your designed ships against theirs, commanded directly or resolved by the same rules without watching.

`F1` to `F4` switch between Earth, Sol, the star map and the ship designer. Nothing stops while you look elsewhere.

## Economy

Metal comes from mines on deposits and from colonies. **Power** is a balance: too little and everything slows down.
**Industrial Plants** turn metal into **Parts**, and ships are built from Parts. City Blocks hold people, who pay
**Credits**. Labs give **Science**. **Exotics** are found only in space and are needed for the best components.

## Research eras

Industrial, Electronic, Space, Interplanetary, Interstellar. An era opens when enough of the previous one is known.

## The other powers

| Who | Nature |
|---|---|
| Volkar Combine (Earth) | Heavy industry, aggressive |
| Meridian League (Earth) | Rich, prefers to outbuild you; a pact is possible |
| Ommi Concord | Friendly traders |
| Lumen Choir | Friendly scholars, careful with whom they trust |
| Drovane Clans | Raiders; can be bribed or beaten |
| Sarrakh Dominion | The enemy. They are coming for Earth |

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
* **The tutorial** is a world of its own in six phases: First look, Industry, Knowledge, Neighbours, Leaving Earth, To the
  stars. Each phase has small steps. A step is done when the player did it, never after a waiting time. Building, research and
  travel go two and a half times faster than in a real game, rivals and the armada hold still, and the stores never run dry.
* The guide shows what to do, points at the button or the place, and offers Skip step, Skip phase and Leave. At the end the
  player can go on in the same world as a normal game.
* Words, steps, conditions and hints are in `Resources/Data/tutorial.json`.

## Difficulty

Easy, Normal and Hard change enemy strength and the time before the armada comes, never hidden rules. Target on Normal: the
scripted average player wins about two games in three. Objectives lead a new player from the first power station to the stars.
