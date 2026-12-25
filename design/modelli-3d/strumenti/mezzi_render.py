"""Render a colori dei mezzi montati e del posto di blocco.
blender.exe --background --factory-startup --python design/modelli-3d/strumenti/mezzi_render.py
"""
import math
import os
import sys

import bpy
from mathutils import Vector

QUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, QUI)
import blender_render as br  # noqa: E402

REPO = os.path.abspath(os.path.join(QUI, '..', '..', '..'))
OBJ = os.path.join(REPO, 'design', 'modelli-3d', 'obj_v5', 'mezzi')
OUT = os.path.join(REPO, 'design', 'paese_canolo_nuova', 'confronto', 'blender')


def metti(nome, pos=(0, 0, 0), yaw=0):
    """pos e yaw nelle coordinate dei modelli (y in su, z avanti)."""
    for o in br.importa(os.path.join(OBJ, nome + '.obj')):
        o.location = (pos[0], -pos[2], pos[1])
        o.rotation_euler.z += math.radians(yaw)


def scena(x=600, y=450):
    br.pulisci()
    sc = br.scena()
    sc.render.resolution_x, sc.render.resolution_y = x, y
    br.suolo(60)


def cam(occhio, mira, fov=35, nome='cam'):
    c = bpy.data.objects.new(nome, bpy.data.cameras.new(nome))
    bpy.context.scene.collection.objects.link(c)
    c.data.angle = math.radians(fov)
    c.data.clip_start = .03
    o, m = (Vector((p[0], -p[2], p[1])) for p in (occhio, mira))
    c.location = o
    c.rotation_euler = (m - o).to_track_quat('-Z', 'Y').to_euler()
    return c


def foglio(nome, viste, colonne=2):
    import numpy as np
    img = []
    for k, (o, m, f) in enumerate(viste):
        p = os.path.join(OUT, '_tmp_%d.png' % k)
        br.rendi(cam(o, m, f), p)
        img.append(br.leggi(p))
        os.remove(p)
    righe = [np.hstack(img[i:i + colonne]) for i in range(0, len(img), colonne)]
    br.salva(np.vstack(righe[::-1]), os.path.join(OUT, nome + '.png'))


def vespina(dx=0.0, dz=0.0):
    metti('vespina_corpo', (dx, 0, dz))
    metti('vespina_sterzo', (dx, .62, dz + .50))
    metti('vespina_ruota', (dx, .2, dz + .62))
    metti('vespina_ruota', (dx, .2, dz - .60))
    metti('lancetta', (dx, 1.045, dz + .384))


def apecar(dx=0.0, dz=0.0):
    metti('apecar_corpo', (dx, 0, dz))
    metti('apecar_sterzo', (dx, .62, dz + .98))
    metti('apecar_ruota', (dx, .2, dz + 1.05))
    for s in (-1, 1):
        metti('apecar_ruota', (dx + s * .555, .2, dz - .78))
    metti('apecar_tergi', (dx + .14, .952, dz + 1.10))
    metti('lancetta', (dx, .975, dz + 1.024))


def main():
    os.makedirs(OUT, exist_ok=True)
    scena()
    vespina()
    t = (0, .6, 0)
    foglio('mezzi_vespina', [((2.2, 1.6, 2.4), t, 34), ((-3.4, 1.0, 0.0), t, 30), ((-2.0, 1.7, -2.6), t, 34), ((0, 1.62, -.55), (0, .7, .9), 70)])
    scena()
    apecar()
    t = (0, .75, 0)
    foglio('mezzi_apecar', [((3.0, 2.1, 3.4), t, 36), ((-5.0, 1.2, 0.0), t, 30), ((-3.0, 2.6, -3.4), t, 36), ((0, 1.38, .36), (0, 1.10, 1.6), 82)])
    scena(800, 500)
    metti('auto_polizia', (1.9, 0, -.4), 72)
    for k in (-1.5, .4):
        metti('transenna', (k - .5, 0, 1.4))
    for k in range(6):
        metti('cono', (-3.2 + k * .75, 0, 2.6 + .12 * k))
    metti('chiodi', (-1.0, 0, 2.0))
    metti('garitta', (-4.0, 0, 0), 25)
    metti('cartello_zona', (-2.6, 0, 3.0), 8)
    metti('faro_treppiede', (-1.6, 0, -.8))
    metti('nastro', (4.6, 0, 1.6), 12)
    metti('megafono', (3.9, 0, -.6))
    metti('manifesto', (-3.1, 1.3, .9))
    metti('cassa_consegna', (.9, 0, 2.7), 20)
    t = (0, 1.0, .6)
    foglio('mezzi_posto_di_blocco', [((3.5, 3.0, 9.5), t, 42), ((-7.5, 3.2, 6.0), t, 40)])


if __name__ == '__main__':
    main()
