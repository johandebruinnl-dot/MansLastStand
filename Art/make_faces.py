"""Portraits of all peoples: busts built from soft shapes, skin, fur, bark and metal, lit like a film.
usage: blender -b --factory-startup -P make_faces.py -- [names] [--small]"""
import bpy, math, random, sys, os
from mathutils import Vector, noise as mn, Matrix
OUT = r'D:/ClaudeCode/MansLastStand/Game/Assets/Game/Resources/Textures'; TAU = math.tau
FACES = {}
def face(col, light=1.0, bg=1.0):
    def d(f): FACES[f.__name__] = (f, col, light, bg); return f
    return d
V = Vector
# ------------------------------------------------ materials
def mat(name, col, rough=.5, metal=0, sss=0, emit=0, noise=0, nscale=6, bump=0, bscale=30, col2=None, coat=0, trans=0, veins=0):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; I = b.inputs; c = (*col, 1); I['Base Color'].default_value = c; I['Roughness'].default_value = rough; I['Metallic'].default_value = metal
    if sss: I['Subsurface Weight'].default_value = sss; I['Subsurface Radius'].default_value = (.25, .12, .08); I['Subsurface Scale'].default_value = .35
    if emit: I['Emission Color'].default_value = c; I['Emission Strength'].default_value = emit
    if coat: I['Coat Weight'].default_value = coat; I['Coat Roughness'].default_value = .08
    if trans: I['Transmission Weight'].default_value = trans; I['IOR'].default_value = 1.35
    tc = nt.nodes.new('ShaderNodeTexCoord')
    if noise or col2:
        n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = nscale; n.inputs['Detail'].default_value = 6; n.inputs['Roughness'].default_value = .62; nt.links.new(tc.outputs['Object'], n.inputs['Vector']); r = nt.nodes.new('ShaderNodeValToRGB'); r.color_ramp.elements[0].position = .36; r.color_ramp.elements[1].position = .66; k = 1 - noise; r.color_ramp.elements[0].color = (*(col2 or [x * k for x in col]), 1); r.color_ramp.elements[1].color = c; nt.links.new(n.outputs['Fac'], r.inputs['Fac']); nt.links.new(r.outputs['Color'], I['Base Color'])
        if emit: nt.links.new(r.outputs['Color'], I['Emission Color'])
    if bump:
        n = nt.nodes.new('ShaderNodeTexVoronoi' if veins else 'ShaderNodeTexNoise'); n.inputs['Scale'].default_value = bscale
        if not veins: n.inputs['Detail'].default_value = 8
        nt.links.new(tc.outputs['Object'], n.inputs['Vector']); u = nt.nodes.new('ShaderNodeBump'); u.inputs['Strength'].default_value = bump; u.inputs['Distance'].default_value = .05; nt.links.new(n.outputs['Distance' if veins else 'Fac'], u.inputs['Height']); nt.links.new(u.outputs['Normal'], I['Normal'])
    return m
def glow(col, k=6): return mat('glow', col, emit=k)
# ------------------------------------------------ shapes
def link(o, m=None, smooth=True):
    if o.name not in bpy.context.scene.collection.objects: bpy.context.scene.collection.objects.link(o)
    if m: o.data.materials.clear(); o.data.materials.append(m)
    if smooth and hasattr(o.data, 'polygons'): o.data.polygons.foreach_set('use_smooth', [True] * len(o.data.polygons))
    return o
def meta(parts, m, res=.045, rough=0, rscale=2.5, seed=0):
    """soft shapes that melt together. part: (x, y, z, rx, ry, rz[, minus])"""
    mb = bpy.data.metaballs.new('b'); mb.resolution = mb.render_resolution = res; mb.threshold = .3; o = bpy.data.objects.new('b', mb); bpy.context.scene.collection.objects.link(o)
    for p in parts:
        e = mb.elements.new(type='ELLIPSOID'); e.co = p[:3]; r = max(p[3:6]); e.radius = r * 1.47; e.size_x, e.size_y, e.size_z = (q / r for q in p[3:6]); e.stiffness = 4
        if len(p) > 6 and p[6]: e.use_negative = True
    bpy.context.view_layer.update(); me = bpy.data.meshes.new_from_object(o.evaluated_get(bpy.context.evaluated_depsgraph_get())); bpy.data.objects.remove(o); q = bpy.data.objects.new('meta', me); link(q, m)
    if rough:
        for v in me.vertices: v.co += v.normal * mn.fractal(v.co * rscale + V((seed, 0, 0)), 1, 2, 4) * rough
    me.update(); return q
def ball(p, r, m, s=(1, 1, 1), seg=48, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=seg // 2, radius=r, location=p, rotation=[math.radians(a) for a in rot]); o = bpy.context.object; o.scale = s; return link(o, m)
def cyl(p, r, h, m, r2=None, rot=(0, 0, 0), seg=48, bev=.02, smooth=True):
    bpy.ops.mesh.primitive_cone_add(vertices=seg, radius1=r, radius2=r if r2 is None else r2, depth=h, location=p, rotation=[math.radians(a) for a in rot]); o = bpy.context.object; link(o, m, smooth)
    if bev: b = o.modifiers.new('b', 'BEVEL'); b.width = bev; b.segments = 3; b.limit_method = 'ANGLE'; b.angle_limit = .6
    return o
def ring(p, r, t, m, rot=(0, 0, 0), s=(1, 1, 1)):
    bpy.ops.mesh.primitive_torus_add(major_radius=r, minor_radius=t, major_segments=72, minor_segments=16, location=p, rotation=[math.radians(a) for a in rot]); o = bpy.context.object; o.scale = s; return link(o, m)
def box(p, d, m, rot=(0, 0, 0), bev=.04):
    bpy.ops.mesh.primitive_cube_add(size=1, location=p, rotation=[math.radians(a) for a in rot]); o = bpy.context.object; o.scale = d; bpy.ops.object.transform_apply(location=False, rotation=False, scale=True); link(o, m, False); b = o.modifiers.new('b', 'BEVEL'); b.width = bev; b.segments = 4; return o
def tube(pts, r, m, r2=None, res=10, cyc=False):
    c = bpy.data.curves.new('t', 'CURVE'); c.dimensions = '3D'; c.bevel_depth = 1; c.bevel_resolution = 5; c.use_fill_caps = True; s = c.splines.new('NURBS'); s.points.add(len(pts) - 1); s.order_u = min(4, len(pts)); s.use_endpoint_u = True; s.resolution_u = res; s.use_cyclic_u = cyc; n = len(pts) - 1
    for i, p in enumerate(pts): s.points[i].co = (*p, 1); s.points[i].radius = r + ((r if r2 is None else r2) - r) * i / n
    o = bpy.data.objects.new('t', c); bpy.context.scene.collection.objects.link(o); c.materials.append(m); return o
def mirror(f): f(-1); f(1)
def cones(items, m, seg=5):
    """many thin cones in one mesh: (base, tip, radius)"""
    vs, fs = [], []
    for a, b, r in items:
        d = (b - a); 
        if d.length < 1e-5: continue
        d.normalize(); u = d.orthogonal().normalized(); w = d.cross(u); k = len(vs)
        for i in range(seg): t = TAU * i / seg; vs.append(a + u * math.cos(t) * r + w * math.sin(t) * r)
        vs.append(b); fs += [(k + i, k + (i + 1) % seg, k + seg) for i in range(seg)]
    me = bpy.data.meshes.new('c'); me.from_pydata(vs, [], fs); me.update(); o = bpy.data.objects.new('c', me); return link(o, m)
def fur(o, m, n, L, r=.012, down=.5, keep=None, out=1, seed=1, curl=.3):
    """bent hairs on the outside of a shape"""
    rnd = random.Random(seed); me = o.data; me.calc_loop_triangles(); tr = me.loop_triangles; ar = [t.area for t in tr]; pick = rnd.choices(range(len(tr)), ar, k=n); items = []
    for i in pick:
        t = tr[i]; a, b, c = (me.vertices[k].co for k in t.vertices); x, y = rnd.random(), rnd.random()
        if x + y > 1: x, y = 1 - x, 1 - y
        p = a + (b - a) * x + (c - a) * y; nrm = V(t.normal)
        if keep and not keep(p): continue
        ln = (L(p) if callable(L) else L) * rnd.uniform(.6, 1.2); d = (nrm * out + V((rnd.uniform(-curl, curl), rnd.uniform(-curl, curl), -down + rnd.uniform(-curl, curl)))).normalized(); q = p + d * ln * .5; e = q + (d + V((0, 0, -down * .8))).normalized() * ln * .5; items += [(p - nrm * .02, q + (e - q) * .15, r), (q - (q - p) * .1, e, r * .7)]
    return cones(items, m, 4)
def eye(p, r, iris, dark=(.005, .005, .008), white=(.75, .72, .66), look=(0, -1, 0), pr=.55, pup=.28, slit=0, em=0):
    ball(p, r, mat('sclera', white, .12, coat=1, noise=.12, nscale=9)); d = V(look).normalized(); q = V(p) + d * r * .30; a = d.to_track_quat('Z', 'Y').to_euler(); deg = [math.degrees(t) for t in a]
    dome(p, r * 1.012, d, pr, mat('iris', iris, .25, coat=1, emit=em, noise=.55, nscale=22)); dome(p, r * 1.022, d, pr * 1.06, mat('edge', tuple(x * .12 for x in iris), .25, coat=1), pr * .90); dome(p, r * 1.03, d, pup, mat('pupil', dark, .05, coat=1), 0, slit)
def dome(p, r, d, size, m, hole=0, slit=0):
    """the front of an eyeball: everything within an angle of where it looks"""
    n, k = 40, 8; q = V(d).to_track_quat('Z', 'Y'); vs, fs = [], []; a0, a1 = math.asin(min(.99, hole)), math.asin(min(.99, size))
    for i in range(k + 1):
        a = a0 + (a1 - a0) * i / k
        for j in range(n): t = TAU * j / n; x, y = math.sin(a) * math.cos(t), math.sin(a) * math.sin(t); x, y = (x * slit, y * 1.45) if slit else (x, y); vs.append(V(p) + q @ V((x, y, math.sqrt(max(0, 1 - x * x - y * y)))) * r)
    fs = [(i * n + j, i * n + (j + 1) % n, (i + 1) * n + (j + 1) % n, (i + 1) * n + j) for i in range(k) for j in range(n)]; me = bpy.data.meshes.new('d'); me.from_pydata(vs, [], fs); me.update(); return link(bpy.data.objects.new('d', me), m)
def collar(m, r0, r1, z0, z1, gap=50, y=.1, lean=0, edge=None, tip=0):
    """a standing collar: open in front by gap degrees on each side; tip: how much higher the front corners reach"""
    n, k = 48, 8; vs, fs = [], []; g = math.radians(gap)
    for i in range(n + 1):
        a = g + (TAU - 2 * g) * i / n; f = abs(i / n - .5) * 2
        for j in range(k + 1): s = j / k; r = r0 + (r1 - r0) * s ** 1.6; vs.append((math.sin(a) * r, y - math.cos(a) * r - lean * s, z0 + (z1 - z0 + tip * f ** 6) * s))
    fs = [(i * (k + 1) + j, (i + 1) * (k + 1) + j, (i + 1) * (k + 1) + j + 1, i * (k + 1) + j + 1) for i in range(n) for j in range(k)]; me = bpy.data.meshes.new('co'); me.from_pydata(vs, [], fs); me.update(); o = link(bpy.data.objects.new('co', me), m); q = o.modifiers.new('s', 'SOLIDIFY'); q.thickness = .06; q = o.modifiers.new('b', 'BEVEL'); q.width = .02; q.segments = 3
    if edge: tube([vs[i * (k + 1) + k] for i in range(n + 1)], .03, edge)
    return o
def lids(p, r, m, top=.35, bot=.5, w=1.12):
    """eyelids: a shell around the eye, open in front"""
    for s, k in ((1, top), (-1, bot)):
        o = ball(p, r * w, m, seg=40); me = o.data; import bmesh; b = bmesh.new(); b.from_mesh(me); [b.verts.remove(v) for v in list(b.verts) if (v.co.z * s < r * w * k and v.co.y < r * .2) or v.co.z * s < -.02]; b.to_mesh(me); b.free(); q = o.modifiers.new('s', 'SOLIDIFY'); q.thickness = r * .13; q = o.modifiers.new('d', 'SUBSURF'); q.levels = q.render_levels = 1
def shoulders(m, w=1.75, z=-2.35, d=.85, h=.62, neck=None): return meta([(0, .1, z - .3, 1.1, d, .8), (-w * .62, .1, z - .25, .85, d * .8, h), (w * .62, .1, z - .25, .85, d * .8, h), (-w, .1, z - .55, .55, d * .7, h), (w, .1, z - .55, .55, d * .7, h)], m, .06)
def neck(m, r=.48, z0=-2.3, z1=-.8, y=.12): return cyl((0, y, (z0 + z1) / 2), r * 1.12, z1 - z0, m, r * .92, bev=0)
def sph(a, b, r=1): """direction: a around, 0 = to the viewer, b up""" ; a, b = math.radians(a), math.radians(b); return V((math.sin(a) * math.cos(b), -math.cos(a) * math.cos(b), math.sin(b))) * r
# ------------------------------------------------ everybody
@face((.98, .72, .22))
def tamarin():
    skin = mat('s', (.20, .115, .085), .55, sss=.35, noise=.35, nscale=5, bump=.35, bscale=26); h = meta([(0, .05, .05, .84, .86, .92), (0, -.42, -.36, .42, .46, .36), (0, -.62, -.42, .30, .26, .2), (-.34, -.62, .22, .3, .22, .17), (.34, -.62, .22, .3, .22, .17), (-.33, -.93, .03, .21, .2, .18, 1), (.33, -.93, .03, .21, .2, .18, 1)], skin)
    mirror(lambda s: (eye((s * .33, -.69, .06), .215, (.42, .19, .03), pr=.78, pup=.42, look=(-s * .05, -1, .02)), lids((s * .33, -.69, .06), .215, skin, .55, .62), ball((s * .09, -1.09, -.31), .045, mat('n', (.02, .01, .01), .4)), ball((s * .93, .12, .12), .30, skin, (.35, .8, 1.15), rot=(0, 0, s * 20)), ball((s * .98, .02, .12), .19, mat('e', (.42, .2, .15), .5, sss=.5), (.3, .8, 1.15), rot=(0, 0, s * 20))))
    tube([(-.27, -1.0, -.56), (-.12, -1.08, -.61), (.12, -1.08, -.61), (.27, -1.0, -.55)], .018, mat('m', (.03, .01, .01), .6)); gold = mat('fur', (.95, .50, .10), .45, noise=.45, nscale=3); base = meta([(0, .28, .12, .93, .82, .98), (0, .3, -.8, .7, .6, .8)], mat('b', (.30, .13, .03), .8))
    fur(base, gold, 26000, lambda p: .42 + .30 * max(0, p.z) + (.35 if p.z < -.3 else 0), .011, .55, lambda p: p.y > -.22 or p.z > .74, seed=2, curl=.35); w = mat('w', (.95, .88, .75), .5); fur(h, w, 5200, .15, .008, .5, lambda p: p.z < -.36 and p.y < -.1 or abs(p.x) > .55 and p.y < 0 and p.z < .5, seed=3)
    cloth = mat('c', (.05, .16, .30), .8, bump=.3, bscale=60, noise=.3); shoulders(cloth, 1.6); ring((0, .1, -1.83), .72, .13, mat('o', (.9, .35, .05), .5, bump=.2)); ball((.62, -.72, -2.25), .12, mat('g', (1, .75, .2), .2, 1)); tube([(-1.0, -.62, -2.2), (-.4, -.95, -2.5), (.3, -.92, -2.75)], .06, mat('st', (.8, .75, .6), .6))
@face((.92, .50, .25))
def hurrim():
    skin = mat('s', (.30, .15, .085), .6, sss=.3, noise=.4, nscale=7, bump=.7, bscale=17); h = meta([(0, .05, .12, .70, .78, 1.02), (0, -.30, -.42, .44, .5, .62), (0, -.72, -.02, .16, .2, .5), (0, -.86, -.26, .19, .2, .15), (-.33, -.60, .33, .3, .22, .13), (.33, -.6, .33, .3, .22, .13), (-.31, -.92, .14, .21, .24, .13, 1), (.31, -.92, .14, .21, .24, .13, 1), (0, -.62, -.95, .3, .25, .3)], skin, rough=.03, rscale=5)
    mirror(lambda s: (eye((s * .29, -.66, .13), .17, (.75, .48, .10), pr=.7, pup=.25), lids((s * .29, -.66, .13), .17, skin, .30, .38), tube([(s * .25, -.80, -.62), (s * .36, -1.05, -.72), (s * .42, -1.18, -.50), (s * .40, -1.16, -.28)], .075, mat('t', (.82, .74, .58), .35, sss=.2), .012), [ball((s * (.42 + .02 * k), -.70 + .05 * k, -.12 - .13 * k), .032, mat('p', (.95, .9, .8), .5), seg=12) for k in range(4)]))
    cl = mat('cl', (.50, .20, .075), .9, bump=.6, bscale=70, noise=.45, nscale=4); cl2 = mat('cl2', (.12, .24, .28), .9, bump=.6, bscale=70, noise=.35)
    for k in range(5): ring((0, .22, .52 + k * .13), .92 - k * k * .022 + .06 * (k == 0), .15, cl if k % 2 else cl2, (12 + k * 3, (-1) ** k * 7, 0), (1, 1.05, 1.1))
    ball((0, .25, .85), .86, cl, (1, 1.05, .72)); ball((0, -.90, .80), .115, mat('j', (.05, .5, .55), .1, .3, coat=1)); ring((0, -.89, .80), .13, .03, mat('g', (.8, .5, .15), .3, 1), (80, 0, 0)); shoulders(cl, 1.7); meta([(0, .2, -.75, .92, .7, .62), (0, .1, -1.45, 1.0, .85, .5), (0, -.75, -.55, .75, .45, 1.3, 1)], cl2, .05, .05, 4); [ring((0, .05, -1.50 - k * .12), .60 + k * .05, .05, mat('g', (.8, .5, .15), .3, 1)) for k in range(4)]
@face((.95, .74, .30))
def brass():
    skin = mat('s', (.40, .37, .19), .55, sss=.35, noise=.3, nscale=6, bump=.4, bscale=22); h = meta([(0, .05, .1, .86, .85, .88), (-.32, -.62, -.36, .40, .34, .32), (.32, -.62, -.36, .4, .34, .32), (0, -.78, -.12, .28, .22, .18), (-.36, -.62, .33, .3, .2, .13), (.36, -.62, .33, .3, .2, .13), (0, -.42, -.72, .55, .45, .32), (-.36, -.93, .1, .2, .2, .13, 1), (.36, -.93, .1, .2, .2, .13, 1)], skin)
    br = mat('br', (.88, .56, .18), .22, 1, bump=.15, bscale=40); mirror(lambda s: (eye((s * .34, -.70, .11), .17, (.20, .30, .10), pr=.6), lids((s * .34, -.70, .11), .17, skin, .34, .42), tube([(s * .30, -.92, -.62), (s * .32, -1.06, -.95), (s * .28, -1.0, -1.25)], .10, mat('t', (.88, .80, .62), .3, sss=.2), .03)))
    ring((.35, -.90, .11), .24, .035, br, (84, 0, 8)); cyl((.35, -.90, .11), .23, .02, mat('gl', (.9, .95, 1), .02, trans=1), rot=(84, 0, 8), bev=0); tube([(.58, -.86, .02), (.80, -.7, -.5), (.72, -.75, -1.3), (.55, -.95, -2.0)], .014, br)
    fur(meta([(-.27, -.93, -.38, .30, .12, .13), (.27, -.93, -.38, .3, .12, .13), (-.62, -.80, -.30, .25, .1, .09), (.62, -.8, -.3, .25, .1, .09)], mat('mb', (.25, .14, .06), .8), .04), mat('mu', (.42, .22, .08), .5, noise=.4), 7000, .20, .010, .9, seed=4, curl=.2)
    felt = mat('fe', (.030, .028, .034), .55, bump=.25, bscale=90); cyl((0, .15, .74), 1.22, .07, felt, rot=(-7, 0, 0), bev=.03); cyl((0, .22, 1.42), .78, 1.35, felt, .86, (-7, 0, 0)); cyl((0, .16, .93), .815, .22, mat('rb', (.35, .06, .05), .5), rot=(-7, 0, 0)); cyl((.45, -.56, .98), .19, .08, br, rot=(83, 0, 24)); cyl((.45, -.62, .98), .09, .1, br, rot=(83, 0, 24), seg=8, smooth=False); ring((0, -.55, 1.12), .30, .045, br, (75, 0, 0), (1, .7, 1))
    coat = mat('co', (.13, .05, .035), .75, bump=.4, bscale=80); shoulders(coat, 1.8); mirror(lambda s: (box((s * .45, -.62, -1.78), (.62, .12, .7), mat('col', (.86, .82, .72), .7), (15, s * 28, s * -22)), cyl((s * 1.25, -.25, -2.0), .36, .08, br, rot=(30, s * 20, 0)))); ball((0, -.98, -1.75), .16, mat('ti', (.35, .06, .05), .4), (1.5, .8, .8))
@face((.15, .85, .90), .8)
def ulumi():
    c1 = mat('c1', (.035, .30, .34), .4, sss=.5, noise=.5, nscale=5, bump=.8, bscale=14, veins=1, col2=(.30, .08, .22)); h = meta([(0, .1, 0, .85, .8, .95), (0, -.3, -.55, .62, .55, .45), (0, .1, -1.2, .6, .55, .7), (-.45, -.5, .35, .35, .3, .3), (.45, -.5, .35, .35, .3, .3), (0, -.55, .62, .28, .25, .25)], c1, rough=.12, rscale=3); r = random.Random(5); tip = mat('tip', (.95, .42, .30), .4, sss=.6, noise=.3); lit = glow((.2, 1, .85), 7)
    def branch(p, d, L, w, n):
        q = p + d * L; mid = p + d * L * .5 + V((r.uniform(-.08, .08), r.uniform(-.08, .08), 0)); tube([p, mid, q], w, c1 if n > 1 else tip, w * .72)
        if n > 0: [branch(q, (d + V((r.uniform(-.8, .8), r.uniform(-.5, .5), r.uniform(0, .6)))).normalized(), L * r.uniform(.62, .85), w * .72, n - 1) for _ in range(2 if n > 1 else 3)]
        else: ball(q, w * 1.25, tip, seg=12)
    [branch(sph(a, b, .72) + V((0, .1, .12)), sph(a, b + 15), .42, .10, 3) for a, b in ((-70, 45), (-30, 62), (25, 60), (68, 42), (180, 70), (-115, 35), (115, 35), (-95, 8), (95, 8))]
    for x, z, s in ((-.46, .28, .20), (.46, .28, .2), (0, .58, .16), (-.22, -.02, .09), (.22, -.02, .09)): eye((x, -.72 - (.06 if s > .15 else .02), z), s, (.98, .85, .2), white=(.03, .05, .06), pr=.72, pup=.4, slit=.35 if s > .12 else 0, em=.8); ring((x, -.76, z), s * 1.06, s * .22, c1, (90, 0, 0))
    [tube([(x, -.72, -.45), (x * 1.3 + .05, -.98, -.85), (x * 1.6 - .06, -.92, -1.3), (x * 1.9 + r.uniform(-.1, .1), -1.05, -1.75 - abs(x) * .3)], .10, c1, .02) for x in (-.42, -.27, -.12, .04, .2, .36)]; [ball(sph(r.uniform(-85, 85), r.uniform(-60, 60), .93) + V((0, .02, 0)), .028, lit, seg=8) for _ in range(70)]
    meta([(0, .2, -2.5, 1.6, .9, .6), (-1.2, .2, -2.7, .9, .7, .6), (1.2, .2, -2.7, .9, .7, .6)], c1, .06, .16, 3); [branch(V((x, -.1, -2.1)), V((x * .3, -.2, 1)).normalized(), .28, .08, 2) for x in (-1.5, -1.05, 1.1, 1.55)]
@face((.95, .62, .32), .75)
def ghorl():
    skin = mat('s', (.56, .40, .36), .5, sss=.6, noise=.25, nscale=5, bump=.35, bscale=18); h = meta([(0, .1, 0, 1.08, .9, .74), (0, -.55, -.16, .55, .5, .42), (0, -.9, -.2, .3, .25, .25), (-.55, -.5, -.42, .5, .45, .32), (.55, -.5, -.42, .5, .45, .32), (0, -.3, -.75, .75, .6, .3)], skin, rough=.02, rscale=6); pink = mat('p', (.75, .20, .20), .3, sss=.6, coat=.5)
    for k in range(18): a = TAU * k / 18; L = .36 + .07 * (k % 3); c = V((math.cos(a), 0, math.sin(a))); p = V((0, -1.13, -.2)); tube([p + c * .08, p + c * L * .6 + V((0, -.10, 0)), p + c * L + V((0, -.16 + .05 * (k % 2), 0))], .055, pink, .02)
    mirror(lambda s: (ball((s * .06, -1.19, -.2), .038, mat('d', (.05, .01, .01), .5)), ball((s * .48, -.80, .24), .11, mat('e', (.01, .01, .012), .05, coat=1)), ring((s * .48, -.77, .24), .13, .04, skin, (86, 0, s * 25)), [tube([(s * (.35 + k * .06), -.95, -.28 - k * .05), (s * (.85 + k * .08), -1.10, -.24 - k * .13), (s * (1.25 + k * .05), -.95, -.40 - k * .2)], .010, mat('wh', (.9, .85, .8), .4), .003) for k in range(4)]))
    lea = mat('l', (.20, .10, .045), .55, bump=.5, bscale=35, noise=.35); met = mat('m', (.45, .42, .38), .35, 1, bump=.3, bscale=30); ring((0, .08, .42), .93, .09, lea, (-14, 0, 0), (1.05, .96, 1.6)); cyl((0, -.90, .62), .23, .22, met, rot=(80, 0, 0)); cyl((0, -1.02, .64), .17, .03, glow((1, .80, .45), 22), rot=(80, 0, 0)); bpy.ops.object.light_add(type='POINT', location=(0, -1.7, .7)); bpy.context.object.data.energy = 14; bpy.context.object.data.color = (1, .8, .5); bpy.context.object.data.shadow_soft_size = .2
    fur(h, mat('f', (.12, .08, .06), .5), 9000, .09, .007, .2, lambda p: p.z > .30 and p.y > -.5, seed=7); meta([(0, .15, -.9, .85, .7, .5), (0, .15, -1.5, .9, .7, .6)], skin, .05, .03, 5); shoulders(lea, 2.0, d=1.0); mirror(lambda s: (cyl((s * 1.35, .0, -2.05), .55, .22, met, .42, (18, s * 28, 0)), [ball((s * (1.02 + .22 * k), -.42, -2.02 - .1 * k), .05, met, seg=12) for k in range(4)])); tube([(-1.1, -.7, -1.9), (-.4, -1.05, -2.35), (.5, -1.05, -2.35), (1.1, -.7, -1.9)], .09, mat('ch', (.85, .6, .2), .3, 1))
@face((1.0, .42, .62))
def zefir():
    skin = mat('s', (.10, .10, .13), .5, noise=.4, bump=.6, bscale=16, veins=1); h = meta([(0, .1, .1, .66, .76, .72), (0, -.45, -.05, .34, .4, .32), (0, .15, -.85, .4, .42, .8)], skin); bk = mat('b', (.92, .62, .18), .25, coat=.6, noise=.35, nscale=4)
    me = tube([(0, -.55, .02), (0, -1.05, .06), (0, -1.42, -.10), (0, -1.56, -.42)], .27, bk, .02); tube([(0, -.55, -.18), (0, -.95, -.20), (0, -1.22, -.30)], .17, mat('b2', (.55, .30, .10), .3), .03); mirror(lambda s: (eye((s * .42, -.50, .24), .19, (1, .40, .05), white=(.9, .85, .7), look=(s * .30, -1, 0), pr=.75, pup=.38), ring((s * .43, -.53, .24), .215, .05, mat('r', (.85, .15, .25), .5), (80, 0, s * 20))))
    fe = [mat('f%d' % k, c, .45, noise=.35) for k, c in enumerate(((.95, .16, .36), (.98, .45, .60), (.55, .06, .30), (.98, .72, .30)))]; r = random.Random(3)
    def feather(p, d, L, w, m):
        d = d.normalized(); side = d.cross(V((0, 1, 0))); side = V((1, 0, 0)) if side.length < .1 else side.normalized(); n = 9; vs, fs = [], []
        for i in range(n + 1): t = i / n; c = p + d * L * t + V((0, .35 * L * t * t, -.10 * L * t * t)); ww = w * math.sin(min(1, t * 1.15 + .06) * math.pi) ** .7 if t < 1 else 0; vs += [c - side * ww + V((0, .05 * ww, 0)), c + V((0, -.02, 0)), c + side * ww + V((0, .05 * ww, 0))]
        for i in range(n): k = i * 3; fs += [(k, k + 1, k + 4, k + 3), (k + 1, k + 2, k + 5, k + 4)]
        q = bpy.data.meshes.new('f'); q.from_pydata(vs, [], fs); q.update(); link(bpy.data.objects.new('f', q), m)
    for k in range(26): a = -78 + k * 6.2; feather(V((0, .12, .35)) + V((math.sin(math.radians(a)) * .5, 0, math.cos(math.radians(a)) * .42)), V((math.sin(math.radians(a)), .25, math.cos(math.radians(a)))), r.uniform(.85, 1.15) * (1 - abs(a) / 260), .13, fe[k % 4])
    for k in range(230): a, b = r.uniform(-150, 150), r.uniform(-1.6, -.5); feather(V((math.sin(math.radians(a)) * (.40 + (-b - .5) * .35), .15 - math.cos(math.radians(a)) * (.42 + (-b - .5) * .25), b)), V((math.sin(math.radians(a)) * .5, -math.cos(math.radians(a)) * .5, -1)), .34, .09, fe[r.choice((0, 1, 1, 2))])
    si = mat('si', (.16, .10, .40), .4, bump=.2, bscale=60, noise=.4); shoulders(si, 1.55); [ring((0, .1, -1.78 - k * .13), .68 + k * .10, .08, [si, fe[3], mat('tq', (.05, .5, .55), .4)][k % 3], (6, 0, 0)) for k in range(3)]; mirror(lambda s: [ball((s * (.62 + .1 * k), -.35, -.12 - .16 * k), .055, mat('go', (1, .7, .2), .2, 1), seg=16) for k in range(3)])
@face((1.0, .42, .14), .9)
def rustkin():
    neck(mat('nk', (.05, .045, .04), .7, bump=.6), .42); ru = mat('ru', (.42, .15, .055), .65, .55, noise=.8, nscale=4, bump=.7, bscale=14, col2=(.12, .115, .11)); st = mat('st', (.30, .29, .28), .35, 1, noise=.5, bump=.4, bscale=20); dk = mat('dk', (.03, .028, .028), .6)
    meta([(0, .1, .1, .82, .82, .92), (0, -.25, -.55, .62, .6, .42)], ru, rough=.02, rscale=8); box((0, -.72, .22), (1.18, .34, .52), st, (6, 0, 0), .08); box((0, -.86, .22), (.96, .16, .22), dk, (6, 0, 0), .04); ball((.10, -.93, .22), .105, glow((1, .10, .02), 16)); bpy.ops.object.light_add(type='POINT', location=(.1, -1.25, .2)); l = bpy.context.object.data; l.energy = 6; l.color = (1, .15, .05); l.shadow_soft_size = .1
    cyl((0, -.78, -.42), .40, .36, st, .34, (90, 0, 0)); [box((x, -.99, -.42), (.045, .06, .5), dk, bev=.01) for x in (-.2, -.1, 0, .1, .2)]; mirror(lambda s: (tube([(s * .36, -.86, -.55), (s * .80, -.95, -.75), (s * .95, -.45, -1.2), (s * .75, .2, -1.7)], .13, dk), [ring((s * (.42 + .11 * k), -.88 - .03 * math.sin(k), -.57 - .06 * k), .145, .018, st, (0, 70 * s, 20)) for k in range(4)], cyl((s * .86, .05, .18), .26, .22, st, rot=(0, 90, 0)), cyl((s * .99, .05, .18), .10, .12, ru, rot=(0, 90, 0), seg=6, smooth=False)))
    box((-.42, -.5, .74), (.62, .5, .06), st, (38, -18, 10), .01); [ball((-.62 + .14 * k, -.70 + .02 * k, .70 + .02 * k), .028, dk, seg=10) for k in range(4)]; [cyl((x, .1, .95 + h / 2), .05, h, st, .02, (a, b, 0)) for x, h, a, b in ((-.3, .7, -10, -12), (.35, .9, -5, 14), (.05, .5, -20, 0))]; tube([(-.5, .1, 1.0), (-.7, .1, 1.5), (-.3, .1, 1.8)], .03, ru)
    shoulders(mat('cl', (.10, .085, .07), .9, bump=.8, bscale=30, noise=.4), 1.8); box((-1.35, -.1, -1.88), (1.05, 1.1, .12), ru, (12, -24, 0), .02); box((1.4, -.1, -1.95), (.9, 1.0, .12), st, (12, 22, 0), .02); [cyl((-1.65 + .28 * k, -.3, -1.62), .06, .42, st, .005, (0, -24 + 6 * k, 0), 8) for k in range(4)]; cyl((1.4, -.55, -1.87), .28, .05, mat('y', (.85, .6, .05), .6, noise=.6), rot=(30, 22, 0))
@face((.72, .90, .15), .85)
def kithrik():
    ch = mat('ch', (.13, .22, .035), .28, coat=.8, noise=.5, nscale=5, bump=.25, bscale=20, col2=(.05, .07, .02)); da = mat('da', (.05, .035, .025), .3, coat=.7); meta([(0, .1, .35, .78, .6, .42), (-.42, 0, .42, .42, .42, .34), (.42, 0, .42, .42, .42, .34), (0, -.25, -.12, .42, .42, .5), (0, -.40, -.55, .24, .26, .28)], ch, .035)
    ey = mat('ey', (.55, .10, .02), .12, coat=1, bump=1, bscale=26, veins=1, noise=.4, nscale=3, emit=.25); mirror(lambda s: (ball((s * .64, -.30, .36), .42, ey, (.72, .8, 1.15), rot=(10, s * 24, s * -20)), ring((s * .60, -.22, .36), .40, .05, da, (72, 0, s * 30), (.85, 1.2, 1)), tube([(s * .16, -.62, -.60), (s * .42, -.88, -.78), (s * .36, -1.06, -1.05), (s * .10, -1.05, -1.18)], .10, da, .015), tube([(s * .10, -.62, -.72), (s * .2, -.75, -.95), (s * .1, -.85, -1.1)], .06, ch, .02), tube([(s * .14, -.40, .68), (s * .35, -.75, 1.25), (s * .85, -.70, 1.75), (s * 1.35, -.45, 1.85)], .045, da, .010), ball((s * .16, -.55, .60), .07, glow((1, .7, .1), 2.5), seg=16)))
    [ring((0, .15, -.95 - k * .17), .34 + .05 * k, .11, ch if k % 2 else da, (8, 0, 0)) for k in range(5)]; meta([(0, .2, -2.25, 1.25, .8, .5), (-1.15, .15, -2.35, .7, .7, .55), (1.15, .15, -2.35, .7, .7, .55)], ch, .05); mirror(lambda s: ([cyl((s * (1.0 + .24 * k), -.05, -1.78 - .13 * k), .10, .55, da, .005, (-12, s * (25 + 12 * k), 0)) for k in range(4)], tube([(s * 1.5, -.3, -2.6), (s * 1.35, -1.1, -1.9), (s * .95, -1.35, -1.55)], .16, ch, .05), [cyl((s * (1.38 - .1 * k), -1.05 - .06 * k, -1.72 + .06 * k), .03, .22, da, .002, (60, s * 40, 0), 8) for k in range(4)]))
@face((.95, .93, .75), .8)
def aum():
    skin = mat('s', (.62, .70, .78), .4, sss=.6, noise=.15, bump=.15, bscale=20); h = meta([(0, .05, .1, .68, .72, .95), (0, -.25, -.45, .40, .45, .5), (0, -.68, -.06, .11, .13, .33), (-.27, -.62, .24, .26, .15, .08), (.27, -.62, .24, .26, .15, .08), (-.27, -.78, .08, .2, .12, .10, 1), (.27, -.78, .08, .2, .12, .1, 1)], skin); mirror(lambda s: (ball((s * .26, -.60, .07), .15, skin, (1.15, .8, .72)), tube([(s * .10, -.72, .05), (s * .26, -.755, .005), (s * .42, -.66, .06)], .012, mat('la', (.10, .12, .20), .5)), tube([(s * .26, -.70, -.08), (s * .27, -.72, -.35), (s * .22, -.66, -.62)], .010, glow((.55, .8, 1), 3))))
    lit = glow((1, .90, .55), 9); ring((0, .55, .45), 1.28, .022, lit, (90, 0, 0)); ring((0, .56, .45), 1.42, .008, lit, (90, 0, 0)); [ball((math.cos(TAU * k / 11) * 1.42, .55, .45 + math.sin(TAU * k / 11) * 1.42), .045, lit, seg=12) for k in range(11)]; ball((0, -.70, .62), .055, lit, (1, .5, 1.5), 16); tube([(0, -.72, .50), (0, -.72, .38)], .008, lit)
    cl = mat('cl', (.72, .66, .52), .85, bump=.35, bscale=50, noise=.2, nscale=3); 
    hood = meta([(0, .35, .30, 1.0, .85, 1.12), (0, .3, -.7, .95, .8, .8), (0, -.75, -.05, .66, .95, 1.10, 1), (0, -.85, -.65, .5, .8, .8, 1)], cl, .04); [tube([(math.sin(a) * .86, -.52 + abs(a) * .12, .22 + math.cos(a) * 1.02) for a in [(-2.5 + 5.0 * i / 14 + d) for i in range(15)]], .055, m) for d, m in ((0, mat('ed', (.80, .55, .18), .35, 1)),)]
    shoulders(cl, 1.75); r = random.Random(2); [tube([(x, -.72, -1.55), (x * 1.25, -.98, -2.1), (x * 1.5, -1.0, -2.9)], .09, cl) for x in (-1.0, -.72, -.45, .45, .72, 1.0)]; [ball((math.sin(a) * .62, -.72 - math.cos(a) * .22, -1.55 - math.cos(a) * .5), .07, mat('be', (.12, .20, .38), .2, coat=1), seg=16) for a in [(-1.5 + 3.0 * i / 14) for i in range(15)]]
@face((.60, .78, 1.0), .95)
def tikankar():
    po = mat('po', (.72, .76, .80), .16, .15, coat=1); st = mat('st', (.22, .24, .27), .3, 1, bump=.1); br = mat('br', (.85, .60, .28), .25, 1); dk = mat('dk', (.02, .022, .026), .4); lit = glow((.35, .80, 1), 9)
    meta([(0, .05, .15, .74, .72, .88), (0, -.18, -.36, .48, .44, .46)], po, .035); [tube([(math.sin(a) * .82, .02 - math.cos(a) * .82, .42 - .02 * abs(a)) for a in [(-1.6 + 3.2 * i / 12) for i in range(13)]], .012, dk)]; tube([(0, -.80, .98), (0, -.86, .55), (0, -.82, .1), (0, -.80, -.3), (0, -.62, -.8)], .010, dk)
    mirror(lambda s: (cyl((s * .32, -.70, .17), .245, .20, st, .225, (90, 0, 0)), ring((s * .32, -.80, .17), .225, .030, br, (90, 0, 0)), cyl((s * .32, -.80, .17), .19, .02, dk, rot=(90, 0, 0)), ring((s * .32, -.825, .17), .125, .018, lit, (90, 0, 0)), ball((s * .32, -.80, .17), .055, lit, seg=16), ball((s * .32, -.76, .17), .20, mat('g', (.9, .97, 1), .02, trans=1), (1, .45, 1)), cyl((s * .84, .08, .08), .24, .16, st, rot=(0, 90, 0)), cyl((s * .93, .08, .08), .14, .08, br, rot=(0, 90, 0)), tube([(s * .30, -.78, .50), (s * .46, -.74, .53)], .016, dk)))
    [box((x, -.74 + abs(x) * .25, -.42), (.035, .05, .16 - abs(x) * .12), dk, bev=.01) for x in (-.24, -.16, -.08, 0, .08, .16, .24)]; cyl((0, .1, 1.22), .05, .55, st, .03); ball((0, .1, 1.53), .09, glow((1, .55, .2), 8)); ring((0, .1, 1.06), .12, .03, br); [cyl((x, .12, -1.25), .055, 1.2, st) for x in (-.24, -.08, .08, .24)]; [ring((0, .12, -.95 - .16 * k), .33, .035, br if k % 2 else st) for k in range(5)]
    meta([(0, .1, -2.4, 1.2, .8, .55), (-1.15, .1, -2.35, .62, .62, .55), (1.15, .1, -2.35, .62, .62, .55)], po, .05); mirror(lambda s: (ring((s * 1.15, .05, -2.05), .38, .05, br, (20, s * 30, 0)), cyl((s * .30, -.90, -1.92), .26, .10, mat('bo', (.55, .05, .07), .35), .08, (90, s * 90, 0), 4, smooth=False))); ball((0, -.95, -1.92), .10, mat('bo', (.55, .05, .07), .35)); cyl((0, -.93, -2.45), .10, .06, lit, rot=(90, 0, 0))
@face((.95, .20, .32), .95)
def vaskar():
    sk = mat('s', (.27, .055, .060), .42, sss=.2, noise=.5, nscale=5, bump=1, bscale=15, veins=1, col2=(.09, .03, .045)); h = meta([(0, .08, .15, .72, .8, .82), (0, -.48, -.14, .42, .55, .36), (0, -.82, -.20, .34, .3, .24), (0, -.40, -.48, .46, .5, .24), (-.36, -.52, .38, .32, .32, .13), (.36, -.52, .38, .32, .32, .13), (-.37, -.90, .20, .2, .24, .11, 1), (.37, -.9, .2, .2, .24, .11, 1), (0, .1, -.9, .52, .5, .7)], sk, .04, .02, 7)
    ho = mat('ho', (.16, .12, .10), .35, noise=.4, coat=.4); go = mat('go', (.95, .62, .20), .22, 1, bump=.15, bscale=30); mirror(lambda s: (eye((s * .36, -.62, .20), .16, (1, .66, .05), white=(.35, .28, .05), pr=.8, slit=.3, em=.5, look=(s * .12, -1, 0)), lids((s * .36, -.62, .2), .16, sk, .22, .42), tube([(s * .10, -1.12, -.30), (s * .30, -1.06, -.36), (s * .50, -.72, -.32), (s * .62, -.40, -.18)], .016, mat('mo', (.02, .005, .005), .6)), ball((s * .10, -1.11, -.08), .035, mat('no', (.02, 0, 0), .5), seg=12), tube([(s * .45, -.15, .72), (s * .72, .15, 1.15), (s * .70, .35, 1.62), (s * .42, .3, 1.95)], .15, ho, .015), [cyl((s * (.62 + .05 * k), -.25 + .16 * k, -.34 + .02 * k), .07, .30, ho, .004, (30, s * 105, 0), 10) for k in range(4)]))
    [cyl((0, -.62 + .20 * k, .72 + .16 * math.sin(k * .7 + .4)), .09, .34, ho, .004, (-28 + 10 * k, 0, 0), 10) for k in range(6)]; [tube([(math.sin(a) * .78, -.05 - math.cos(a) * .80, .70 + .10 * math.cos(3 * a)) for a in [(-1.7 + 3.4 * i / 16) for i in range(17)]], .05, go)]; ball((0, -.90, .80), .12, mat('ru', (.8, .01, .05), .05, coat=1, emit=.6), (1, .7, 1.4)); [box((0, -1.00 + .0, -.52 - .0), (.01, .01, .01), go)]
    ve = mat('ve', (.20, .015, .05), .7, bump=.3, bscale=60, noise=.3); shoulders(ve, 1.9, d=.95); collar(ve, .80, 1.45, -1.95, -.15, 62, .15, -.15, go, .25); mirror(lambda s: (None, ball((s * 1.55, -.05, -2.1), .55, go, (1.1, 1, .55)))); tube([(-1.1, -.75, -1.75), (0, -1.15, -2.4), (1.1, -.75, -1.75)], .10, go); ball((0, -1.12, -2.35), .24, go, (1, .5, 1)); ball((0, -1.22, -2.35), .13, mat('ru', (.8, .01, .05), .05, coat=1, emit=.6))
@face((.60, .42, 1.0), .85)
def nommari():
    sk = mat('s', (.26, .18, .50), .32, sss=.8, noise=.25, nscale=3, bump=.10, bscale=18, col2=(.16, .20, .52), coat=.4); h = meta([(0, .15, .52, 1.02, 1.0, .98), (0, -.18, -.22, .56, .56, .58), (0, -.32, -.62, .30, .34, .3), (0, .15, -1.2, .26, .28, .9), (-.38, -.74, .02, .3, .24, .22, 1), (.38, -.74, .02, .3, .24, .22, 1)], sk, .04); bl = mat('bl', (.004, .004, .012), .03, coat=1)
    mirror(lambda s: (ball((s * .36, -.52, .03), .30, bl, (1.05, .72, .86), rot=(0, s * 24, 0)), ball((s * .04, -.66, -.42), .018, bl, seg=10), tube([(s * .95, .10, .10), (s * 1.18, .0, -.35), (s * 1.10, -.15, -1.0), (s * 1.22, -.2, -1.7)], .13, sk, .03), tube([(s * .80, .25, -.10), (s * .92, .2, -.7), (s * .82, .05, -1.35), (s * .92, 0, -1.9)], .11, sk, .03))); lit = glow((.45, .75, 1), 6); r = random.Random(9)
    [ball(V((0, .15, .52)) + sph(a, b, 1.015), .020 + .014 * math.sin(k) ** 2, lit, seg=10) for k, (a, b) in enumerate([(s * (6 + 5.2 * i), 26 + 15 * math.sin(i * .42)) for i in range(15) for s in (-1, 1)] + [(s * (8 + 6 * i), 46 + 10 * math.sin(i * .5)) for i in range(11) for s in (-1, 1)] + [(0, 14 + 7 * i) for i in range(7)])]
    cl = mat('cl', (.07, .10, .22), .45, bump=.2, bscale=60, noise=.3); shoulders(cl, 1.45, d=.75); [ring((0, .12, -1.72 - .10 * k), .42 + .13 * k, .05, mat('si', (.70, .76, .90), .2, 1), (4, 0, 0)) for k in range(3)]; ball((0, -.62, -2.02), .12, lit, (1, .6, 1.3))
@face((.55, .95, .40), .85)
def oolan():
    ba = mat('ba', (.18, .115, .065), .85, noise=.5, nscale=5, bump=1, bscale=9, col2=(.07, .045, .028)); r = random.Random(4); h = meta([(0, .1, 0, .66, .66, 1.0), (0, -.15, -.65, .50, .5, .7), (0, -.66, -.10, .15, .22, .42), (-.30, -.52, .32, .32, .22, .13), (.30, -.52, .32, .32, .22, .13), (-.28, -.76, .10, .2, .22, .13, 1), (.28, -.76, .1, .2, .22, .13, 1), (0, -.70, -.62, .26, .16, .06, 1), (0, .15, -1.6, .6, .55, .9)], ba, .035)
    for v in h.data.vertices: a = math.atan2(v.co.x, -v.co.y); v.co += v.normal * (.055 * math.sin(a * 19 + 3 * mn.noise(v.co * 1.6)) + .05 * mn.fractal(v.co * 5, 1, 2, 4))
    h.data.update(); lit = glow((.45, 1, .30), 11); mirror(lambda s: (ball((s * .27, -.70, .09), .10, lit, (1.25, .7, .75)), ball((s * .27, -.60, .09), .17, mat('dk', (.01, .008, .005), .9))))
    lv = [mat('l%d' % k, c, .5, sss=.2, noise=.3) for k, c in enumerate(((.14, .42, .06), (.28, .55, .08), (.62, .50, .08), (.08, .30, .08)))]; leaves = [[], [], [], []]
    def branch(p, d, L, w, n):
        q = p + d * L; tube([p, p + d * L * .5 + V((r.uniform(-.08, .08), r.uniform(-.08, .08), 0)), q], w, ba, w * .65)
        if n: [branch(q, (d + V((r.uniform(-.75, .75), r.uniform(-.55, .4), r.uniform(-.25, .5)))).normalized(), L * r.uniform(.65, .9), w * .64, n - 1) for _ in range(3 if n < 3 else 2)]
        if n < 2: [leaves[r.randrange(4)].append((q + V((r.gauss(0, .10), r.gauss(0, .10), r.gauss(0, .09))), r.random())) for _ in range(7)]
    [branch(V((x, .1, z)), V(d).normalized(), .55, .13, 3) for x, z, d in ((-.42, .72, (-.8, .1, .8)), (.42, .72, (.8, .1, .8)), (0, .95, (.15, .2, 1)), (-.2, .85, (-.35, -.1, 1)), (.25, .85, (.4, .1, 1)))]
    for k in range(4):
        vs, fs = [], []
        for p, t in leaves[k]: u = V((r.uniform(-1, 1), r.uniform(-1, .2), r.uniform(-.8, .5))).normalized(); w = u.orthogonal().normalized(); s = .085 + .05 * t; i = len(vs); vs += [p, p + u * s + w * s * .55, p + u * s * 2.1, p + u * s - w * s * .55]; fs.append((i, i + 1, i + 2, i + 3))
        q = bpy.data.meshes.new('lv'); q.from_pydata(vs, [], fs); q.update(); link(bpy.data.objects.new('lv', q), lv[k], False)
    fur(h, mat('mo', (.16, .34, .05), .8, noise=.4), 9000, .07, .011, .3, lambda p: mn.noise(p * 2.2) > .16 and p.y > -.62, seed=5); s = meta([(0, .2, -2.4, 1.3, .85, .6), (-1.2, .2, -2.45, .75, .7, .5), (1.2, .2, -2.45, .75, .7, .5)], ba, .05, .14, 3); fur(s, mat('mo2', (.16, .34, .05), .8, noise=.4), 9000, .10, .013, .2, lambda p: mn.noise(p * 1.7) > -.05, seed=6); [ball((r.uniform(-1.7, 1.7), -.75, r.uniform(-2.3, -1.9)), .045, glow((1, .9, .45), 5), seg=10) for _ in range(9)]
@face((.72, .93, 1.0), .7)
def sehrin():
    cr = mat('cr', (.62, .86, 1), .04, trans=.92, coat=1); c2 = mat('c2', (.42, .72, .98), .10, .1, coat=1, noise=.4, nscale=2, emit=.10); lit = glow((.55, .88, 1), 10); r = random.Random(12)
    def shard(p, d, L, w, m, n=6):
        d = V(d).normalized(); q = d.to_track_quat('Z', 'Y'); vs = [q @ V((math.cos(TAU * i / n) * w * k, math.sin(TAU * i / n) * w * k * .8, z)) + V(p) for k, z in ((.55, -L * .35), (1, 0), (.86, L * .62)) for i in range(n)] + [V(p) + d * L, V(p) - d * L * .5]; fs = [(a * n + i, a * n + (i + 1) % n, (a + 1) * n + (i + 1) % n, (a + 1) * n + i) for a in range(2) for i in range(n)] + [(2 * n + i, 2 * n + (i + 1) % n, 3 * n) for i in range(n)] + [((i + 1) % n, i, 3 * n + 1) for i in range(n)]
        me = bpy.data.meshes.new('s'); me.from_pydata(vs, [], fs); me.update(); return link(bpy.data.objects.new('s', me), m, False)
    core = shard((0, 0, -.25), (0, -.06, 1), 1.15, .56, c2, 7); shard((0, -.12, -.35), (0, -.12, -1), .95, .42, c2, 6); mirror(lambda s: (shard((s * .20, -.40, .20), (s * .55, -.65, .12), .36, .15, cr, 5), shard((s * .36, -.08, -.10), (s * .5, -.2, 1), 1.15, .27, cr, 6), shard((s * .34, -.18, -.45), (s * .35, -.25, -1), .75, .22, cr, 5), ball((s * .23, -.60, .12), .070, lit, (1.5, .7, .6)), shard((s * .62, .15, .15), (s * .9, .1, .75), 1.25, .18, cr, 6), shard((s * .52, .25, .45), (s * .45, .1, 1), 1.55, .20, c2, 6), shard((s * .78, .2, -.25), (s * 1, .1, .15), .95, .13, cr, 5)))
    shard((0, .1, .72), (0, .05, 1), 1.05, .27, cr, 6); shard((0, -.55, -.10), (0, -.55, -.85), .42, .10, cr, 4); ball((0, .02, .15), .30, glow((.45, .80, 1), 5)); [shard((r.uniform(-1.9, 1.9), r.uniform(-.2, .5), -2.7), (r.uniform(-.5, .5), r.uniform(-.4, .2), 1), r.uniform(.6, 1.15), r.uniform(.16, .30), r.choice((cr, c2)), r.choice((5, 6))) for _ in range(26)]; shard((0, .1, -1.5), (0, 0, 1), .8, .26, c2, 6)
    [shard((r.uniform(-2, 2), r.uniform(-.8, 1), r.uniform(-1.6, 1.9)), (r.uniform(-1, 1), r.uniform(-1, 1), 1), .12, .035, lit if r.random() < .3 else cr, 4) for _ in range(30)]
@face((1.0, .24, .14), .95)
def volkar():
    st = mat('st', (.16, .155, .16), .32, 1, noise=.35, bump=.25, bscale=25); re = mat('re', (.45, .030, .022), .4, .2, noise=.3); dk = mat('dk', (.015, .015, .017), .5); fu = meta([(0, .15, -1.42, 1.02, .85, .34), (-.62, 0, -1.55, .5, .7, .32), (.62, 0, -1.55, .5, .7, .32)], dk, .05); fur(fu, mat('fu', (.13, .085, .055), .6, noise=.6, nscale=4, col2=(.40, .33, .26)), 22000, .32, .011, .15, seed=3, curl=.6)
    meta([(0, .10, .22, .74, .74, .84), (0, -.02, -.34, .62, .62, .48)], st, .035); box((0, -.76, .14), (1.12, .34, .26), dk, (0, 0, 0), .05); box((0, -.935, .14), (.92, .05, .06), glow((1, .10, .03), 14), bev=.01); bpy.ops.object.light_add(type='POINT', location=(0, -1.25, .15)); l = bpy.context.object.data; l.energy = 5; l.color = (1, .15, .06); l.shadow_soft_size = .15
    mirror(lambda s: (box((s * .30, -.86, -.30), (.52, .10, .62), st, (6, 0, s * 24), .05), [box((s * .24, -.945, -.22 - .11 * k), (.24, .05, .035), dk, (6, 0, s * 24), .01) for k in range(4)], cyl((s * .80, .02, .0), .28, .20, st, rot=(0, 90, 0)), cyl((s * .91, .02, 0), .12, .1, re, rot=(0, 90, 0)), box((s * .62, -.62, .42), (.42, .32, .07), st, (20, s * 10, s * 38), .03))); tube([(0, -.90, .34), (0, -.86, .72), (0, -.45, 1.10), (0, .10, 1.20), (0, .62, 1.0), (0, .92, .5)], .10, re); box((0, -.93, .40), (.16, .10, .34), re, (-8, 0, 0), .03); cyl((0, -1.00, .50), .13, .05, mat('go', (.9, .6, .2), .25, 1), rot=(80, 0, 0), seg=5, smooth=False)
    shoulders(mat('co', (.10, .095, .085), .8, bump=.4, bscale=50), 1.85); mirror(lambda s: (ball((s * 1.45, -.05, -2.15), .60, st, (1.1, 1.05, .6)), box((s * 1.45, -.52, -2.1), (.5, .06, .12), re, (30, 0, 0), .02), [cyl((s * .42, -.93, -2.05 - .24 * k), .06, .04, mat('go', (.9, .6, .2), .25, 1), rot=(90, 0, 0)) for k in range(3)]))
@face((1.0, .78, .30), .95)
def meridian():
    go = mat('go', (.96, .66, .25), .18, 1, bump=.06, bscale=14); wh = mat('wh', (.86, .83, .76), .45, sss=.1); bl = mat('bl', (.012, .014, .028), .6, bump=.2, bscale=80); h = meta([(0, .08, .12, .70, .76, .90), (0, -.22, -.42, .46, .5, .48), (0, -.68, -.10, .12, .20, .34), (0, -.80, -.20, .12, .12, .1), (-.28, -.60, .27, .26, .16, .08), (.28, -.6, .27, .26, .16, .08), (-.27, -.80, .10, .20, .16, .11, 1), (.27, -.8, .1, .2, .16, .11, 1), (0, -.62, -.52, .20, .13, .08), (0, -.50, -.75, .24, .2, .16)], wh, .03)
    mirror(lambda s: (ball((s * .26, -.58, .10), .15, mat('d', (.004, .004, .006), .1, coat=1), (1.25, .7, .75)), tube([(s * .08, -.74, .06), (s * .24, -.79, .20), (s * .46, -.66, .16), (s * .60, -.50, .26)], .028, go, .010), tube([(s * .10, -.74, .02), (s * .26, -.76, -.04), (s * .46, -.64, .06)], .022, go), tube([(s * .30, -.70, -.14), (s * .46, -.62, -.30), (s * .36, -.62, -.46), (s * .26, -.68, -.34)], .018, go), ball((s * .27, -.695, .14), .022, glow((1, .85, .5), 3), seg=10))); tube([(-.18, -.74, -.52), (0, -.775, -.50), (.18, -.74, -.52)], .035, go); ball((0, -.72, .52), .10, mat('bl2', (.02, .12, .5), .05, coat=1, emit=.3), (1, .6, 1.4)); [tube([(0, -.76, .42), (s * .14, -.74, .58), (s * .30, -.62, .52)], .016, go) for s in (-1, 1)]
    cyl((0, .15, .80), .80, .42, bl, .70); 
    for s in (-1, 1): # the brim of the bicorne, turned up in front and at the back
        n = 24; vs, fs = [], []
        for i in range(n + 1): a = -1.45 + 2.9 * i / n; x = math.sin(a) * 1.32; y = .15 + s * (.86 * math.cos(a) * .9 + .04); z = .62 + .30 * (1 - math.cos(a)) * .4; H = .92 * math.cos(a * .82) + .10; vs += [(x, y, z), (x * .96, y + s * .10, z + H * .55), (x * .90, y - s * .02, z + H)]
        for i in range(n): k = i * 3; fs += [(k, k + 3, k + 4, k + 1), (k + 1, k + 4, k + 5, k + 2)]
        me = bpy.data.meshes.new('br'); me.from_pydata(vs, [], fs); me.update(); o = link(bpy.data.objects.new('br', me), bl); q = o.modifiers.new('s', 'SOLIDIFY'); q.thickness = .06; q = o.modifiers.new('d', 'SUBSURF'); q.levels = q.render_levels = 2; tube([vs[i * 3 + 2] for i in range(n + 1)], .035, go)
    cyl((.52, -.78, 1.05), .17, .05, go, rot=(80, 0, 25)); cyl((.52, -.81, 1.05), .08, .05, mat('bl2', (.02, .12, .5), .1, coat=1), rot=(80, 0, 25)); neck(bl, .40); co = mat('co', (.030, .05, .13), .7, bump=.25, bscale=70); shoulders(co, 1.75); r = random.Random(1)
    for k in range(5): ring((0, .02, -1.18 - k * .13), .50 + .07 * k, .075, wh, (8, (-1) ** k * 4, 0)); 
    [ball((r.uniform(-.24, .24), -.72 - .06 * k, -1.55 - .13 * k), .17, wh, (1.25, .5, .7), 20, (r.uniform(-30, 30), 0, r.uniform(-20, 20))) for k in range(8)]; mirror(lambda s: (tube([(s * .55, -.60, -1.65), (s * .62, -.95, -2.2), (s * .60, -1.0, -2.9)], .06, go), cyl((s * 1.42, -.05, -2.0), .42, .10, go, rot=(16, s * 20, 0)), [tube([(s * (1.12 + .10 * k), -.42, -2.05), (s * (1.14 + .1 * k), -.52, -2.45)], .035, go) for k in range(7)]))
@face((.25, .95, .72))
def ommi():
    sk = mat('s', (.045, .34, .25), .32, sss=.5, noise=.45, nscale=4, bump=.45, bscale=16, col2=(.24, .46, .10), coat=.5); be = (.62, .66, .36); h = meta([(0, .1, .05, 1.0, .86, .72), (0, -.38, -.30, .86, .6, .42), (-.50, -.12, .62, .36, .36, .36), (.50, -.12, .62, .36, .36, .36), (0, .1, -1.0, .72, .65, .7), (0, -.40, -.85, .62, .5, .4)], sk, .04)
    mirror(lambda s: (eye((s * .50, -.32, .68), .30, (.95, .62, .08), pr=.80, pup=.40, slit=0, look=(-s * .06, -1, -.05), em=.12), lids((s * .50, -.32, .68), .30, sk, .50, .62), ball((s * .13, -.965, -.05), .03, mat('n', (.01, .03, .02), .5), seg=12), ball((s * .98, .12, .02), .17, mat('ea', (.10, .42, .34), .4, sss=.4), (.4, 1, 1)), ring((s * 1.06, .02, -.32), .13, .025, mat('go', (1, .7, .2), .2, 1), (0, 80, 0)), ball((s * 1.06, .02, -.52), .07, mat('g2', (.9, .25, .1), .1, coat=1), seg=16)))
    tube([(-.88, -.55, -.10), (-.62, -.90, -.34), (0, -1.06, -.44), (.62, -.90, -.34), (.88, -.55, -.10)], .030, mat('m', (.02, .05, .04), .5)); [ball((math.sin(a) * .8, -.42 - .5 * math.cos(a), -.75 - .16 * math.cos(a)), .10, sk, seg=16) for a in [(-1 + 2 * i / 7) for i in range(8)]]
    si = mat('si', (.55, .12, .07), .45, bump=.25, bscale=60, noise=.35); go = mat('go', (1, .7, .2), .2, 1); shoulders(si, 1.75, d=.95); [ring((0, .05, -1.62 - .15 * k), .80 + .14 * k, .10, m, (8, 0, 0)) for k, m in enumerate((go, si, mat('tu', (.05, .45, .50), .4), go))]; cyl((0, .15, .98), .42, .34, si, .34, (-4, 0, 0)); ring((0, .13, .84), .45, .05, go, (-4, 0, 0)); ball((0, .15, 1.24), .10, go, seg=20); [cyl((math.sin(a) * .95, -.45 - .62 * math.cos(a), -2.12 - .10 * math.cos(a)), .12, .03, go, rot=(75, 0, math.degrees(a))) for a in [(-1 + 2 * i / 8) for i in range(9)]]
@face((.82, .62, 1.0), .75)
def lumen():
    sk = mat('s', (.62, .48, .92), .22, sss=.9, trans=.25, coat=.8, emit=.12, noise=.3, nscale=3, col2=(.38, .52, .98)); h = meta([(0, .05, .55, .66, .66, .86), (0, -.18, .08, .40, .44, .45), (0, .08, -.7, .20, .2, 1.05), (-.27, -.62, .42, .2, .2, .13, 1), (.27, -.62, .42, .2, .2, .13, 1), (0, .05, -1.7, .34, .3, .4)], sk, .035); lit = glow((.86, .66, 1), 8); li2 = glow((.45, .85, 1), 8); mirror(lambda s: (ball((s * .25, -.46, .43), .135, mat('e', (.95, .9, 1), .05, emit=2.6, coat=1), (1.35, .7, .8), rot=(0, s * 22, 0)), tube([(s * .10, -.55, .62), (s * .28, -.53, .82), (s * .46, -.36, 1.05), (s * .52, -.05, 1.32)], .016, lit, .006), tube([(s * .16, -.52, .20), (s * .30, -.42, .0), (s * .22, -.20, -.5), (s * .16, -.12, -1.3)], .014, li2, .006)))
    r = random.Random(8); [tube([(math.sin(a) * .42, .1 + .1 * math.cos(a), 1.22), (math.sin(a) * .95, .25, 1.62 + .15 * math.cos(3 * a)), (math.sin(a) * 1.35, .35, 1.1), (math.sin(a) * (1.40 + .18 * r.random()), .3, .25 - .4 * r.random()), (math.sin(a) * (1.15 + .5 * r.random()), .25, -.9 - .7 * r.random())], .055, sk, .010) for a in [(-1.5 + 3.0 * i / 13) for i in range(14)]]; [ball((math.sin(a) * 1.36, .30, 1.0 - .5 * r.random()), .045, li2 if i % 2 else lit, seg=12) for i, a in enumerate([(-1.5 + 3.0 * i / 13) for i in range(14)])]
    tube([(-.09, -.54, .02), (0, -.56, .0), (.09, -.54, .02)], .012, lit); cl = mat('cl', (.80, .78, .92), .35, sss=.3, bump=.10, bscale=40, noise=.2); meta([(0, .15, -2.35, 1.05, .6, .42), (-.9, .15, -2.55, .6, .5, .42), (.9, .15, -2.55, .6, .5, .42)], cl, .05); [ring((0, .08, -1.45 - .12 * k), .30 + .05 * k * k, .022, lit if k % 2 else mat('si', (.85, .85, .95), .15, 1), (6, 0, 0)) for k in range(5)]; [tube([(x, -.45, -2.0), (x * 1.2, -.62, -2.45), (x * 1.3, -.6, -3)], .02, li2) for x in (-.8, -.4, 0, .4, .8)]
@face((1.0, .52, .15), .95)
def drovane():
    sk = mat('s', (.30, .20, .145), .6, sss=.3, noise=.4, nscale=6, bump=.7, bscale=16); h = meta([(0, .1, .1, .88, .86, .82), (0, -.55, -.20, .46, .5, .36), (0, -.92, -.16, .32, .22, .25), (-.42, -.45, -.38, .45, .45, .4), (.42, -.45, -.38, .45, .45, .4), (0, -.4, -.72, .55, .5, .3), (-.38, -.60, .32, .36, .28, .14), (.38, -.6, .32, .36, .28, .14), (-.40, -.93, .12, .2, .2, .12, 1), (.40, -.93, .12, .2, .2, .12, 1)], sk, .04, .025, 6)
    iv = mat('iv', (.80, .70, .50), .35, noise=.35, sss=.1); st = mat('st', (.20, .19, .18), .4, 1, noise=.4, bump=.5, bscale=18); pa = mat('pa', (.95, .32, .03), .6, noise=.35); dk = mat('dk', (.02, .012, .01), .6); mirror(lambda s: (ball((s * .12, -1.13, -.14), .06, dk, (.8, .6, 1.2), 16), tube([(s * .34, -.92, -.50), (s * .52, -1.18, -.52), (s * .62, -1.22, -.22), (s * .56, -1.12, .02)], .105, iv, .012), tube([(s * .60, .05, .62), (s * 1.10, .0, .80), (s * 1.38, -.20, 1.15), (s * 1.28, -.35, 1.60)], .19, iv, .02), [ring((s * (.72 + .13 * k), .03 - .01 * k, .68 + .035 * k), .20 - .015 * k, .025, st, (0, 72 * s, 0)) for k in range(3)], ball((s * .98, .15, .0), .24, sk, (.45, .9, 1.25), rot=(0, s * -35, 0))))
    eye((-.38, -.70, .13), .15, (1, .45, .05), white=(.55, .45, .30), pr=.62, em=.3); lids((-.38, -.70, .13), .15, sk, .20, .35); ball((.38, -.70, .13), .20, mat('pt', (.03, .02, .018), .5, bump=.4), (1.1, .6, .95)); tube([(.38, -.86, .20), (.0, -.92, .42), (-.45, -.70, .58), (-.85, -.1, .60)], .028, dk); tube([(.50, -.80, .05), (.85, -.35, -.15), (.95, .2, -.3)], .028, dk); [box((-.38 + dx, -.86 + abs(dx) * .3, -.13 - .02 * k), (.07, .06, .30), pa, (0, 12, 12), .02) for k, dx in enumerate((-.14, 0, .14))]
    meta([(0, .15, .48, .92, .88, .62)], st, .04); ring((0, .08, .44), .90, .06, st, (-6, 0, 0)); [ball((math.sin(a) * .92, .08 - math.cos(a) * .92, .50), .045, iv, seg=12) for a in [(-1.5 + 3.0 * i / 9) for i in range(10)]]; cyl((0, .1, 1.20), .10, .5, iv, .004); fur(h, mat('be', (.13, .055, .02), .55, noise=.5), 9000, .42, .010, 1.0, lambda p: p.z < -.52 and p.y < -.05 or abs(p.x) > .72 and p.z < -.1, seed=4, curl=.35)
    co = mat('co', (.13, .075, .045), .85, bump=.6, bscale=30, noise=.4); s = shoulders(co, 1.95, d=1.0); fur(s, mat('fu', (.24, .15, .09), .6, noise=.6), 15000, .34, .012, .6, lambda p: abs(p.x) > .7 or p.y > 0, seed=6, curl=.6); tube([(-1.2, -.7, -1.8), (0, -1.12, -2.6), (.4, -1.1, -2.9)], .09, mat('le', (.18, .08, .04), .5)); [cyl((-1.0 + .3 * k, -.86 - .10 * k, -1.98 - .22 * k), .035, .26, iv, .006, (60, 30, 0), 10) for k in range(4)]
@face((1.0, .10, .42), .55, .8)
def sarrakh():
    bo = mat('bo', (.040, .024, .045), .28, coat=.7, noise=.5, nscale=4, bump=.6, bscale=12, col2=(.015, .008, .016)); fl = mat('fl', (.30, .012, .07), .3, sss=.4, coat=.6, noise=.5, emit=.25); lit = glow((1, .07, .36), 16); h = meta([(0, .1, .25, .72, .85, .82), (0, -.45, .15, .42, .45, .55), (0, -.62, -.25, .28, .4, .35), (-.40, -.38, .32, .28, .4, .16), (.40, -.38, .32, .28, .4, .16), (-.28, -.88, .16, .18, .22, .09, 1), (.28, -.88, .16, .18, .22, .09, 1), (0, -.95, .52, .1, .2, .14, 1), (0, .1, -.8, .42, .45, .7)], bo, .035, .035, 5)
    mirror(lambda s: (ball((s * .27, -.70, .16), .085, lit, (1.7, .6, .55), rot=(0, s * -26, 0)), tube([(s * .30, -.10, .85), (s * .62, .15, 1.35), (s * .85, .45, 1.95), (s * .72, .6, 2.6)], .17, bo, .008), tube([(s * .58, .0, .55), (s * 1.05, .1, .95), (s * 1.45, .3, 1.55), (s * 1.42, .4, 2.1)], .13, bo, .008), tube([(s * .66, .0, .15), (s * 1.10, -.05, .30), (s * 1.42, .1, .72)], .10, bo, .006), tube([(s * .28, -.80, -.30), (s * .46, -1.05, -.62), (s * .30, -1.22, -.95), (s * .08, -1.18, -1.05)], .11, bo, .008), tube([(s * .14, -.88, -.42), (s * .20, -1.05, -.72), (s * .06, -1.1, -.9)], .06, fl, .01)))
    ball((0, -.80, .50), .085, lit, (.75, .6, 1.5)); [cyl((x, -.98 + abs(x) * .4, -.44 - (.05 if abs(x) < .1 else 0)), .022, .17, mat('to', (.75, .62, .55), .3), .002, (170, 0, 0), 8) for x in (-.18, -.11, -.04, .04, .11, .18)]; [tube([(math.sin(a) * .30, -.32 - .28 * math.cos(a), -.75 - .12 * k), (math.sin(a) * .36, -.30 - .32 * math.cos(a), -1.05 - .12 * k)], .035, fl) for k in range(5) for a in (-.9, -.3, .3, .9)]
    meta([(0, .25, -2.3, 1.15, .8, .55), (-1.2, .2, -2.3, .8, .7, .6), (1.2, .2, -2.3, .8, .7, .6)], bo, .05, .10, 4); mirror(lambda s: ([tube([(s * (.85 + .32 * k), .1, -1.95 - .06 * k), (s * (1.10 + .42 * k), .15, -1.35 - .12 * k), (s * (1.15 + .50 * k), .3, -.70 - .28 * k)], .15 - .015 * k, bo, .006) for k in range(4)], [ball((s * (.35 + .28 * k), -.68 + .08 * k, -2.15 - .10 * k), .05, lit, (1.6, .5, .6), 12) for k in range(4)])); ball((0, -.60, -2.15), .20, fl, (1, .5, 1.2))
@face((.60, .80, 1.0), .5, 1.3)
def agent():
    skin = mat('s', (.30, .20, .15), .6, sss=.2); meta([(0, .08, .05, .66, .74, .88), (0, -.22, -.45, .42, .48, .42), (0, -.70, -.10, .10, .16, .24)], skin); fe = mat('fe', (.055, .058, .068), .75, bump=.3, bscale=80); cyl((0, .05, .42), 1.22, .05, fe, 1.18, (8, -6, 0), bev=.02); m = meta([(0, .10, .80, .76, .80, .50), (0, .05, 1.10, .5, .62, .25), (0, .05, 1.42, .16, .7, .2, 1)], fe, .04); cyl((0, .06, .54), .80, .20, mat('rb', (.012, .012, .016), .4), .78, (8, -6, 0)); co = mat('co', (.10, .095, .085), .8, bump=.35, bscale=60, noise=.2); shoulders(co, 1.75)
    mirror(lambda s: (box((s * .46, -.86, -2.15), (.60, .08, 1.0), co, (16, s * -26, s * 14), .04), ball((s * .23, -.60, .10), .038, glow((.7, .9, 1), 1.6), (1.6, .5, .5), 12))); collar(co, .70, .98, -1.95, -.62, 38, .08, .05, None, .32); neck(mat('sc', (.35, .05, .05), .8, bump=.4), .5); ball((0, -.62, -1.55), .2, mat('ti', (.03, .03, .035), .5), (.8, .6, 1))
@face((.95, .90, .80), .9)
def trader():
    skin = mat('s', (.45, .26, .17), .5, sss=.35, noise=.15); wh = mat('wh', (.70, .72, .74), .3, .1, coat=.5); meta([(0, .16, .12, .92, .84, .98)], wh, .035); ball((0, -.24, .05), .76, mat('vi', (.95, .55, .12), .03, .85, coat=1), (1, .92, .86)); ring((0, -.62, .04), .64, .07, mat('dk', (.05, .05, .06), .5), (90, 0, 0), (1, .92, 1)); mirror(lambda s: (cyl((s * .90, .1, .05), .25, .18, mat('or', (.85, .30, .04), .4), rot=(0, 90, 0)), cyl((s * .55, -.72, -1.55), .09, .25, mat('mt', (.5, .5, .52), .3, 1), rot=(50, 0, 0)))); box((0, .0, 1.03), (.30, 1.0, .06), mat('or', (.85, .30, .04), .4), (-4, 0, 0), .02)
    shoulders(mat('su', (.62, .60, .54), .7, bump=.35, bscale=40, noise=.25), 1.8); neck(mat('nk', (.55, .53, .48), .7, bump=.4), .60, -2.3, -1.0); ring((0, .08, -1.12), .72, .12, mat('mt', (.5, .5, .52), .3, 1)); box((.62, -.92, -2.35), (.62, .10, .36), mat('or', (.85, .30, .04), .4), (18, 0, 12), .03); box((-.62, -.92, -2.3), (.5, .10, .5), mat('dk', (.05, .05, .06), .5), (18, 0, -12), .03); ball((-.62, -1.0, -2.2), .04, glow((.3, 1, .5), 8), seg=10)
# ------------------------------------------------ behind the rings
@face((1.0, .74, .36))
def pell():
    """Small, sandy, all ears, with a scarf against the dust and a broom."""
    sk = mat('s', (.62, .40, .23), .6, sss=.45, noise=.35, nscale=5, bump=.25, bscale=30, col2=(.74, .55, .36)); h = meta([(0, .05, .0, .80, .78, .70), (0, -.42, -.24, .46, .44, .34), (0, -.78, -.26, .20, .22, .17), (-.36, -.55, .12, .32, .24, .22), (.36, -.55, .12, .32, .24, .22), (0, .1, -.75, .42, .42, .5)], sk, .035, .012, 5)
    pk = mat('pk', (.86, .42, .30), .55, sss=.8, noise=.2)
    def ear(s):
        vs, fs = [], []; n, k = 14, 10
        for i in range(n + 1):
            t = i / n; w = .40 * math.sin(min(1, t * 1.05 + .10) * math.pi) ** .75; c = V((s * (.52 + .95 * t), .18 + .10 * t, .30 + .98 * t - .18 * t * t)); a = V((s * -.72, 0, .70)).normalized()
            for j in range(k + 1): u = (j / k - .5) * 2; vs.append(c + a * w * u + V((0, .20 * u * u * w * 2 - .10, 0)))
        fs = [(i * (k + 1) + j, i * (k + 1) + j + 1, (i + 1) * (k + 1) + j + 1, (i + 1) * (k + 1) + j) for i in range(n) for j in range(k)]
        for mm, dy, sc in ((sk, .05, 1), (pk, -.01, .84)):
            c = V((s * .98, .22, .72)); q = bpy.data.meshes.new('ear'); q.from_pydata([c + (v - c) * sc + V((0, dy, 0)) for v in vs], [], fs); q.update(); o = link(bpy.data.objects.new('ear', q), mm); b = o.modifiers.new('s', 'SOLIDIFY'); b.thickness = .035
        tube([V((s * .60, .02, .36)), V((s * .98, .0, .78)), V((s * 1.32, .08, 1.06))], .016, sk, .004); fur(o, mat('ef', (.93, .82, .62), .6), 900, .16, .006, .2, lambda p: abs(p.x) < 1.0 and p.y < .2, seed=3)
    keep = lambda p: not (p.y < -.2 and min((V((p.x - x, 0, p.z - .10)).length for x in (-.34, .34))) < .27) and p.y > -.93; fur(h, mat('fu', (.80, .56, .30), .55, noise=.35), 34000, lambda p: .075 + .05 * (p.y > 0), .006, .35, keep, seed=9, curl=.35); fur(h, mat('fw', (.96, .88, .72), .55), 9000, .10, .006, .5, lambda p: keep(p) and p.z < -.16 and p.y < -.1, seed=10, curl=.35)
    mirror(ear); mirror(lambda s: (eye((s * .34, -.66, .10), .225, (.95, .55, .08), pr=.80, pup=.34, look=(s * .04, -1, .04)), lids((s * .34, -.66, .10), .225, sk, .62, .66), tube([(s * .16, -.98, -.30), (s * .55, -1.05, -.28), (s * .90, -.95, -.20)], .006, mat('wh', (.95, .9, .8), .4), .001), tube([(s * .16, -.98, -.33), (s * .52, -1.05, -.38), (s * .84, -.96, -.40)], .006, mat('wh', (.95, .9, .8), .4), .001)))
    ball((0, -.985, -.20), .060, mat('no', (.10, .035, .03), .25, coat=1), (1.25, .8, .85)); tube([(-.17, -.92, -.40), (-.06, -.97, -.45), (.06, -.97, -.45), (.17, -.92, -.40)], .012, mat('mo', (.16, .05, .04), .6)); r = random.Random(6); [ball((s * r.uniform(.22, .52), -.86 + r.uniform(0, .10), -.16 + r.uniform(-.06, .06)), .012, mat('fr', (.40, .20, .10), .6), seg=8) for s in (-1, 1) for _ in range(6)]
    cl = mat('cl', (.88, .70, .34), .9, bump=.6, bscale=70, noise=.35, nscale=3); c2 = mat('c2', (.30, .16, .10), .9, bump=.6, bscale=70); [ring((0, .12, -1.02 - k * .17), .54 + .09 * k, .125, cl if k != 1 else c2, (6 + 3 * (-1) ** k, 4 * (-1) ** k, 0)) for k in range(4)]; shoulders(mat('ap', (.48, .42, .34), .85, bump=.5, bscale=60, noise=.35), 1.25, d=.7); tube([(.35, -.72, -1.55), (.52, -.92, -2.1), (.42, -.95, -2.8)], .16, cl, .22)
    wd = mat('wd', (.36, .20, .09), .6, noise=.5, nscale=8); cyl((-1.32, -.35, -.75), .055, 3.6, wd, rot=(6, 9, 0)); st = mat('st', (.78, .58, .24), .7, noise=.4); cones([(V((-1.04, -.53, 1.02)) + V((r.gauss(0, .07), r.gauss(0, .05), 0)), V((-1.04 + r.gauss(.08, .24), -.55 + r.gauss(0, .12), 1.95 + r.uniform(-.12, .10))), .016) for _ in range(420)], st, 4); [ring((-1.03, -.53, 1.08 + .11 * k), .15 + .02 * k, .025, c2, (6, 9, 0)) for k in range(2)]
    ball((0, -.86, -1.62), .13, mat('gl', (1, .86, .55), .03, trans=.9, emit=.25), (1, .6, 1.2)); ring((0, -.84, -1.62), .14, .018, mat('br', (.85, .60, .28), .25, 1), (86, 0, 0), (1, 1.2, 1))
@face((1.0, .88, .56), .85)
def ishari():
    """A face like porcelain, mended with gold, lit from the inside. Above it burn the lamps."""
    po = mat('po', (.90, .87, .80), .18, sss=.6, coat=1, noise=.10, nscale=3, emit=.05); go = mat('go', (.95, .68, .26), .18, 1); lit = glow((1, .80, .42), 12); dk = mat('dk', (.012, .010, .014), .35)
    h = meta([(0, .05, .38, .60, .66, .84), (0, -.26, -.18, .38, .44, .50), (0, -.64, .12, .085, .11, .36), (0, -.62, -.10, .11, .11, .10), (-.27, -.62, .36, .22, .16, .12, 1), (.27, -.62, .36, .22, .16, .12, 1), (0, -.55, -.38, .13, .10, .045), (0, -.55, -.62, .15, .14, .12), (0, .1, -1.1, .27, .28, 1.0)], po, .028)
    mirror(lambda s: (ball((s * .245, -.50, .33), .150, po, (1.15, .75, .62)), tube([(s * .10, -.605, .315), (s * .24, -.645, .285), (s * .40, -.555, .325)], .013, lit, .008), tube([(s * .09, -.63, .56), (s * .26, -.61, .63), (s * .44, -.46, .57)], .013, go, .006), [tube([(s * (.18 + .07 * k), -.64 + .03 * k, .27), (s * (.19 + .08 * k), -.61 + .04 * k, .06 - .05 * k), (s * (.17 + .09 * k), -.56 + .05 * k, -.18 - .06 * k)], .008, go, .003) for k in range(3)]))
    tube([(.02, -.60, 1.0), (.10, -.66, .82), (.04, -.68, .62), (.12, -.64, .48)], .012, go); tube([(.10, -.66, .82), (.26, -.56, .86), (.38, -.42, .98)], .008, go); tube([(-.30, -.52, -.10), (-.38, -.42, -.28), (-.33, -.36, -.45)], .010, go); ball((0, -.655, .80), .045, lit, (1, .6, 1.5)); tube([(-.075, -.632, -.385), (0, -.652, -.40), (.075, -.632, -.385)], .007, go)
    r = random.Random(2) # a crown of thin stems, each with a flame
    for k in range(13):
        a = -78 + 13 * k; d = V((math.sin(math.radians(a)), .10, math.cos(math.radians(a)))); p = V((0, .20, .45)) + d * .72; q = V((0, .28, .45)) + d * (1.38 + .10 * math.cos(math.radians(a * 2)) + .10 * (k % 2)); tube([p, p + d * .3 + V((0, .1, 0)), q], .018, go, .010); cyl(q, .045, .05, go, .07, bev=0); ball(q + V((0, 0, .11)), .058, lit, (.8, .8, 1.7), 16)
    ring((0, .20, .45), .80, .035, go, (86, 0, 0)); ring((0, .24, .45), .88, .014, go, (86, 0, 0)); ve = mat('ve', (.86, .80, .66), .5, sss=.3, bump=.12, bscale=50, noise=.2)
    collar(ve, .40, 1.25, -1.35, .10, 62, .28, -.3, go); [ring((0, .10, -1.02 - .11 * k), .31 + .035 * k * k * .5, .026, go, (6, 0, 0)) for k in range(4)]; meta([(0, .15, -2.3, 1.05, .62, .5), (-.95, .15, -2.5, .62, .52, .46), (.95, .15, -2.5, .62, .52, .46)], ve, .05); [tube([(x * .55, -.30, -1.72), (x, -.62, -2.2), (x * 1.15, -.66, -3)], .022, go) for x in (-.75, -.38, .38, .75)]; ball((0, -.56, -1.95), .13, lit, (.8, .6, 1.5)); ring((0, -.55, -1.95), .20, .022, go, (86, 0, 0), (1, 1.4, 1))
@face((.72, .50, .95), .95)
def corvane():
    """A raven with good manners, small glasses and a very expensive coat."""
    fe = [mat('f%d' % k, c, .28, coat=.7, noise=.3) for k, c in enumerate(((.022, .020, .034), (.045, .030, .085), (.018, .040, .070), (.070, .035, .090)))]; bk = mat('b', (.075, .070, .078), .26, coat=.8, noise=.4, nscale=5, col2=(.16, .13, .11)); go = mat('go', (.92, .66, .24), .2, 1); h = meta([(0, .10, .22, .72, .78, .74), (0, -.42, .08, .40, .42, .36), (0, .15, -.70, .50, .50, .8)], fe[0]); r = random.Random(5)
    tube([(0, -.52, .16), (0, -.98, .20), (0, -1.45, .06), (0, -1.78, -.26)], .235, bk, .015); tube([(0, -.52, -.06), (0, -.92, -.06), (0, -1.30, -.16), (0, -1.52, -.30)], .165, bk, .015); mirror(lambda s: (tube([(s * .10, -.82, .30), (s * .12, -.98, .30)], .022, mat('dk', (.01, .01, .012), .5)), eye((s * .40, -.44, .36), .165, (.62, .72, .95), white=(.05, .05, .07), pr=.80, pup=.36, look=(s * .30, -1, 0)), lids((s * .40, -.44, .36), .165, fe[0], .48, .60)))
    mirror(lambda s: (ring((s * .43, -.66, .36), .225, .020, go, (82, 0, s * 22)), cyl((s * .43, -.66, .36), .215, .012, mat('gl', (.92, .95, 1), .02, trans=1), rot=(82, 0, s * 22), bev=0), tube([(s * .62, -.58, .38), (s * .80, -.2, .42), (s * .82, .2, .40)], .014, go))); tube([(-.22, -.76, .39), (0, -.86, .47), (.22, -.76, .39)], .017, go)
    def feather(p, d, L, w, m):
        d = V(d).normalized(); side = d.cross(V((0, 1, 0))); side = V((1, 0, 0)) if side.length < .1 else side.normalized(); n = 8; vs, fs = [], []
        for i in range(n + 1): t = i / n; c = p + d * L * t + V((0, .20 * L * t * t, -.10 * L * t * t)); ww = w * math.sin(min(1, t * 1.10 + .10) * math.pi) ** .7 if t < 1 else 0; vs += [c - side * ww + V((0, .06 * ww, 0)), c + V((0, -.02, 0)), c + side * ww + V((0, .06 * ww, 0))]
        for i in range(n): k = i * 3; fs += [(k, k + 1, k + 4, k + 3), (k + 1, k + 2, k + 5, k + 4)]
        q = bpy.data.meshes.new('f'); q.from_pydata(vs, [], fs); q.update(); link(bpy.data.objects.new('f', q), m)
    for k in range(17): a = math.radians(-64 + 8 * k); feather(V((math.sin(a) * .45, .14, .62 + math.cos(a) * .22)), (math.sin(a) * .8, .75, math.cos(a)), r.uniform(.42, .66), .085, fe[k % 4])
    for k in range(420): a, b = r.uniform(-165, 165), r.uniform(-1.5, .25); q = .50 + max(0, -b - .3) * .32; feather(V((math.sin(math.radians(a)) * q, .13 - math.cos(math.radians(a)) * q * 1.02, b)), (math.sin(math.radians(a)) * .45, -math.cos(math.radians(a)) * .45, -1), .34, .085, fe[r.choice((0, 0, 0, 1, 2, 3))])
    for k in range(1500): # small ones that lie flat on the head
        d = sph(r.uniform(-180, 180), r.uniform(-50, 88)); c = V((0, .10, .22)); p = c + V((d.x * .80, d.y * .87, d.z * .83))
        if p.y < -.30 and (abs(p.x) < .27 and p.z < .42 or min(V((p.x - x, 0, p.z - .36)).length for x in (-.42, .42)) < .22): continue
        feather(p - d * .02, d * .16 + V((d.x * .3, .85, -.55 - .3 * d.z)), .24, .062, fe[r.choice((0, 0, 1, 2, 3))])
    co = mat('co', (.17, .055, .24), .45, bump=.25, bscale=70, noise=.35, nscale=3); shoulders(co, 1.7); collar(co, .62, 1.18, -1.75, -.62, 44, .16, -.12, go, .30); ja = mat('ja', (.86, .82, .74), .6, bump=.3, bscale=60); [tube([(x + .10 * math.sin(k * 2.1 + x * 9), -.86 - .05 * k - .05 * math.cos(x * 40), -1.56 - .115 * k + .03 * math.sin(x * 40)) for x in [(-.30 + .60 * i / 24) for i in range(25)]], .055, ja) for k in range(9)]
    [ball((math.sin(a) * 1.02, -.02 - math.cos(a) * 1.0, -2.02 - .42 * math.cos(a)), .075, go, (1, .6, 1), 16) for a in [(-1.25 + 2.5 * i / 12) for i in range(13)]]; ball((0, -1.10, -2.52), .17, mat('am', (1, .45, .05), .08, trans=.5, emit=.5, coat=1), (1, .6, 1.2)); ring((0, -1.08, -2.52), .19, .028, go, (86, 0, 0), (1, 1.2, 1)); mirror(lambda s: [ball((s * 1.45, -.30 + .2 * k, -1.92), .07, go, seg=14) for k in range(3)])
@face((.50, .98, .42), .9)
def rootmind():
    """No head, really: roots that agreed to look like one for a moment."""
    ba = mat('ba', (.22, .135, .075), .8, noise=.5, nscale=5, bump=.9, bscale=11, col2=(.10, .065, .038)); b2 = mat('b2', (.36, .25, .14), .75, noise=.5, nscale=6, bump=.7, bscale=14, col2=(.20, .125, .07)); lit = glow((.62, 1, .35), 9); am = mat('am', (1, .48, .06), .06, trans=.6, emit=.8, coat=1); r = random.Random(17)
    def env(t): return .20 + .80 * math.sin(max(0, min(1, t)) * math.pi) ** .8 # how wide the knot is, bottom to top
    for k in range(64):
        a0 = r.uniform(0, TAU); tw = r.choice((-1, 1)) * r.uniform(.6, 2.6); R = r.uniform(.66, .98); z0, z1 = -1.55, 1.25 + r.uniform(-.2, .3); pts = []
        for i in range(12):
            t = i / 11; a = a0 + tw * t; rr = R * env(t * .92 + .05) * .92; p = V((math.sin(a) * rr, .10 - math.cos(a) * rr * .95, z0 + (z1 - z0) * t))
            for ex in (-.31, .31): # they bend around the eyes and the mouth
                q = V((p.x - ex, 0, p.z - .22)); d = q.length
                if p.y < .1 and d < .36: p += (q.normalized() if d > .01 else V((1, 0, 0))) * (.36 - d)
            q = V((p.x * .55, 0, p.z + .48))
            if p.y < 0 and q.length < .20: p.z += (.20 - q.length) * (1 if p.z > -.48 else -1)
            pts.append(p)
        w = r.uniform(.045, .125); tube(pts, w, r.choice((ba, ba, b2)), w * r.uniform(.35, .8))
    meta([(0, .15, -.1, .62, .58, .95)], mat('dk', (.012, .010, .006), .9), .06); mirror(lambda s: (ball((s * .31, -.74, .22), .155, lit, (1, .7, 1)), ball((s * .31, -.84, .22), .062, mat('pu', (.03, .10, .01), .3), (1, .6, 1.3)))); tube([(-.24, -.66, -.44), (-.08, -.74, -.51), (.08, -.74, -.51), (.24, -.66, -.44)], .022, lit)
    for k in range(26): # tips that feel around
        a = r.uniform(-1.5, 1.5); p = V((math.sin(a) * .55, .15, .95)); d = V((math.sin(a) * r.uniform(.5, 1.1), r.uniform(-.4, .3), r.uniform(.3, 1))).normalized(); L = r.uniform(.5, 1.05); q = [p, p + d * L * .4, p + d * L * .75 + V((r.uniform(-.15, .15), r.uniform(-.1, .1), .1)), p + d * L + V((r.uniform(-.25, .25), -.1, r.uniform(-.2, .15)))]; tube(q, .055, r.choice((ba, b2)), .010)
        if k % 3 == 0: ball(q[-1], .045, lit, seg=12)
    pe = [mat('pe%d' % k, c, .4, sss=.6) for k, c in enumerate(((.80, .66, .95), (.90, .22, .50), (.95, .55, .10)))]
    for k in range(15):
        a, z = r.uniform(-1.25, 1.25), r.choice((r.uniform(.62, 1.15), r.uniform(-1.45, -.75))); rr = 1.0 * env((z + 1.55) / 2.85 * .92 + .05); c = V((math.sin(a) * rr, .08 - math.cos(a) * rr, z)); n = V((math.sin(a), -math.cos(a), .25)).normalized(); u = n.orthogonal().normalized(); w = n.cross(u); m = pe[k % 3]; s = r.uniform(.07, .12)
        [tube([c + n * .02, c + (u * math.cos(TAU * i / 5) + w * math.sin(TAU * i / 5)) * s * .9 + n * .07, c + (u * math.cos(TAU * i / 5) + w * math.sin(TAU * i / 5)) * s * 1.9 + n * .03], s * .30, m, s * .44).scale.__setitem__(slice(None), (1, 1, 1)) for i in range(5)]; ball(c + n * .06, s * .45, mat('ce', (1, .75, .1), .5, emit=.4), seg=10)
    [ball((x, -.86 + abs(x) * .3, z), q, am, (.8, .7, 1.4), 20) for x, z, q in ((.52, -.55, .075), (-.60, -.20, .06), (.12, .78, .07), (-.30, -1.02, .085))]; s = meta([(0, .2, -2.4, 1.35, .85, .6), (-1.2, .2, -2.5, .8, .7, .55), (1.2, .2, -2.5, .8, .7, .55)], ba, .05, .16, 3); fur(s, mat('mo', (.20, .46, .07), .8, noise=.4), 26000, .11, .013, .2, seed=6)
    for k in range(16): x = r.uniform(-1.8, 1.8); tube([(x * .35, .05, -1.35), (x * .7, -.35, -1.75 - abs(x) * .1), (x * 1.05, -.62, -2.35 - abs(x) * .12), (x * 1.15, -.60, -3)], r.uniform(.07, .15), r.choice((ba, b2)), .12)
# ------------------------------------------------ the picture
# ------------------------------------------------ the stage
def shoot(name, size, samples):
    f, col, li, bgk = FACES[name]; bpy.ops.wm.read_factory_settings(use_empty=True); sc = bpy.context.scene; f(); c = V(col); grey = sum(col) / 3
    def area(p, e, s, cl, at=(0, 0, -.2)): bpy.ops.object.light_add(type='AREA', location=p); o = bpy.context.object; o.data.energy = e * li; o.data.size = s; o.data.color = cl; o.rotation_euler = (V(at) - V(p)).to_track_quat('-Z', 'Y').to_euler()
    area((-3.6, -3.6, 2.8), 330, 1.3, (1, .95, .88)); area((3.6, 2.2, 2.4), 760, 1.2, tuple(min(1, x * .85 + .15) for x in col)); area((-3.6, 2.6, 1.2), 380, 1.2, tuple(min(1, x * .7 + .15) for x in col)); area((2.4, -4.5, -1.5), 34, 3, tuple(min(1, x * .4 + .45) for x in col))
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (.35, .40, .5, 1); w.node_tree.nodes['Background'].inputs[1].default_value = .05
    # a wall far behind: a soft light in the colour of the people, with some cloud in it
    m = bpy.data.materials.new('wall'); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); L = nt.links.new; o = nt.nodes.new('ShaderNodeOutputMaterial'); e = nt.nodes.new('ShaderNodeEmission'); tc = nt.nodes.new('ShaderNodeTexCoord'); g = nt.nodes.new('ShaderNodeTexGradient'); g.gradient_type = 'SPHERICAL'; mp = nt.nodes.new('ShaderNodeMapping'); mp.inputs['Scale'].default_value = (.105, .115, .1); mp.inputs['Location'].default_value = (0, -.02, 0); L(tc.outputs['Object'], mp.inputs['Vector']); L(mp.outputs['Vector'], g.inputs['Vector']); n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = .32; n.inputs['Detail'].default_value = 7; L(tc.outputs['Object'], n.inputs['Vector']); mu = nt.nodes.new('ShaderNodeMath'); mu.operation = 'MULTIPLY'; L(g.outputs['Fac'], mu.inputs[0]); L(n.outputs['Fac'], mu.inputs[1]); r = nt.nodes.new('ShaderNodeValToRGB'); dk = tuple(x * .004 + .0015 for x in col); r.color_ramp.elements[0].color = (*dk, 1); r.color_ramp.elements[1].color = (*(x * .15 * bgk for x in col), 1); r.color_ramp.elements[1].position = .52; L(mu.outputs[0], r.inputs['Fac']); L(r.outputs['Color'], e.inputs['Color']); L(e.outputs[0], o.inputs[0])
    bpy.ops.mesh.primitive_plane_add(size=40, location=(0, 9, 0), rotation=(math.radians(90), 0, 0)); bpy.context.object.data.materials.append(m); bpy.context.object.visible_diffuse = bpy.context.object.visible_glossy = False
    cd = bpy.data.cameras.new('c'); cam = bpy.data.objects.new('c', cd); sc.collection.objects.link(cam); sc.camera = cam; cam.location = (.9, -10.2, .15); cd.lens = 82; cd.sensor_width = 36; cam.rotation_euler = (V((0, 0, -.32)) - cam.location).to_track_quat('-Z', 'Y').to_euler(); cd.dof.use_dof = True; cd.dof.focus_distance = 9.45; cd.dof.aperture_fstop = .9
    sc.render.engine = 'CYCLES'; p = bpy.context.preferences.addons['cycles'].preferences
    for t in ('OPTIX', 'CUDA'):
        try: p.compute_device_type = t; p.get_devices(); [setattr(d, 'use', True) for d in p.devices]; sc.cycles.device = 'GPU'; break
        except Exception: pass
    sc.cycles.samples = samples; sc.cycles.use_denoising = True; sc.cycles.max_bounces = 8; sc.render.resolution_x = sc.render.resolution_y = size; sc.view_settings.view_transform = 'AgX'; sc.view_settings.look = 'AgX - High Contrast'; sc.view_settings.exposure = .35; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGB'; sc.render.filepath = f'{OUT}/face_{name}.png'; bpy.ops.render.render(write_still=True)
a = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []; small = '--small' in a; names = [x for x in a if not x.startswith('-')] or [x for x in FACES if x not in ('lumen', 'drovane', 'ishari', 'kithrik', 'nommari')]  # those five have a picture by the owner
for n in names:
    try: shoot(n, 256 if small else 512, 40 if small else 160); print('FACE', n)
    except Exception as e: import traceback; traceback.print_exc(); print('FAILED', n, e)
