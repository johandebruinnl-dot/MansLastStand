"""peoples_look.py race...    draws everything of a people on one sheet, without the game: Logs/look_<race>.jpg. No windows."""
import sys, os, json, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from peoples_all import *
D = json.load(open('D:/ClaudeCode/MansLastStand/Game/Assets/Game/Resources/Data/peoples.json', encoding='utf-8')); LOOKS = {c['id']: c.get('look') or {} for c in D['cultures']}
FIX = {'rock': (.36, .33, .29), 'bark': (.16, .115, .075), 'dark': (.125, .133, .148), 'metal': (.5, .5, .5), 'brass': (.72, .47, .18), 'glass': (.05, .09, .13), 'black': (.01, .01, .01), 'blossom': (.86, .48, .60), 'rust': (.30, .14, .075), 'wood': (.25, .155, .085), 'canvas': (.74, .67, .54), 'soil': (.2, .145, .095), 'green': (.085, .175, .045)}
def mat(n, race):
    key = f'{race}.{n}'
    if key in bpy.data.materials: return bpy.data.materials[key]
    m = bpy.data.materials.new(key); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; L = LOOKS.get(race, {}); c, me, ro, em, fr = (.5, .5, .5), 0, .5, 0, 0
    if n in ('skin', 'skin2', 'trim'): q = L.get(n) or {'c': [.5, .5, .5]}; c = q['c']; me = q.get('m', .2); ro = max(.12, 1 - q.get('s', .7) * .62); em = q.get('e', 0)
    elif n == 'glow': c = L.get('glow', [.3, .8, 1.5]); em = 3; c = [x / max(c) for x in c]
    elif n in ('warm', 'windows'): c = (1, .62, .25); em = 3
    elif n in FIX: c = FIX[n]; me = .9 if n in ('metal', 'brass') else 0; ro = .2 if n == 'glass' else .6
    b.inputs['Base Color'].default_value = (*c, 1); b.inputs['Metallic'].default_value = me; b.inputs['Roughness'].default_value = ro; b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = em; return m
def place(m, race, at, scale, rot=0):
    """puts a Model into the scene instead of writing it"""
    e = bpy.data.objects.new(m.name, None); bpy.context.scene.collection.objects.link(e); lo = V((1e9,) * 3); hi = -lo; tri = 0
    for name, (bm, piv, mats) in m.parts.items():
        if not len(bm.faces): continue
        for f in bm.faces: f.smooth = True; tri += len(f.verts) - 2
        for v in bm.verts: lo = V(map(min, lo, v.co)); hi = V(map(max, hi, v.co))
        me = bpy.data.meshes.new(m.name + name); bm.to_mesh(me); [me.materials.append(mat(x, race)) for x in mats]; me.set_sharp_from_angle(angle=math.radians(50)); o = bpy.data.objects.new(m.name + name, me); o.parent = e; bpy.context.scene.collection.objects.link(o)
    e.scale = (scale,) * 3; e.rotation_euler = (0, 0, math.radians(rot)); e.location = at; return e, lo, hi, tri
def sheet(race):
    bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; total = 0; info = []; G = lambda n: RACE[race][n]
    for i, kind in enumerate(SLOTS):
        L = SLOTS[kind][0]; m = ship(race, kind); s = 11.5 / L; at = V((-20 + i * 12.2, 0, 9.5)); e, lo, hi, t = place(m, race, at, s, 215); info.append(f'{kind[:5]} {t // 1000}k'); big = i
        for sock in m.sockets:
            c = SLOTS[kind][1][int(sock[0][4:])];
            if c not in 'WE': continue
            g = make(race, 'gun' if c == 'W' else 'drive'); o, *_ = place(g, race, sock[1], sock[4]); o.parent = e
    x = -28
    for kind, w, rot in (('walker', 8.5, 215), ('heavy', 10.5, 215), ('flyer', 9.5, 215), ('home', 8, 210), ('tower', 9, 210), ('hall', 14, 210), ('wild', 5, 210)):
        m = make(race, kind); e, lo, hi, t = place(m, race, (0, 0, 0), 1, rot); sz = hi - lo; s = min((w - 1.0) / max(sz.x, sz.y), 11.0 / sz.z); e.scale = (s,) * 3; e.location = (x + w / 2, 0, -9.2 - lo.z * s); x += w; info.append(f'{kind} {t / 1000:.1f}k {sz.x:.0f}x{sz.y:.0f}x{sz.z:.0f}')
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'; cam.ortho_scale = 67; co = bpy.data.objects.new('c', cam); sc.collection.objects.link(co); co.rotation_euler = (math.radians(68), 0, 0); co.location = V((4.4, 0, 0)) - (co.rotation_euler.to_matrix() @ V((0, 0, -1))) * 120; cam.clip_end = 500; sc.camera = co
    for d, p, c in (((-.5, .45, .75), 4.2, (1, .95, .88)), ((.8, .5, .2), 1.6, (.6, .75, 1)), ((0, -1, .4), .9, (.7, .8, 1))): l = bpy.data.lights.new('s', 'SUN'); l.energy = p; l.color = c; o = bpy.data.objects.new('s', l); sc.collection.objects.link(o); o.rotation_euler = V((-d[0], d[1] if d[1] < 0 else -d[1], d[2])).to_track_quat('Z', 'Y').to_euler()
    w = bpy.data.worlds.new('w'); w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.10, .13, .18, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .9; sc.world = w; sc.render.engine = 'BLENDER_EEVEE'; sc.eevee.taa_render_samples = 12; sc.render.resolution_x = 1980; sc.render.resolution_y = 900; sc.render.threads_mode = 'FIXED'; sc.render.threads = 3; sc.view_settings.view_transform = 'AgX'; sc.view_settings.exposure = .3; sc.render.image_settings.file_format = 'JPEG'; sc.render.image_settings.quality = 88; sc.render.filepath = f'D:/ClaudeCode/MansLastStand/Logs/look_{race}.jpg'; bpy.ops.render.render(write_still=True); print('LOOK', race, '; '.join(info), flush=True)
if __name__ == '__main__':
    for n in sys.argv[sys.argv.index('--') + 1:]: sheet(n)
