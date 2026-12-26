"""peoples_names.py    What every people calls its ships and its soldiers, and what they carry. Writes
  aliens.json   five classes of ships for each people (the four oldest peoples keep the ships that the balance of the game was made with)
  units.json    three machines or creatures for the ground for each people: <people>_walker, <people>_heavy, <people>_flyer
  peoples.json  how their city is laid out ("town")
Run it again after a change; it replaces only what it wrote itself."""
import json, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); DATA = os.path.join(HERE, '..', 'Game', 'Assets', 'Game', 'Resources', 'Data')
def load(n): return json.load(open(os.path.join(DATA, n + '.json'), encoding='utf-8'))
HULL = ('interceptor', 'corvette', 'frigate', 'cruiser', 'battleship')
# people: five ships, what they shoot with (small gun, big gun, long reach), what protects them, then the three for the ground: name, one line, weapon
P = {
 'ommi': (('Tadpole', 'Pouch', 'Caravan', 'Lily Court', 'Great Bazaar'), ('autocannon', 'railgun', 'missile'), 'deflector',
   ('Reed Hopper', 'A frog on long legs who sells you the crater afterwards.', 'kinetic'), ('Pond Lord', 'Carries its own pond, and a very large gun in it.', 'explosive'), ('Lily Drifter', 'A lily pad that never came down.', 'energy')),
 'lumen': (('Note', 'Verse', 'Refrain', 'Chorus', 'Endless Song'), ('beam', 'beam', 'plasma'), 'deflector',
   ('Veil Walker', 'A light with somebody around it.', 'energy'), ('Cantor', 'It sings one tone, and steel forgets how to be hard.', 'energy'), ('Glimmer', 'You see it when it has already passed.', 'energy')),
 'drovane': (('Knife', 'Hook', 'Butcher', 'Red Uncle', 'Old Grudge'), ('autocannon', 'railgun', 'missile'), 'plate',
   ('Ember Drake', 'Walks through fire because it is the short way.', 'kinetic'), ('Forge Dragon', 'Basalt outside, furnace inside, bad temper all through.', 'explosive'), ('Cinderwing', 'It comes out of the smoke, takes something, and goes back in.', 'explosive')),
 'sarrakh': (('Barb', 'Flayer', 'Reaver', 'Tyrant', 'World Ender'), ('beam', 'railgun', 'plasma'), 'phase',
   ('Weaver', 'Eight legs and a cutting beam. It makes no sound.', 'energy'), ('Broodmother', 'What walks behind the Weavers and pushes them forward.', 'energy'), ('Widow', 'It hangs in the dark on threads that nobody sees.', 'energy')),
 'tamarin': (('Sparrow', 'Swift', 'Heron', 'Great Albatross', 'The Whole Flock'), ('autocannon', 'railgun', 'missile'), 'deflector',
   ('Strutter', 'Fast, curious, and in the way.', 'kinetic'), ('Old Cassowary', 'Nobody argues with it twice.', 'kinetic'), ('Kite', 'They could always fly. Now they do it with rockets.', 'explosive')),
 'hurrim': (('Sand Fly', 'Two Suns', 'Black Stone', 'Caravan Father', 'The Ninth City'), ('autocannon', 'autocannon', 'missile'), 'plate',
   ('Dune Rider', 'Cloth, bones, and a good eye for distance.', 'kinetic'), ('Stone Beetle', 'A walking wall of black stone with a bronze gun.', 'explosive'), ('Sail Hunter', 'A sail, a seat, and somebody without fear.', 'kinetic')),
 'brass': (('Penny Whistle', 'Respectable Steamer', 'Lord Mayor', 'Grand Exhibition', 'Sun Never Sets'), ('autocannon', 'railgun', 'missile'), 'plate',
   ('Constable', 'Two legs, one boiler, and a very polite warning first.', 'kinetic'), ('Steam Colossus', 'Needs forty tons of coal and an apology.', 'explosive'), ('Sky Cab', 'A small airship with large opinions.', 'explosive')),
 'ulumi': (('Fry', 'Cone Shell', 'Nautilus', 'Coral Mother', 'The Reef Itself'), ('beam', 'beam', 'missile'), 'deflector',
   ('Reef Crab', 'Grown in a week. It says hello in nine voices.', 'energy'), ('Tide Bearer', 'A shell as large as a house, and just as calm.', 'energy'), ('Drifting Bell', 'It swims through air as if nobody had told it.', 'energy')),
 'ghorl': (('Pebble', 'Chisel', 'Deep Lamp', 'Anvil', 'Mountain Root'), ('autocannon', 'railgun', 'railgun'), 'plate',
   ('Stone Brother', 'He was a hill until this morning.', 'kinetic'), ('Quarry', 'Four legs of granite and a cannon that shoots the rest.', 'kinetic'), ('Hanging Rock', 'Nobody knows what holds it up. They do not say.', 'explosive')),
 'zefir': (('Puff', 'Trade Wind', 'Anvil Cloud', 'Weather Front', 'The Long Horizon'), ('autocannon', 'railgun', 'missile'), 'deflector',
   ('Tether', 'A balloon that walks on ropes, because the ground is bad luck.', 'kinetic'), ('Ballast', 'The heaviest thing they ever built. They are not proud of it.', 'explosive'), ('Sky Eel', 'It was born up here.', 'energy')),
 'rustkin': (('Bent Nail', 'Good Find', 'Three Halves', 'Somebody Else\'s Cruiser', 'The Heap'), ('autocannon', 'missile', 'railgun'), 'plate',
   ('Scrap Jack', 'One leg is from a crane, one is from us.', 'kinetic'), ('Junk Boss', 'Nothing on it was made for this, and all of it shoots.', 'explosive'), ('Whirligig', 'It flies. Do not ask it to land.', 'kinetic')),
 'kithrik': (('Larva', 'Claw', 'Mandible', 'Brood Ship', 'The Queen\'s Patience'), ('beam', 'railgun', 'missile'), 'plate',
   ('Blade Mantis', 'It folds its arms as if it prayed. It does not pray.', 'kinetic'), ('Shell Breaker', 'Forty thousand million children, and this is the big one.', 'explosive'), ('Swarmer', 'You never see only one.', 'kinetic')),
 'aum': (('Calf', 'Singer', 'Long Call', 'Deep Choir', 'The Last Digit'), ('beam', 'beam', 'plasma'), 'deflector',
   ('Ice Strider', 'It counts its steps, all of them, since the first.', 'energy'), ('Horn of Aum', 'One low tone, and the walls agree with it.', 'energy'), ('Sky Whale', 'It swims over the battle and does not look down.', 'energy')),
 'tikankar': (('Splinter', 'Rib', 'Long Bone', 'Ossuary', 'The Makers\' House'), ('beam', 'railgun', 'plasma'), 'reactive',
   ('Caretaker', 'It wipes its feet before it comes in and after it has shot.', 'energy'), ('Archivist', 'It writes down every shot, with the date.', 'kinetic'), ('Loose Spine', 'Silver bones with somewhere to be.', 'energy')),
 'vaskar': (('Fang', 'Coiled Spear', 'Hooded Throne', 'Emperor\'s Word', 'Ten Thousand Years'), ('railgun', 'plasma', 'missile'), 'reactive',
   ('Palace Guard', 'Old gold, new venom.', 'energy'), ('Great Coil', 'It does not walk to the enemy. It lets him come.', 'energy'), ('Winged Serpent', 'On every coin of the empire, and now above you.', 'explosive')),
 'nommari': (('Thought', 'Soft Answer', 'Second Opinion', 'Conscience', 'The Unspoken'), ('beam', 'plasma', 'beam'), 'phase',
   ('Listener', 'It knew where you would aim.', 'energy'), ('Three Minds', 'Three legs, and each one thinks for itself.', 'energy'), ('Saucer', 'Everybody has a photograph of one. All of them are blurred.', 'energy')),
 'oolan': (('Seed', 'Sapling', 'Leaning Oak', 'Old Grove', 'The Forest That Left'), ('beam', 'plasma', 'missile'), 'phase',
   ('Root Walker', 'It has been on its way here for a hundred years.', 'energy'), ('Elder Trunk', 'Birds live in it. They are used to the noise.', 'explosive'), ('Maple Wing', 'It falls all day and never arrives.', 'energy')),
 'sehrin': (('Sliver', 'Facet', 'Sixth Colour', 'Standing Light', 'The Perfect Cut'), ('beam', 'plasma', 'beam'), 'phase',
   ('Shard', 'Four points on the ground, one at you.', 'energy'), ('Obelisk', 'It does not aim. It decides.', 'energy'), ('Prism Hawk', 'White light goes in, and seven kinds of trouble come out.', 'energy')),
 'ilyxi': (('Spark', 'Squall', 'Slow Thunder', 'Eye of the Storm', 'The Held Breath'), ('beam', 'plasma', 'plasma'), 'phase',
   ('Dust Devil', 'Weather with a purpose.', 'energy'), ('Bound Tempest', 'Four rings hold it together. Pray for the rings.', 'energy'), ('Ball Lightning', 'It looks at you first. Then it is where you were.', 'energy')),
 'ishari': (('Taper', 'Lamplighter', 'Long Watch', 'Hall of Arcs', 'The Lamp Itself'), ('plasma', 'lance', 'beam'), 'phase',
   ('Lamp Bearer', 'White and gold, and not one speck of dust.', 'energy'), ('Pillar', 'Older than the sea it stands beside.', 'energy'), ('Gilded Arc', 'Half a ring. The other half is the shot.', 'energy')),
 'corvane': (('Pip', 'Cousin', 'Honest Scale', 'House Ship', 'Twelve Signatures'), ('autocannon', 'plasma', 'missile'), 'reactive',
   ('Five Arms', 'It shakes your hand four times and keeps one free.', 'kinetic'), ('Debt Collector', 'It is never in a hurry and always arrives.', 'energy'), ('Drifting Star', 'A star full of seeds. Do not let it land on anything you like.', 'explosive')),
 'rootmind': (('Spore', 'Button', 'Ring in the Grass', 'Old Cap', 'What Was Under the Forest'), ('beam', 'plasma', 'torpedo'), 'phase',
   ('Stalk', 'It thinks with its feet.', 'energy'), ('Great Cap', 'It opens, it breathes out, and that was that.', 'explosive'), ('Spore Cloud', 'It remembers everybody who breathed it in.', 'energy')),
 'pell': (('Broom', 'Clean Step', 'Grandfather\'s Boat', 'Glass Mender', 'The Swept Road'), ('autocannon', 'railgun', 'missile'), 'plate',
   ('Step Sweeper', 'A chair on legs with an old weapon that they keep very clean.', 'energy'), ('Glass Bearer', 'Four carry a splinter of the old city. It still works.', 'energy'), ('Reed Glider', 'Reeds, string, and one glass eye.', 'kinetic')),
}
KEEP = {'ommi': ('corvette', 'frigate'), 'lumen': ('corvette', 'cruiser'), 'drovane': ('interceptor', 'corvette', 'frigate'), 'sarrakh': HULL}  # these stay as they were
LEVEL = {}
def parts(hull, gun, wall, lv):
    """The best that a people of this level builds, in the order of the slots."""
    small, big, far = gun; core = 'pile' if lv < 3 else 'fusioncore' if lv < 5 else 'antimattercore'; push = 'iondrive' if lv < 3 or hull in ('interceptor', 'corvette') else 'torch'; soft = 'phase' if lv > 3 else 'deflector'; hard = 'reactive' if lv > 2 else 'plate'
    w2 = wall if wall in ('deflector', 'phase') else hard if wall in ('plate', 'reactive') else wall; w2 = soft if w2 in ('deflector', 'phase') else hard
    if hull == 'interceptor': return [small, small, push, 'pile' if lv < 4 else 'fusioncore', 'warpdrive']
    if hull == 'corvette': return [small, big if lv > 2 else 'pointdef', far if lv < 3 else small, push, push, 'pile' if lv < 3 else core, w2, 'warpdrive']
    if hull == 'frigate': return [small, big, far, 'pointdef', push, push, core, core, w2, soft if w2 == hard and lv > 2 else hard, 'warpdrive', 'repair']
    if hull == 'cruiser': return [big, big, far, small, small, 'pointdef', push, push, push, core, core, w2, w2, soft if w2 == hard else hard, 'warpdrive', 'targeting']
    return [big, big, big, far, far, small, small, small, 'pointdef', push, push, push, push, core, core, core, w2, w2, soft, hard, 'warpdrive', 'targeting']
# how a city lies there: pattern, homes, towers, and how close they stand
HALL = {'tamarin': 'The High Perch', 'hurrim': 'The Black Tent', 'brass': 'The Pressure House', 'ulumi': 'The Mother Shell', 'ghorl': 'The Deep Gate', 'zefir': 'The Anchorage', 'rustkin': 'The Big Heap', 'kithrik': 'The Green Nave', 'aum': 'The House of Counting', 'tikankar': 'The Assembly', 'vaskar': 'The Coiled Throne', 'nommari': 'The Quiet Dish', 'oolan': 'The First Tree', 'sehrin': 'The Undivided Stone', 'ilyxi': 'The Still Centre',
        'ommi': 'The Great Bazaar', 'lumen': 'The Choir', 'drovane': 'The Hall of Horns', 'sarrakh': 'The Listening Web', 'pell': 'The Swept Steps', 'ishari': 'The House of the Lamp', 'corvane': 'The Hall of Contracts', 'rootmind': 'The Oldest Cap'}
TOWER = {'tamarin': 'Watch Rocks', 'hurrim': 'Lamp Towers', 'brass': 'Clock Towers', 'ulumi': 'Coral Trees', 'ghorl': 'Air Shafts', 'zefir': 'Tall Balloons', 'rustkin': 'Stacks', 'kithrik': 'Brood Spires', 'aum': 'Ribbed Bells', 'tikankar': 'Spines', 'vaskar': 'Serpent Towers', 'nommari': 'Listening Masts', 'oolan': 'Elder Trees', 'sehrin': 'Standing Crystals', 'ilyxi': 'Storm Cages',
         'ommi': 'Lily Stalks', 'lumen': 'Voices', 'drovane': 'Chimneys', 'sarrakh': 'Web Towers', 'pell': 'Old Glass', 'ishari': 'Lamp Towers', 'corvane': 'Vine Towers', 'rootmind': 'Tall Caps'}
WILD = {'tamarin': 'Loose stones', 'hurrim': 'Black columns', 'brass': 'Street lamps', 'ulumi': 'Sea lilies', 'ghorl': 'Markers', 'zefir': 'Young balloons', 'rustkin': 'Useful things', 'kithrik': 'Sword grass', 'aum': 'Ice needles', 'tikankar': 'Old bones', 'vaskar': 'Stone arches', 'nommari': 'Rings on poles', 'oolan': 'Children of the first tree', 'sehrin': 'Small talk', 'ilyxi': 'Stones that stay up',
        'ommi': 'Reeds', 'lumen': 'Arches', 'drovane': 'Claws', 'sarrakh': 'Eggs', 'pell': 'Splinters', 'ishari': 'Blossom trees', 'corvane': 'Orchids', 'rootmind': 'Children'}
TOWN = {'tamarin': ('cluster', 46, 9, 1.25), 'hurrim': ('ring', 70, 8, 1.0), 'brass': ('grid', 84, 14, .95), 'ulumi': ('cluster', 64, 9, 1.05), 'ghorl': ('ring', 60, 9, 1.1), 'zefir': ('spiral', 44, 9, 1.35), 'rustkin': ('cluster', 86, 12, .85), 'kithrik': ('ring', 78, 10, .95),
        'aum': ('spiral', 52, 8, 1.2), 'tikankar': ('grid', 76, 14, 1.0), 'vaskar': ('star', 80, 14, .95), 'nommari': ('ring', 52, 10, 1.25), 'oolan': ('cluster', 50, 12, 1.2), 'sehrin': ('cluster', 62, 12, 1.0), 'ilyxi': ('spiral', 44, 9, 1.35), 'ommi': ('cluster', 74, 10, 1.05),
        'lumen': ('star', 58, 10, 1.15), 'drovane': ('spiral', 66, 11, 1.0), 'sarrakh': ('star', 78, 13, .95), 'ishari': ('star', 60, 14, 1.15), 'corvane': ('ring', 60, 12, 1.05), 'rootmind': ('spiral', 70, 11, 1.0), 'pell': ('cluster', 62, 7, 1.0)}
def main():
    peoples, aliens, units = load('peoples'), load('aliens'), load('units'); old = {k: {d['hull']: d for d in v['designs']} for k, v in aliens.items() if k in KEEP}; out = {}
    ids = [c['id'] for c in peoples['cultures'] if c['id'] not in ('volkar', 'meridian')]; assert set(ids) == set(P) == set(TOWN), set(ids) ^ set(P); LEVEL.update({c['id']: c['level'] for c in peoples['cultures']})
    for c in ids:
        names, gun, wall = P[c][:3]; lv = max(2, LEVEL[c]); ds = []
        for h, n in zip(HULL, names): ds.append(old[c][h] if c in KEEP and h in KEEP[c] else {'name': n, 'hull': h, 'parts': parts(h, gun, wall, lv)})
        out[c] = {'designs': ds, 'weights': [5, 4, 3, 1, 0] if c == 'sarrakh' else [4, 3, 1, .3, .1] if c == 'drovane' else [.6, 2, 1, .5, .2] if c == 'ommi' else [.6, 3, 1, 1, .3] if c == 'lumen' else [1.5, 3, 2, 1, .4]}
    with open(os.path.join(DATA, 'aliens.json'), 'w', encoding='utf-8', newline='\n') as f: f.write('{\n' + ',\n'.join(f'"{c}":{{"designs":[\n' + ',\n'.join('  ' + json.dumps(d, ensure_ascii=False, separators=(',', ':')) for d in v['designs']) + f'],"weights":{json.dumps(v["weights"], separators=(",", ":"))}}}' for c, v in out.items()) + '\n}\n')
    # the ground. The Sarrakh are as strong as the machines they landed with before; a heavy one counts for two
    base = [u for u in units if u['id'].split('_')[0] not in ids]; G = {'energy': dict(cooldown=1.5, speed=0), 'kinetic': dict(cooldown=1.1, speed=210), 'explosive': dict(cooldown=2.6, speed=80, splash=5)}; more = []
    for c in ids:
        lv = LEVEL[c]; q = {1: .62, 2: .8, 3: 1.0, 4: 1.2, 5: 1.45}[lv]; q = 1 if c == 'sarrakh' else q
        for kind, (n, d, w) in zip(('walker', 'heavy', 'flyer'), P[c][3:]):
            hp, dps, reach, speed, rad = {'walker': (780, 38.7, 55, 9, 3.4), 'heavy': (1560, 77, 62, 6.5, 4.6), 'flyer': (240, 22.2, 40, 22, 2.8)}[kind]; g = dict(G[w]); g['cooldown'] = round(g['cooldown'] * (.6 if kind == 'flyer' else 1), 2)
            u = {'id': f'{c}_{kind}', 'name': n, 'desc': d, 'hp': round(hp * q), 'armour': 'air' if kind == 'flyer' else 'heavy', 'speed': speed, 'metal': 0, 'credits': 0, 'time': 0, 'sight': 80, 'radius': rad, 'hidden': True}
            if kind == 'flyer': u['air'] = True
            u['weapon'] = {'kind': w, 'dmg': round(dps * q * g['cooldown'], 1), 'range': reach + (14 if w == 'explosive' and kind != 'flyer' else 0), 'cooldown': g['cooldown'], 'speed': g['speed']}
            if 'splash' in g: u['weapon']['splash'] = g['splash']
            more.append(u)
    with open(os.path.join(DATA, 'units.json'), 'w', encoding='utf-8', newline='\n') as f: f.write('[\n' + ',\n'.join(json.dumps(u, ensure_ascii=False, separators=(',', ':')) for u in base + more) + '\n]\n')
    for c in peoples['cultures']:
        if c['id'] in TOWN: k, h, t, s = TOWN[c['id']]; c['town'] = {'plan': k, 'homes': h, 'towers': t, 'space': s, 'hall': HALL[c['id']], 'tower': TOWER[c['id']], 'wild': WILD[c['id']]}
    raw = open(os.path.join(DATA, 'peoples.json'), encoding='utf-8').read(); done = json.loads(raw); assert [c['id'] for c in done['cultures']] == [c['id'] for c in peoples['cultures']]
    lines = raw.split('\n');
    if '--show' in sys.argv: print('\n'.join(x[:200] for x in lines[:4])); return
    write_peoples(peoples, raw)
def write_peoples(p, raw):
    """one line for each people, the rest as it was"""
    i = raw.index('"cultures"'); a = raw.index('[', i); depth = 0; j = a; text = False
    while True:
        ch = raw[j]
        if ch == '"' and raw[j - 1] != '\\': text = not text
        if not text: depth += {'[': 1, ']': -1}.get(ch, 0)
        if depth == 0 and not text: break
        j += 1
    body = '[\n' + ',\n'.join('  ' + json.dumps(c, ensure_ascii=False) for c in p['cultures']) + '\n ]'; new = raw[:a] + body + raw[j + 1:]; assert json.loads(new) == p
    open(os.path.join(DATA, 'peoples.json'), 'w', encoding='utf-8', newline='\n').write(new)
main()
