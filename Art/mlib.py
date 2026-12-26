"""Small modelling kit on top of Blender's bmesh. Axes: x right, y forward, z up, in metres. Writes our own .bytes mesh format."""
import bpy, bmesh, math, random, struct, os
from mathutils import Vector as V, Matrix, Euler
OUT = r'D:/ClaudeCode/MansLastStand/Game/Assets/Game/Resources/Models'
TAU = math.tau
class Model:
    def __init__(s, name): s.name = name; s.parts = {}; s.sockets = []; s.part('body')
    def part(s, name, pivot=(0, 0, 0)):
        if name not in s.parts: s.parts[name] = (bmesh.new(), V(pivot), [])
        s.cur = s.parts[name]; return s
    def m(s, name):
        l = s.cur[2]
        if name not in l: l.append(name)
        return l.index(name)
    def socket(s, name, pos, up=(0, 0, 1), scale=1., fwd=(0, 1, 0)): s.sockets.append((name, V(pos), V(up).normalized(), V(fwd).normalized(), scale))
    def _add(s, bm, mat, M=None, bev=0, seg=2, smooth=True):
        if M is not None: bmesh.ops.transform(bm, matrix=M, verts=bm.verts)
        if bev > 0:
            e = [x for x in bm.edges if len(x.link_faces) == 2 and x.calc_face_angle(0) > .5]
            if e: bmesh.ops.bevel(bm, geom=e, offset=bev, segments=seg, profile=.6, affect='EDGES', clamp_overlap=True)
        i = s.m(mat); me = bpy.data.meshes.new('t')
        for f in bm.faces: f.material_index = i
        bm.to_mesh(me); bm.free(); s.cur[0].from_mesh(me); bpy.data.meshes.remove(me)
    @staticmethod
    def M(c, rot=(0, 0, 0), sc=(1, 1, 1)): return Matrix.Translation(V(c)) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() @ Matrix.Diagonal((*sc, 1))
    def box(s, c, d, mat='hull', bev=.06, rot=(0, 0, 0), top=1., topy=None, shift=(0, 0)):
        """box around c; top/topy shrink the upper face"""
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1); ty = top if topy is None else topy
        for v in bm.verts:
            if v.co.z > 0: v.co.x = v.co.x * top + shift[0] / d[0]; v.co.y = v.co.y * ty + shift[1] / d[1]
            v.co = V((v.co.x * d[0], v.co.y * d[1], v.co.z * d[2]))
        s._add(bm, mat, s.M(c, rot), min(bev, min(d) * .3)); return s
    def cyl(s, c, r, h, mat='hull', r2=None, axis='z', seg=28, bev=.05, rot=(0, 0, 0), caps=True):
        bm = bmesh.new(); bmesh.ops.create_cone(bm, cap_ends=caps, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h); R = {'z': (0, 0, 0), 'y': (-90, 0, 0), 'x': (0, 90, 0)}[axis]; bmesh.ops.transform(bm, matrix=s.M((0, 0, 0), R), verts=bm.verts); s._add(bm, mat, s.M(c, rot), min(bev, h * .3, r * .3) if caps else 0); return s
    def ball(s, c, r, mat='hull', sc=(1, 1, 1), seg=24, rot=(0, 0, 0), cut=None):
        bm = bmesh.new(); bmesh.ops.create_uvsphere(bm, u_segments=seg, v_segments=max(6, seg // 2), radius=r)
        if cut is not None: bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(0, 0, cut * r), plane_no=(0, 0, 1), clear_inner=True)
        s._add(bm, mat, s.M(c, rot, sc)); return s
    def ring(s, c, R, r, mat='hull', axis='z', seg=36, sub=10, rot=(0, 0, 0), arc=1., flat=1.):
        bm = bmesh.new(); rows = []; n = seg if arc >= 1 else int(seg * arc) + 1
        for i in range(n):
            a = TAU * arc * i / (seg if arc >= 1 else n - 1) if arc < 1 else TAU * i / seg; rows.append([bm.verts.new(((R + r * math.cos(b)) * math.cos(a), (R + r * math.cos(b)) * math.sin(a), r * flat * math.sin(b))) for b in [TAU * k / sub for k in range(sub)]])
        for i in range(n if arc >= 1 else n - 1):
            for k in range(sub): bm.faces.new((rows[i][k], rows[(i + 1) % n][k], rows[(i + 1) % n][(k + 1) % sub], rows[i][(k + 1) % sub]))
        if arc < 1: bm.faces.new(rows[0]); bm.faces.new(rows[-1][::-1])
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); R_ = {'z': (0, 0, 0), 'y': (-90, 0, 0), 'x': (0, 90, 0)}[axis]; bmesh.ops.transform(bm, matrix=s.M((0, 0, 0), R_), verts=bm.verts); s._add(bm, mat, s.M(c, rot)); return s
    def prism(s, pts, h, mat='hull', c=(0, 0, 0), rot=(0, 0, 0), bev=.06, taper=1.):
        """polygon in the xy plane, extruded along z, centred on z"""
        bm = bmesh.new(); cx = sum(p[0] for p in pts) / len(pts); cy = sum(p[1] for p in pts) / len(pts); a = [bm.verts.new((x, y, -h / 2)) for x, y in pts]; b = [bm.verts.new((cx + (x - cx) * taper, cy + (y - cy) * taper, h / 2)) for x, y in pts]; bm.faces.new(a[::-1]); bm.faces.new(b)
        for i in range(len(a)): j = (i + 1) % len(a); bm.faces.new((a[i], a[j], b[j], b[i]))
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces); s._add(bm, mat, s.M(c, rot), bev); return s
    def loft(s, rings, mat='hull', cap=True, bev=0, M=None):
        """rings: lists of 3D points, all equally long"""
        bm = bmesh.new(); vs = [[bm.verts.new(p) for p in r] for r in rings]; n = len(rings[0])
        for a, b in zip(vs, vs[1:]):
            for i in range(n):
                j = (i + 1) % n
                try: bm.faces.new((a[i], a[j], b[j], b[i]))
                except ValueError: pass
        if cap: bm.faces.new(vs[0][::-1]); bm.faces.new(vs[-1])
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-4); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); s._add(bm, mat, M, bev); return s
    def pipe(s, pts, r, mat='metal', seg=8, r2=None):
        pts = [V(p) for p in pts]; rings = []; up = V((0, 0, 1))
        for i, p in enumerate(pts):
            d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized(); u = up if abs(d.z) < .95 else V((1, 0, 0)); a = d.cross(u).normalized(); b = a.cross(d); rr = r if r2 is None else r + (r2 - r) * i / (len(pts) - 1); rings.append([p + (a * math.cos(t) + b * math.sin(t)) * rr for t in [TAU * k / seg for k in range(seg)]])
        return s.loft(rings, mat)
    def lattice(s, a, b, w, r=.06, mat='metal', n=6, w2=None):
        """square lattice mast from a to b"""
        a, b = V(a), V(b); d = (b - a).normalized(); u = d.cross(V((0, 0, 1)) if abs(d.z) < .9 else V((0, 1, 0))).normalized(); v = d.cross(u); w2 = w if w2 is None else w2; q = lambda t, i: a + (b - a) * t + (u * (1 if i in (0, 3) else -1) + v * (1 if i < 2 else -1)) * (w + (w2 - w) * t) * .5
        for i in range(4):
            s.pipe([q(0, i), q(1, i)], r, mat, 5)
            for k in range(n): s.pipe([q(k / n, i), q((k + 1) / n, (i + 1) % 4)], r * .6, mat, 4); s.pipe([q((k + 1) / n, i), q((k + 1) / n, (i + 1) % 4)], r * .6, mat, 4)
        return s
    def greeble(s, x0, x1, y0, y1, z, n, seed=1, mats=('dark', 'metal', 'hull'), h=(.15, .7), w=(.25, 1.1)):
        r = random.Random(seed)
        for _ in range(n):
            a, b, c = r.uniform(*w), r.uniform(*w), r.uniform(*h); x, y = r.uniform(x0, x1), r.uniform(y0, y1); k = r.random()
            if k < .7: s.box((x, y, z + c / 2), (a, b, c), r.choice(mats), .04)
            elif k < .88: s.cyl((x, y, z + c / 2), a * .4, c, r.choice(mats), seg=12, bev=.03)
            else: s.pipe([(x, y, z), (x, y, z + c), (x + a, y, z + c), (x + a, y, z)], .07, 'metal', 6)
        return s
    def write(s):
        os.makedirs(OUT, exist_ok=True); o = bytearray(b'MLSM'); W = lambda f, *a: o.extend(struct.pack('<' + f, *a))
        def S(t): b = t.encode(); W('H', len(b)); o.extend(b)
        parts = [(n, *p) for n, p in s.parts.items() if len(p[0].faces)]; W('H', len(parts)); total = 0
        for name, bm, piv, mats in parts:
            bmesh.ops.triangulate(bm, faces=bm.faces); bm.verts.ensure_lookup_table(); bm.normal_update(); S(name); W('3f', piv.x, piv.z, piv.y); uvl = bm.loops.layers.uv.active; vmap = {}; verts = []; sub = {i: [] for i in range(len(mats))}
            area = {f: f.calc_area() for f in bm.faces}
            for f in bm.faces:
                if area[f] < 1e-9: continue
                idx = []
                for l in f.loops:
                    n = V((0, 0, 0))
                    for g in l.vert.link_faces:
                        if g.normal.dot(f.normal) > .57 or g is f: n += g.normal * area[g]
                    n = n.normalized() if n.length > 1e-12 else f.normal; uv = l[uvl].uv if uvl else (0, 0); k = (l.vert.index, round(n.x, 2), round(n.y, 2), round(n.z, 2), round(uv[0], 4), round(uv[1], 4))
                    if k not in vmap: vmap[k] = len(verts); p = l.vert.co - piv; verts.append((p.x, p.z, p.y, n.x, n.z, n.y, uv[0], uv[1]))
                    idx.append(vmap[k])
                sub[f.material_index] += (idx[0], idx[2], idx[1])
            W('I', len(verts))
            for v in verts: W('8f', *v)
            use = [(i, m) for i, m in enumerate(mats) if sub[i]]; W('H', len(use))
            for i, m in use: S(m); W('I', len(sub[i])); o.extend(struct.pack(f'<{len(sub[i])}I', *sub[i])); total += len(sub[i]) // 3
            bm.free()
        W('H', len(s.sockets))
        for n, p, u, f, k in s.sockets: S(n); W('10f', p.x, p.z, p.y, u.x, u.z, u.y, f.x, f.z, f.y, k)
        open(f'{OUT}/{s.name}.bytes', 'wb').write(o); print(f'MODEL {s.name}: {total} triangles, {len(o) // 1024} KB', flush=True)
