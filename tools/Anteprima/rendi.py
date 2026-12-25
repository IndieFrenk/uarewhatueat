# Stessa geometria di VillageFigure (Form, giunti, posa a riposo), disegnata con Blender.
import bpy, json, math, sys, os
from mathutils import Matrix, Vector

src, out = sys.argv[sys.argv.index('--') + 1:][:2]
dati = {d['id']: d for d in json.load(open(src))}
NOMI = dict(protagonista='Tu', figlia='Giulia', anna='Anna', parroco='Don Mario', barista='Tonino', macellaio='Rocco',
            fioraia='Assunta', oste='Peppe', vecchia='Caterina', vittorio='Vittorio', lucia='Lucia', salvatore='Salvatore',
            concetta='Concetta', mimmo='Mimmo', rosa='Rosa', predicatore0='Elia', predicatore1='Nives',
            agente1='Agente 1', agente2='Agente 2', bimbo0='Toto', bimbo1='Mariella', bimbo2='Rocchino', bimbo3='Saverio', bimbo4='Nina')

def lin(c): return c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4
materiali = {}
def mat(rgb):
    if rgb not in materiali:
        m = bpy.data.materials.new(str(rgb))
        m.diffuse_color = [lin((rgb >> s & 255) / 255) for s in (16, 8, 0)] + [1]
        m.roughness = .9
        materiali[rgb] = m
    return materiali[rgb]

forme = {}
def forma(taper, n):
    if (taper, n) not in forme:
        v, f = [], []
        for level, y in enumerate((-.5, -.34, .34, .5)):
            r = (.34 if level in (0, 3) else .5) * (1 + y * taper * .01)
            for i in range(n):
                a = i * 2 * math.pi / n
                v.append((math.sin(a) * r, y, math.cos(a) * r))
        for level in range(4):
            for i in range(n):
                j, k = level * n + i, level * n + (i + 1) % n
                if level < 3: f += [(j, k, j + n), (k, k + n, j + n)]
                if 0 < i < n - 1 and level == 0: f.append((0, k, j))
                if 0 < i < n - 1 and level == 3: f.append((3 * n, j, k))
        forme[(taper, n)] = (v, f)
    return forme[(taper, n)]

def T(x, y, z): return Matrix.Translation((x, y, z))
def S(x, y, z): return Matrix.Diagonal((x, y, z, 1))
def R(rx, ry, rz):  # ordine di Unity: z, x, y
    r = math.radians
    return Matrix.Rotation(r(ry), 4, 'Y') @ Matrix.Rotation(r(rx), 4, 'X') @ Matrix.Rotation(r(rz), 4, 'Z')

def pezzo(M, rgb, taper, n, origine, giro):
    v, f = forma(taper, n)
    punti = []
    for p in v:
        q = giro @ (M @ Vector(p))
        punti.append((q.x + origine, -q.z, q.y))  # Unity (x su y, z avanti) -> Blender (z su, fronte -y)
    me = bpy.data.meshes.new('p'); me.from_pydata(punti, [], f)
    me.materials.append(mat(rgb))
    for poly in me.polygons: poly.use_smooth = True
    me.set_sharp_from_angle(angle=math.radians(40))
    bpy.context.scene.collection.objects.link(bpy.data.objects.new('p', me))

def figura(d, x, yaw=0):
    g, giri = {}, R(0, yaw, 0)
    radice = S(d['Statura'], d['Statura'], d['Statura'])
    dietro = d['ManiDietro']
    g['busto'] = radice @ T(0, d['busto'], 0) @ R(d['Curva'], 0, 0)
    bimbo = 1.13 if d['bambino'] else 1
    g['testa'] = g['busto'] @ T(0, .58 + d['Collo'], .012 + .0022 * d['Avanti']) @ R(2 - .75 * d['Curva'], 0, 0) @ S(d['Larga'] * bimbo, d['Lunga'] * bimbo, bimbo)
    for i in (0, 1):
        s = i * 2 - 1
        g['occhio%d' % i] = g['testa'] @ T(s * d['Occhi'], .14, .116)
        a = 24 if dietro else -14 if (d['id'] == 'vecchia' and i == 1) else -5
        g['braccio%d' % i] = g['busto'] @ T(s * d['spalla'], .45, 0) @ R(a, 0, s * (-9 if dietro else d['Braccia']))
        g['gomito%d' % i] = g['braccio%d' % i] @ T(0, -.27, 0) @ R(-4 if dietro else -6, 0, 0)
        g['anca%d' % i] = radice @ T(s * d['anca'], d['bacino'], 0) @ R(0, s * d['Apertura'], 0)
        g['ginocchio%d' % i] = g['anca%d' % i] @ T(0, -.415 * d['Gambe'], 0)
    for p in d['pezzi']:
        giunto, nome, rgb, px, py, pz, w, h, dp, t, rx, ry, rz, n = p
        M = g[giunto] @ T(px, py, pz) @ R(rx, ry, rz) @ S(w, h, dp)
        pezzo(M, rgb, t, n, x, giri)
        if nome == 'Iride':
            pezzo(M @ T(.15, .18, .5) @ S(.19, .17, .11), 0xe5d5ba, 0, 5, x, giri)
    # il segno in fronte
    for k in (-1, 0, 1):
        pezzo(g['testa'] @ T(k * .036, .192, .121) @ S(.024, .036, .003), 0x410d11, 0, 5, x, giri)
    if d['id'] == 'vecchia':
        b = radice @ T(d['spalla'] + .075, 0, .2)
        pezzo(b @ T(0, .37, 0) @ S(.032, .74, .032), 0x5a3d22, 0, 7, x, giri)
        pezzo(b @ T(0, .745, -.03) @ S(.04, .038, .1), 0x5a3d22, 0, 7, x, giri)

def testo(s, x, z, dim):
    c = bpy.data.curves.new('t', 'FONT'); c.body = s; c.size = dim; c.align_x = 'CENTER'
    c.materials.append(mat(0x241c18))
    o = bpy.data.objects.new('t', c); o.location = (x, -.4, z); o.rotation_euler = (math.pi / 2, 0, 0)
    bpy.context.scene.collection.objects.link(o)

def scena(nome, righe, passo, alto, basso, px, nero=False, yaw=0, soloTesta=False):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    materiali.clear()
    largo = max(len(r) for r in righe) * passo
    hr = alto - basso
    for k, riga in enumerate(righe):
        for i, ident in enumerate(riga):
            d = dati[ident]
            x = (i + .5) * passo - largo / 2
            dz = -k * hr
            prima = set(bpy.context.scene.collection.objects)
            figura(d, x, yaw)
            nuovi = set(bpy.context.scene.collection.objects) - prima
            if soloTesta:  # primo piano: porta la testa al centro della casella
                testa = d['Statura'] * (d['busto'] + .72 + d['Collo'])
                if d['bambino']: testa += .02
                for o in nuovi:
                    o.location.z = dz - testa
                    z = [o.location.z + v.co.z for v in o.data.vertices]
                    if min(z) < dz - .34: bpy.data.objects.remove(o)
            else:
                for o in nuovi: o.location.z = dz
            testo(NOMI[ident], x, dz + basso + hr * .035, passo * .11)
    s = bpy.context.scene
    cam = bpy.data.cameras.new('c'); cam.type = 'ORTHO'
    tot = hr * len(righe)
    cam.ortho_scale = max(largo, tot)
    o = bpy.data.objects.new('c', cam); s.collection.objects.link(o); s.camera = o
    o.location = (0, -10, alto - tot / 2); o.rotation_euler = (math.pi / 2, 0, 0)
    s.render.engine = 'BLENDER_WORKBENCH'
    s.render.resolution_x, s.render.resolution_y = px, int(px * tot / largo)
    sh = s.display.shading
    sh.light = 'FLAT' if nero else 'STUDIO'
    sh.color_type = 'MATERIAL'
    if nero:
        for m in materiali.values(): m.diffuse_color = (0, 0, 0, 1)
    s.world = bpy.data.worlds.new('w'); s.world.color = (.5, .46, .4) if not nero else (.8, .8, .8)
    sh.background_type = 'WORLD'
    sh.show_cavity = not nero
    s.view_settings.view_transform = 'Standard'
    s.render.filepath = os.path.join(out, nome)
    bpy.ops.render.render(write_still=True)

adulti = ['protagonista', 'anna', 'parroco', 'barista', 'macellaio', 'fioraia', 'oste', 'vecchia', 'vittorio', 'lucia']
altri = ['salvatore', 'concetta', 'mimmo', 'rosa', 'predicatore0', 'predicatore1', 'agente1', 'agente2']
bimbi = ['figlia', 'bimbo0', 'bimbo1', 'bimbo2', 'bimbo3', 'bimbo4']
file = [adulti, altri + bimbi[:2], bimbi[2:]]
scena('tutti.png', file, .72, 1.95, -.2, 2000)
scena('tutti_tre_quarti.png', file, .72, 1.95, -.2, 2000, yaw=-40)
scena('sagome.png', file, .72, 1.95, -.2, 1600, nero=True)
tutti = adulti + altri + bimbi
volti = [tutti[i:i + 6] for i in range(0, len(tutti), 6)]
scena('volti.png', volti, .5, .27, -.36, 1800, soloTesta=True)
scena('volti_tre_quarti.png', volti, .5, .27, -.36, 1800, yaw=-35, soloTesta=True)
