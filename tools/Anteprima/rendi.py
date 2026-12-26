# Disegna con Blender le figure già messe in posa da tools/Anteprima:
#   dotnet run --project tools/Anteprima -- figure.json
#   blender -b --python tools/Anteprima/rendi.py -- figure.json cartella
import bpy, json, math, sys, os
from mathutils import Matrix, Vector

src, out = sys.argv[sys.argv.index('--') + 1:][:2]
scene = json.load(open(src))

def lin(c): return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
materiali = {}
def mat(rgb):
    if rgb not in materiali:
        m = bpy.data.materials.new(str(rgb))
        m.diffuse_color = [lin((rgb >> s & 255) / 255) for s in (16, 8, 0)] + [1]
        m.roughness = .9
        materiali[rgb] = m
    return materiali[rgb]

def figura(f, x, z, yaw):
    giro = Matrix.Rotation(math.radians(yaw), 3, 'Y')
    for m in f['mesh']:
        v, t = m['v'], m['t']
        punti = []
        for i in range(0, len(v), 3):
            q = giro @ Vector(v[i:i + 3])
            punti.append((q.x + x, -q.z, q.y + z))  # Unity (y su, z avanti) -> Blender (z su, fronte -y)
        me = bpy.data.meshes.new('p')
        me.from_pydata(punti, [], [t[i:i + 3] for i in range(0, len(t), 3)])
        me.materials.append(mat(m['c']))
        for poly in me.polygons: poly.use_smooth = True
        if m['n']:  # le normali del gioco, continue anche dove cambia il colore
            n = m['n']
            q = [giro @ Vector(n[i:i + 3]) for i in range(0, len(n), 3)]
            me.normals_split_custom_set_from_vertices([(w.x, -w.z, w.y) for w in q])
        bpy.context.scene.collection.objects.link(bpy.data.objects.new('p', me))

def scritta(s, x, z, dim):
    c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.size = dim; c.align_x = 'CENTER'
    c.materials.append(mat(0x241c18))
    o = bpy.data.objects.new('t', c); o.location = (x, -.9, z); o.rotation_euler = (math.pi / 2, 0, 0)
    bpy.context.scene.collection.objects.link(o)

def scena(nome, righe, passo, alto, basso, px, yaw=0, soloTesta=False):
    if solo not in nome: return
    bpy.ops.wm.read_factory_settings(use_empty=True)
    materiali.clear()
    largo = max(len(r) for r in righe) * passo
    hr = alto - basso
    for k, riga in enumerate(righe):
        for i, f in enumerate(riga):
            x = (i + .5) * passo - largo / 2
            dz = -k * hr
            figura(f, x, dz - (f['testa'] if soloTesta else 0), yaw)
            scritta(f['id'], x, dz + basso + hr * .015, passo * .09)
    s = bpy.context.scene
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'
    tot = hr * len(righe)
    cam.ortho_scale = max(largo, tot)
    o = bpy.data.objects.new('c', cam); s.collection.objects.link(o); s.camera = o
    o.location = (0, -10, alto - tot / 2); o.rotation_euler = (math.pi / 2, 0, 0)
    s.render.engine = 'BLENDER_WORKBENCH'
    s.render.resolution_x, s.render.resolution_y = (px, int(px * tot / largo)) if largo >= tot else (int(px * largo / tot), px)
    sh = s.display.shading
    sh.light = 'STUDIO'
    sh.color_type = 'MATERIAL'
    sh.show_backface_culling = True  # come in Unity: una faccia girata male si vede
    s.world = bpy.data.worlds.new('w'); s.world.color = (.5, .46, .4)
    sh.background_type = 'WORLD'
    sh.show_cavity = True
    s.view_settings.view_transform = 'Standard'
    s.render.filepath = os.path.join(out, nome)
    bpy.ops.render.render(write_still=True)

pose = scene['pose']
solo = sys.argv[-1] if sys.argv[-1] != out else ''  # terzo argomento facoltativo: solo le tavole con questo nome
scena('pose_fronte.png', pose, .8, 1.9, -.12, 2000)
scena('pose_tre_quarti.png', pose, .8, 1.9, -.12, 2000, yaw=-45)
scena('pose_lato.png', pose, .9, 1.9, -.12, 2000, yaw=-90)
scena('pose_dietro.png', pose, .8, 1.9, -.12, 2000, yaw=160)
scena('gesti.png', scene['gesti'], .85, 2.0, -.12, 2000, yaw=-30)
scena('tutti.png', scene['tutti'], .72, 1.95, -.18, 2000, yaw=-20)
for i, tavola in enumerate(scene['volti']):
    scena(f'volti_{i + 1}.png', tavola, .36, .21, -.2, 2000, soloTesta=True)
    scena(f'volti_tre_quarti_{i + 1}.png', tavola, .36, .21, -.2, 2000, yaw=-35, soloTesta=True)
chi = {r[0]['id']: r for tavola in scene['volti'] for r in tavola}
scena('primi_piani.png', [[chi[i][0] for i in ('protagonista', 'anna', 'figlia', 'oste')], [chi[i][2] for i in ('concetta', 'anna', 'figlia', 'macellaio')]], .36, .21, -.17, 2000, yaw=-22, soloTesta=True)
