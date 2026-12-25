"""Render a colori ad altezza occhi degli interni del paese (Blender headless, Eevee), con le luci di interni.json.
Uso: blender --background --factory-startup --python render_interni.py -- <cartella uscita> [stanza...]"""
import json
import math
import os
import sys

import bpy
from mathutils import Vector

QUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, QUI)
import blender_render as br   # noqa: E402  (importa le texture e le moltiplica per Kd)

DIR = os.path.join(QUI, '..', 'obj_v5', 'interni')
args = sys.argv[sys.argv.index('--') + 1:]
OUT, solo = args[0], args[1:]
# occhio (x, z, y) e bersaglio, in coordinate stanza
VISTE = {
    'macello_interno': [((2.8, 1.9, 1.65), (4.8, 10, 1.9)), ((8.2, 2.2, 1.65), (1.0, 9.0, 1.9)), ((6.9, 6.3, 1.65), (1.8, 8.7, 1.3)), ((4.5, 10.4, 1.65), (4.5, 14, 2.3))],
    'setta_interno': [((4.0, .6, 1.65), (4.0, 12, 1.4)), ((5.6, 9.9, 1.8), (1.2, 1.5, .8)), ((1.8, 6.6, 1.65), (7.6, 1.8, 1.1))],
    'chiesa_interno': [((4.5, .9, 1.65), (4.5, 12, 2.2)), ((2.0, 11.9, 1.65), (7.4, 16.5, 1.6)), ((5.6, 9.5, 1.65), (1.2, 1.0, 2.2))],
    'panificio_interno': [((4.8, .5, 1.65), (2.0, 4.2, 1.0)), ((.7, .6, 1.65), (5.0, 4.2, 1.0)), ((3.9, 2.0, 1.65), (.3, .9, .8))],
    'macelleria_interno': [((3.9, .5, 1.65), (1.3, 4.0, 1.1)), ((.7, .7, 1.65), (4.2, 4.2, 1.1)), ((2.8, 1.9, 1.65), (.1, 1.0, .9))],
    'fioraia_interno': [((3.9, .5, 1.65), (1.2, 3.8, .8)), ((.9, 4.3, 1.65), (3.8, 1.0, .7)), ((2.0, .7, 1.65), (4.2, 4.3, 1.0))],
}


def B(x, z, y):                      # stanza -> Blender (l'obj ha x specchiata, come in Unity)
    return Vector((-x, -z, y))


def luce(x, y, z, colore, potenza, raggio=.08, ombre=True):
    d = bpy.data.lights.new('l', 'POINT')
    d.energy, d.shadow_soft_size, d.use_shadow = potenza, raggio, ombre
    d.color = [(int(colore[i:i + 2], 16) / 255) ** 2.2 for i in (1, 3, 5)]
    o = bpy.data.objects.new('l', d)
    o.location = B(x, z, y)
    bpy.context.scene.collection.objects.link(o)


for st in json.load(open(os.path.join(DIR, 'interni.json')))['stanze']:
    nome = st['nome']
    if solo and nome not in solo:
        continue
    br.pulisci()
    sc = br.scena()
    bpy.data.objects.remove(bpy.data.objects['sole'])
    sc.render.resolution_x, sc.render.resolution_y = 960, 600
    br.importa(os.path.join(DIR, nome + '.obj'))
    if nome == 'chiesa_interno':
        for p in st['punti']:
            if p['nome'].startswith('candela_'):
                objs = br.importa(os.path.join(DIR, 'candela_%s.obj' % ('spenta' if int(p['nome'][8:]) % 3 == 0 else 'accesa')))
                for o in objs:
                    o.location = B(p['x'], p['z'], p['y'])
    for l in st['luci']:
        luce(l['x'], l['y'], l['z'], l['colore'], 28 * l['intensita'] * (l['raggio'] / 4) ** 1.5)
    for fx, fz in ((.3, .25), (.7, .25), (.3, .75), (.7, .75)):       # luce ambiente di Unity
        luce(st['larghezza'] * fx, st['altezza'] * .72, st['profondita'] * fz, '#e8e4ec', {'chiesa_interno': 25, 'setta_interno': 5, 'macello_interno': 14}.get(nome, 12), 1.0, False)
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.lens, cam.data.clip_start = 19, .05
    for i, (o, t) in enumerate(VISTE[nome]):
        cam.location = B(*o)
        cam.rotation_euler = (B(*t) - B(*o)).to_track_quat('-Z', 'Y').to_euler()
        sc.render.filepath = os.path.join(OUT, '%s_%d.png' % (nome, i + 1))
        bpy.ops.render.render(write_still=True)
