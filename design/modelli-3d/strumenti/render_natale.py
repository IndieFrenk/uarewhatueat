"""Render a colori del Natale (Blender headless, Eevee). Uso: blender -b --factory-startup --python render_natale.py -- <cartella uscita> [vista...]"""
import json
import math
import os
import sys

import bpy
from mathutils import Matrix, Vector

QUI = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, QUI)
import blender_render as br   # noqa: E402

V5 = os.path.join(QUI, '..', 'obj_v5')
args = sys.argv[sys.argv.index('--') + 1:]
OUT, solo = args[0], args[1:]
dati = json.load(open(os.path.join(V5, 'natale', 'natale.json')))
CART = {d['nome']: d['percorso'].split('/', 2)[2] for d in dati['modelli']}
posti = {p['nome']: p for p in dati['posti']}


def B(x, y, z):
    return Vector((-x, -z, y))


def metti(nome, x=0, y=0, z=0, rot=0):
    for o in br.importa(os.path.join(V5, CART[nome] + '.obj')):
        o.matrix_world = Matrix.Translation(B(x, y, z)) @ Matrix.Rotation(-math.radians(rot), 4, 'Z') @ o.matrix_world


def a_posto(nome, posto):
    p = posti[posto]
    metti(nome, p['x'], p['y'], p['z'], p['rot'])


def tavola(piatti, lunga=False):
    metti('tavola')
    a_posto('sedia_scialle', 'sedia_anna')
    a_posto('foto_anna', 'foto_anna')
    for i, p in enumerate(piatti):
        a_posto(p, 'piatto_%d' % (i + 1))
    if lunga:
        a_posto('asse_lunga', 'asse_lunga')
        for i in range(6):
            a_posto('sedia_spaiata_%d' % (i + 1), 'sedia_extra_%d' % (i + 1))


def griglia(nomi, colonne, passo, alto=0.0):
    for i, n in enumerate(nomi):
        metti(n, (colonne - 1) * passo / 2 - (i % colonne) * passo, alto, -(i // colonne) * passo)


VERI = ['piatto_pane', 'piatto_maccheroni', 'piatto_stocco', 'piatto_cicoria', 'piatto_nacatole']
# nome: (costruzione, occhio, bersaglio, focale)
VISTE = {
    'tavola_vera': (lambda: tavola(VERI), (.15, 1.62, -1.45), (0, .7, 0), 30),
    'tavola_povera': (lambda: tavola(['piatto_pane', 'piatto_vuoto', 'piatto_vuoto', 'piatto_cicoria', 'piatto_vuoto']), (.15, 1.62, -1.45), (0, .7, 0), 30),
    'tavola_confezionata': (lambda: tavola(['panettone_fette', 'lasagne_vaschetta', 'lasagne_surgelate', 'bibita', 'spumante']), (.15, 1.62, -1.45), (0, .7, 0), 30),
    'tavola_lunga': (lambda: tavola(VERI, True), (-2.0, 2.0, -2.1), (.8, .5, 0), 28),
    'albero': (lambda: metti('albero'), (0, 1.6, 3.6), (0, .9, 0), 45),
    'presepe': (lambda: (metti('presepe_chiesa'), metti('presepe_casa', 0, 0, 1.1)), (.5, 1.65, 2.9), (0, .2, .35), 40),
    'luminarie': (lambda: (metti('luminaria_6', 9.4, 3, 0), metti('luminaria_8', 1.8, 3, 0), metti('luminaria_10', -7.8, 3, 0)), (0, 1.65, 19), (0, 3.2, 0), 28),
    'decorazioni': (lambda: griglia(['pupazzo_neve', 'zampognaro', 'cassetta_letterina', 'slitta', 'pacchi', 'ghirlanda', 'stella_cometa', 'festone_vetrina',
                                     'manifesto_novena', 'cumulo_bordo', 'coltre_tetto_1', 'coltre_tetto_3'], 4, 2.2, .05), (.5, 4.6, 4.6), (0, .2, -2.0), 36),
    'manifesto': (lambda: metti('manifesto_novena'), (0, .55, 1.3), (0, .5, 0), 40),
    'ricette': (lambda: griglia(VERI + ['quaderno_chiuso', 'quaderno_aperto', 'ing_farina', 'ing_capra', 'ing_olio', 'ing_cicoria', 'ing_uova'], 4, .48), (0, 1.55, .75), (0, 0, -.52), 40),
    'industriali': (lambda: griglia(['panettone_scatola', 'panettone_fette', 'torrone', 'bibita', 'spumante', 'patatine', 'merendine', 'cioccolatini',
                                     'lasagne_surgelate', 'lasagne_vaschetta', 'tortellini_busta', 'foto_giulia'], 4, .42), (0, 1.1, 1.0), (0, 0, -.38), 40),
    'prologo': (lambda: griglia(['culla', 'cartello_bottega', 'pentola_bruciata', 'spianatoia', 'radio_valvole', 'fiori_bicchiere', 'poltrona_plaid',
                                 'flaconi_acqua', 'cappotto_anna', 'album_foto'], 4, 1.15), (0, 4.0, 3.4), (0, 0, -1.0), 36),
    'prologo_piccoli': (lambda: griglia(['pentola_bruciata', 'spianatoia', 'radio_valvole', 'fiori_bicchiere', 'flaconi_acqua', 'album_foto'], 3, .85), (0, 1.3, 1.1), (0, 0, -.42), 40),
    'cucina': (lambda: griglia(['impasto_palla', 'impasto_steso', 'impasto_lievitato', 'ferretto_maccherone', 'nacatola_cruda', 'zeppola_cruda', 'padella_olio',
                                'schiumarola', 'coltello', 'ciotola', 'stocco_mollo', 'ing_lievito', 'piatto_zeppole'], 5, .6), (0, 2.6, 1.5), (0, 0, -.6), 36),
    'giochi': (lambda: griglia(['corda_saltare', 'gessetti', 'pallone', 'cartella_scuola', 'quaderno_disegni', 'slittino', 'campana_gesso'], 4, 1.0), (0, 2.7, 1.9), (0, 0, -.7), 38),
    'impronte': (lambda: [metti('impronta_%s_%s' % (chi, 'sx' if i % 2 else 'dx'), x + (.09 if i % 2 else -.09), 0, i * p - 1.5)
                          for chi, x, p in (('bambina', .3, .38), ('adulto', -.3, .68)) for i in range(int(3 / p) + 1)], (0, 2.4, 1.8), (0, 0, -.2), 36),
}

for nome, (costruisci, occhio, mira, focale) in VISTE.items():
    if solo and nome not in solo:
        continue
    br.pulisci()
    sc = br.scena()
    sc.render.resolution_x, sc.render.resolution_y = 1200, 750
    sole = bpy.data.objects['sole']
    sole.data.energy = 2.0
    sole.rotation_euler = (math.radians(45), 0, math.radians(150 if occhio[2] < 0 else -30))     # alle spalle di chi guarda
    suolo = br.suolo(40)
    suolo.location.z = -.012
    b = suolo.active_material.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (.12, .08, .05, 1) if nome not in ('impronte', 'luminarie') else (.75, .78, .84, 1) if nome == 'impronte' else (.03, .04, .07, 1)
    if nome == 'luminarie':
        sc.world.node_tree.nodes['Background'].inputs[0].default_value = (.03, .05, .12, 1)
        sole.data.energy = .25
    costruisci()
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam'))
    sc.collection.objects.link(cam)
    sc.camera = cam
    cam.data.lens, cam.data.clip_start = focale, .05
    cam.location = B(*occhio)
    cam.rotation_euler = (B(*mira) - B(*occhio)).to_track_quat('-Z', 'Y').to_euler()
    sc.render.filepath = os.path.join(OUT, nome + '.png')
    bpy.ops.render.render(write_still=True)
