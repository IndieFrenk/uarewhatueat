"""Contact sheet con texture (Eevee, sole + cielo) dei modelli obj v5, per confronto con le foto.

Per ogni .obj: <out>/<modello>.png, 2x2 viste da 400 px: in alto frontale e 3/4, in basso laterale e dall'alto
(facciata verso il basso nell'immagine). Con --insieme anche <out>/insieme_<cartella>_<n>.png: i modelli di una
cartella messi in fila a scaffale e visti dall'alto in prospettiva (colpo d'occhio, non e' la posizione reale).
Le normali sono quelle scritte nell'obj (vn): si vede lo shading che vedra' Unity. I modelli _l1 (LOD) sono saltati
senza --lod; IN_LAVORAZIONE (blender_rifinitura.py) e' saltato senza --tutto.

Uso:
  "C:\\Program Files\\Blender Foundation\\Blender 5.1\\blender.exe" -b --factory-startup \\
      --python design/modelli-3d/strumenti/blender_render.py -- design/modelli-3d/obj_v5/nuova [--insieme] \\
      [--out design/paese_canolo_nuova/confronto/blender] [--solo PAT..] [--escludi PAT..] [--lod] [--tutto]
"""
import argparse
import fnmatch
import math
import os
import re
import sys

import bpy
import numpy as np
from mathutils import Vector

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import blender_rifinitura as R  # noqa: E402

LATO = 400


def pulisci():
    for o in list(bpy.data.objects):
        bpy.data.objects.remove(o)
    for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images, bpy.data.cameras, bpy.data.lights):
        for x in list(coll):
            coll.remove(x)


def scena():
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.eevee.taa_render_samples = 24
    sc.render.resolution_x = sc.render.resolution_y = LATO
    sc.render.film_transparent = False
    sc.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('cielo')
    w.use_nodes = True
    nt = w.node_tree
    nt.nodes.clear()
    bg, out = nt.nodes.new('ShaderNodeBackground'), nt.nodes.new('ShaderNodeOutputWorld')
    bg.inputs[0].default_value = (0.62, 0.74, 0.88, 1)   # cielo a tinta unita: sfondo e luce ambiente azzurrina
    bg.inputs[1].default_value = 0.6
    nt.links.new(bg.outputs[0], out.inputs[0])
    sc.world = w
    sole = bpy.data.objects.new('sole', bpy.data.lights.new('sole', 'SUN'))
    sole.data.energy, sole.data.angle = 1.9, math.radians(1.5)
    # luce da sinistra-alto-dietro rispetto alla facciata (+Y): direzione coerente col sole del cielo
    sole.rotation_euler = (math.radians(52), 0, math.radians(-35))
    sc.collection.objects.link(sole)
    return sc


def suolo(raggio):
    me = bpy.data.meshes.new('suolo')
    me.from_pydata([(-raggio, -raggio, 0), (raggio, -raggio, 0), (raggio, raggio, 0), (-raggio, raggio, 0)], [], [(0, 1, 2, 3)])
    ob = bpy.data.objects.new('suolo', me)
    m = bpy.data.materials.new('suolo')
    m.diffuse_color = (0.33, 0.36, 0.28, 1)
    m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.33, 0.36, 0.28, 1)
    m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = 1
    me.materials.append(m)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def tinta(objs, path):
    """Unity moltiplica map_Kd per Kd (_Color): Blender importa la sola texture. Ripristina la moltiplicazione."""
    kd, cur = {}, None
    for r in open(os.path.splitext(path)[0] + '.mtl', encoding='utf-8'):
        if r.startswith('newmtl'):
            cur = r.split()[1]
        elif r.startswith('Kd ') and cur:
            kd[cur] = [float(x) for x in r.split()[1:4]]
    for m in {s.material for o in objs for s in o.material_slots if s.material}:
        nm = re.sub(r'\.\d{3}$', '', m.name)    # negli insiemi Blender rinomina i materiali gia' presenti (.001)
        if nm not in kd or not m.node_tree:
            continue
        nt = m.node_tree
        pr = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if pr is None or not pr.inputs['Base Color'].links:
            continue
        lk = pr.inputs['Base Color'].links[0]
        mul = nt.nodes.new('ShaderNodeMix')
        mul.data_type, mul.blend_type = 'RGBA', 'MULTIPLY'
        mul.inputs[0].default_value = 1
        mul.inputs[7].default_value = (*kd[nm], 1)
        nt.links.new(lk.from_socket, mul.inputs[6])
        nt.links.new(mul.outputs[2], pr.inputs['Base Color'])


def importa(path):
    prima = set(bpy.data.objects)
    bpy.ops.wm.obj_import(filepath=path, forward_axis='NEGATIVE_Z', up_axis='Y')
    objs = [o for o in bpy.data.objects if o not in prima]
    tinta(objs, path)
    return objs


def bbox(objs):
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    return Vector([min(p[i] for p in pts) for i in range(3)]), Vector([max(p[i] for p in pts) for i in range(3)])


def camera(tipo, lo, hi, ortho=True):
    c = (lo + hi) / 2
    s = hi - lo
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    bpy.context.scene.collection.objects.link(cam)
    cam.data.clip_start, cam.data.clip_end = 0.1, 2000
    dist = max(s) * 3 + 20
    if tipo == 'frontale':       # facciata verso +Y: si guarda verso -Y
        cam.location, cam.rotation_euler = (c.x, c.y + dist, c.z), (math.pi / 2, 0, math.pi)
        larg, alt = s.x, s.z
    elif tipo == 'laterale':
        cam.location, cam.rotation_euler = (c.x + dist, c.y, c.z), (math.pi / 2, 0, math.pi / 2)
        larg, alt = s.y, s.z
    elif tipo == 'alto':
        cam.location, cam.rotation_euler = (c.x, c.y, hi.z + dist), (0, 0, math.pi)
        larg, alt = s.x, s.y
    else:                        # 3/4: davanti a destra, dall'alto
        d = Vector((0.62, 0.78, 0.52)).normalized()
        cam.location = c + d * (max(s.x, s.y, s.z) * 2.6 + 6)
        cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
        cam.data.type = 'PERSP'
        cam.data.angle = math.radians(32)
        return cam
    cam.data.type = 'ORTHO'
    cam.data.ortho_scale = max(larg, alt, 0.3) * 1.15
    return cam


def rendi(cam, path):
    sc = bpy.context.scene
    sc.camera = cam
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


def leggi(path):
    im = bpy.data.images.load(path)
    a = np.zeros(len(im.pixels), dtype=np.float32)
    im.pixels.foreach_get(a)
    w, h = im.size
    bpy.data.images.remove(im)
    return a.reshape(h, w, 4)


def salva(arr, path):
    h, w = arr.shape[:2]
    im = bpy.data.images.new('sheet', w, h)
    im.pixels.foreach_set(np.ascontiguousarray(arr, dtype=np.float32).ravel())
    st = bpy.context.scene.render.image_settings
    st.file_format, st.color_mode, st.compression = 'PNG', 'RGB', 100    # i confronti stanno nel repo: PNG piccoli
    im.save_render(path, scene=bpy.context.scene)
    bpy.data.images.remove(im)


def contact_sheet(path, out_dir, tmp):
    pulisci()
    sc = scena()
    objs = importa(path)
    lo, hi = bbox(objs)
    suolo(max(hi - lo) * 30 + 300)
    nome = os.path.splitext(os.path.basename(path))[0]
    viste = []
    for t in ('frontale', '3/4', 'laterale', 'alto'):
        f = os.path.join(tmp, 'v_%d.png' % len(viste))
        rendi(camera(t, lo, hi), f)
        viste.append(leggi(f))
    sheet = np.vstack([np.hstack(viste[2:]), np.hstack(viste[:2])])   # le righe di pixel partono dal basso
    salva(sheet, os.path.join(out_dir, nome + '.png'))


def insieme(percorsi, out_png):
    """Modelli a scaffale sul piano XY, vista prospettica dall'alto."""
    pulisci()
    sc = scena()
    sc.render.resolution_x, sc.render.resolution_y = 2000, 1250
    gruppi = []
    for p in percorsi:
        objs = importa(p)
        lo, hi = bbox(objs)
        gruppi.append((objs, lo, hi))
    gruppi.sort(key=lambda g: -(g[2].y - g[1].y))
    area = sum((g[2].x - g[1].x + 4) * (g[2].y - g[1].y + 4) for g in gruppi)
    W = math.sqrt(area) * 1.5
    x = y = riga_h = 0.0
    for objs, lo, hi in gruppi:
        w, d = hi.x - lo.x + 4, hi.y - lo.y + 4
        if x + w > W:
            x, y, riga_h = 0.0, y - riga_h, 0.0
        for o in objs:
            o.location += Vector((x - lo.x + 2, y - hi.y - 2, 0))
        x += w
        riga_h = max(riga_h, d)
    bpy.context.view_layer.update()
    allo = [o for g in gruppi for o in g[0]]
    lo, hi = bbox(allo)
    suolo(max(hi - lo) * 2)
    c = (lo + hi) / 2
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    bpy.context.scene.collection.objects.link(cam)
    cam.data.clip_end = 5000
    d = Vector((0.0, 0.42, 0.9)).normalized()
    cam.data.angle = math.radians(35)
    cam.location = c + d * (max(hi.x - lo.x, hi.y - lo.y) * 1.55)
    cam.rotation_euler = (-d).to_track_quat('-Z', 'Y').to_euler()
    rendi(cam, out_png)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('ingressi', nargs='+')
    ap.add_argument('--out', default=os.path.join(R.REPO, 'design', 'paese_canolo_nuova', 'confronto', 'blender'))
    ap.add_argument('--solo', nargs='*', default=[])
    ap.add_argument('--escludi', nargs='*', default=[])
    ap.add_argument('--tutto', action='store_true')
    ap.add_argument('--lod', action='store_true')
    ap.add_argument('--insieme', action='store_true')
    ap.add_argument('--per-insieme', type=int, default=40)
    a = ap.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    esclusi = a.escludi + ([] if a.tutto else R.IN_LAVORAZIONE)
    os.makedirs(a.out, exist_ok=True)
    tmp = os.path.join(a.out, '_tmp')
    os.makedirs(tmp, exist_ok=True)
    scelti = []
    for p in R.raccogli(a.ingressi):
        n = os.path.splitext(os.path.basename(p))[0]
        if (a.solo and not any(fnmatch.fnmatch(n, s) for s in a.solo)) or any(fnmatch.fnmatch(n, s) for s in esclusi):
            continue
        if n.endswith('_l1') and not a.lod:
            continue
        scelti.append(p)
    for p in scelti:
        contact_sheet(p, a.out, tmp)
        print('sheet', os.path.basename(p), flush=True)
    if a.insieme:
        per_cartella = {}
        for p in scelti:
            per_cartella.setdefault(os.path.basename(os.path.dirname(p)), []).append(p)
        for cart, ps in per_cartella.items():
            for i in range(0, len(ps), a.per_insieme):
                insieme(ps[i:i + a.per_insieme], os.path.join(a.out, 'insieme_%s_%d.png' % (cart, i // a.per_insieme + 1)))
                print('insieme', cart, i, flush=True)
    for f in os.listdir(tmp):
        os.remove(os.path.join(tmp, f))
    os.rmdir(tmp)


if __name__ == '__main__':
    main()
