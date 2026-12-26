#!/usr/bin/env python3
"""Il cibo dal kit di Kenney (Assets/Prefab/kenney_food-kit, CC0): pezzi uniti, scalati in metri e ricolorati.

Uso: python cibo_kenney.py [anteprima.png]  ->  Assets/Resources/Models/v5/cibo/<nome>.obj/.mtl/texture/ (con i .meta).
I nomi sono gli id di Catalog.cs (ProductLook li preferisce a v5/prodotti), piatto_<ricetta> (li preferisce NataleModelli)
e pezzi sciolti per Cibo.Metti. Base a y=0, centro su x=z=0, fronte +z. L'anteprima vuole numpy e pillow.
"""
import colorsys
import math
import random
import re
import shutil
import sys
import uuid
from pathlib import Path

import natale as nt                                   # scritta, poli, nacatola, patatine
import prodotti_v5 as pv
from geo import REG, Mod
from interni_v5 import B, Cil, Sf, Tu

RADICE = Path(__file__).resolve().parents[3]
KIT = RADICE / 'Assets' / 'Prefab' / 'kenney_food-kit' / 'Models' / 'OBJ format'
USCITA = RADICE / 'Assets' / 'Resources' / 'Models' / 'v5' / 'cibo'
TAU = math.tau


# ----------------------------------------------------------------- il kit
MERCATO = '../../../kenney_mini-market/Models/OBJ format/'    # i mobili da bottega (CC0 anche loro)
_letti, _mappe = {}, {}


def colormap(cartella):
    from PIL import Image
    if cartella not in _mappe:
        im = Image.open(cartella / 'Textures' / 'colormap.png').convert('RGB')
        _mappe[cartella] = (im.load(), im.size)
    return _mappe[cartella]


def leggi(nome):
    """(vertici, [(indici del triangolo, rgb 0..1 preso dalla colormap)])."""
    if nome not in _letti:
        v, vt, t = [], [], []
        pix, (tw, th) = colormap((KIT / nome).parent)
        for riga in (KIT / (nome + '.obj')).read_text().splitlines():
            p = riga.split()
            if not p:
                continue
            if p[0] == 'v':
                v.append(tuple(float(x) for x in p[1:4]))
            elif p[0] == 'vt':
                vt.append((float(p[1]), float(p[2])))
            elif p[0] == 'f':
                ids = [[int(n) - 1 for n in x.split('/')[:2]] for x in p[1:]]
                for i in range(1, len(ids) - 1):
                    tri = (ids[0], ids[i], ids[i + 1])
                    u = sum(vt[a[1]][0] for a in tri) / 3
                    w = sum(vt[a[1]][1] for a in tri) / 3
                    rgb = pix[min(tw - 1, int(u % 1 * tw)), min(th - 1, int((1 - w % 1) * th))]
                    t.append((tuple(a[0] for a in tri), tuple(c / 255 for c in rgb)))
        _letti[nome] = (v, t)
    return _letti[nome]


def s_(rgb):
    return colorsys.rgb_to_hsv(*rgb)[1]


def classe(rgb):
    h, s, v = colorsys.rgb_to_hsv(*rgb)
    if s < .28:
        return 'chiaro' if v > .6 else 'grigio'
    if .2 <= h < .52:
        return 'verde'
    if .52 <= h < .95:
        return 'viola'                                # viola e blu: gli involucri "americani" del kit
    if .11 <= h < .2:
        return 'giallo'
    return 'rosso' if h < .035 or h >= .95 else 'arancio'   # nel kit l'arancio e' anche il marrone chiaro


def hexa(r, g, b):
    return '#' + ''.join('{:02x}'.format(min(255, int(round(c * 255 / 8)) * 8)) for c in (r, g, b))


def tono(rgb, tinte):
    """Il colore del gioco: quello chiesto per la classe (tenendo il chiaroscuro del kit), se no quello del kit spento e caldo."""
    h, s, v = colorsys.rgb_to_hsv(*rgb)
    nuovo = tinte if isinstance(tinte, str) else tinte.get(classe(rgb))
    if nuovo:
        k = max(.72, min(1.12, v / .85))
        return hexa(*(int(nuovo[i:i + 2], 16) / 255 * k for i in (1, 3, 5))), nuovo
    if s < .28:
        return hexa(v * .93, v * .89, v * .80), None  # bianchi e grigi: panna, non plastica
    return hexa(*colorsys.hsv_to_rgb(h, s * .80, v * .86)), None


def K(m, nome, pos=(0, 0, 0), lung=None, alto=None, scala=None, rx=0, ry=0, rz=0, tinte={}, mat='liscio', schiaccia=(1, 1, 1)):
    """Aggiunge il pezzo del kit, ruotato (x, z, poi y), scalato (lung = lato maggiore in pianta, o alto), base in pos."""
    v, tris = leggi(nome)
    grezzi = v
    for ang, a, b in ((rx, 1, 2), (rz, 0, 1), (ry, 2, 0)):
        if ang:
            c, s = math.cos(math.radians(ang)), math.sin(math.radians(ang))
            nuovi = []
            for p in v:
                q = list(p)
                q[a], q[b] = p[a] * c - p[b] * s, p[a] * s + p[b] * c
                nuovi.append(tuple(q))
            v = nuovi
    lo = [min(p[i] for p in v) for i in range(3)]
    hi = [max(p[i] for p in v) for i in range(3)]
    k = scala or (lung / max(hi[0] - lo[0], hi[2] - lo[2]) if lung else alto / (hi[1] - lo[1]))
    cx, cz = (lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2
    w = [(pos[0] + (p[0] - cx) * k * schiaccia[0], pos[1] + (p[1] - lo[1]) * k * schiaccia[1], pos[2] + (p[2] - cz) * k * schiaccia[2]) for p in v]
    gruppi = {}
    for idx, rgb in tris:
        if callable(tinte):                        # quando la classe di colore non basta a distinguere le parti: (rgb, centro)
            tinta = tinte(rgb, [sum(grezzi[i][a] for i in idx) / 3 for a in range(3)])
        else:
            tinta = tono(rgb, tinte)[0]
        gruppi.setdefault(tinta, []).append(idx)
    for tinta, fs in gruppi.items():
        usati = sorted({i for f in fs for i in f})
        dove = {i: n for n, i in enumerate(usati)}
        m.add(mat, tinta, [w[i] for i in usati], [tuple(dove[i] for i in f) for f in fs])
    return (hi[1] - lo[1]) * k * schiaccia[1]         # altezza, per appoggiarci sopra


# ----------------------------------------------------------------- aiutanti
def scritta2(m, testo, y, z, alto, tinta, largo=None, x=0):
    """La scritta sul davanti e sul retro (il prodotto sul ripiano non ha un davanti fisso)."""
    if largo:
        alto = min(alto, largo / (len(testo) * .68))
    nt.scritta(m, testo, x, y, z + .0012, alto, tinta, alto * .09)
    retro = Mod('s%d' % len(REG))
    nt.scritta(retro, testo, -x, y, z + .0012, alto, tinta, alto * .09)
    m.ins(retro, rot=180)


def figura(m, pezzo, x, y, z, lung, rx=90, tinte={}, ry=0):
    """Il disegno sulla confezione: il pezzo del kit, quasi piatto, davanti e dietro."""
    f = Mod('f%d' % len(REG))
    K(f, pezzo, (0, 0, 0), lung=lung, rx=rx, ry=ry, tinte=tinte, schiaccia=(1, 1, .18))
    m.ins(f, x, y, z)
    m.ins(f, -x, y, -z, rot=180)


def scatola(m, w, h, d, tinta, testo, fascia='#efe6cc', inchiostro='#3a2418'):
    B(m, 'cartone', tinta, -w / 2, 0, -d / 2, w / 2, h, d / 2)
    B(m, 'cartone', fascia, -w / 2 - .001, h * .66, -d / 2 - .001, w / 2 + .001, h * .9, d / 2 + .001)
    scritta2(m, testo, h * .72, d / 2 + .001, h * .13, inchiostro, w * .92)


def fetta(m, x, y, z, r, polpa, bordo, grani=None, seme=1):
    """Una fetta tonda di salume o formaggio."""
    Cil(m, 'liscio', bordo, x, z, y, y + .004, r, 14)
    Cil(m, 'liscio', polpa, x, z, y + .0005, y + .0048, r * .9, 14)
    rng = random.Random(seme)
    for _ in range(9 if grani else 0):
        a, q = rng.random() * TAU, rng.random() ** .5 * r * .7
        Cil(m, 'liscio', grani, x + q * math.cos(a), z + q * math.sin(a), y + .001, y + .0052, r * .09, 6)


TERRACOTTA = {'chiaro': '#a4552f', 'viola': '#7e3b22', 'arancio': '#a4552f', 'grigio': '#8a452a'}
CERAMICA = {'chiaro': '#d6ccb4', 'viola': '#35567a', 'grigio': '#c4baa2'}
PANE = {'arancio': '#d29a52', 'rosso': '#b07434', 'chiaro': '#f0d8a4', 'giallo': '#f0d8a4'}


def piatto(m, fondo=False, d=.27):
    """Il piatto di casa: ceramica panna col filo blu. Ritorna l'altezza dove appoggiare il cibo."""
    h = K(m, 'plate-deep' if fondo else 'plate', lung=d, tinte=CERAMICA)
    nt.anello(m, 'liscio', '#35567a', 0, h, 0, d * .465, .003, 20, 3, 'xz')
    return h * (.4 if fondo else .5)


def disco(m, tinta, y, r):
    Cil(m, 'liscio', tinta, 0, 0, y, y + .003, r, 18)


def maccheroni(m, rng, y, quanti, r):
    for _ in range(quanti):
        a, q = rng.random() * TAU, rng.random() ** .6 * r
        x, z = q * math.cos(a), q * math.sin(a)
        h = y + .006 + rng.random() * .03 * (1 - q / (r * 1.3))
        b = rng.random() * math.pi
        dx, dz = .028 * math.cos(b), .028 * math.sin(b)
        Tu(m, 'liscio', rng.choice(['#e0ae5a', '#d49a44', '#c8702c', '#b4501e']), (x - dx, h, z - dz), (x + dx, h + rng.uniform(-.006, .006), z + dz), .0065, 6)


def salsiccia(m, x, y, z, ry, lung=.11):
    K(m, 'meat-sausage', (x, y, z), lung=lung, ry=ry, tinte={'arancio': '#7a2c1c', 'rosso': '#6a2016', 'chiaro': '#d8b890'})


# ----------------------------------------------------------------- i prodotti (id di Catalog.cs)
def pane_forno(m):
    K(m, 'loaf-round', lung=.34, schiaccia=(1, 1, .8), tinte=PANE, mat='crosta')


def formaggio_malga(m):
    crosta = {'giallo': '#c8922e', 'arancio': '#a86c22', 'chiaro': '#e8c878'}
    h = K(m, 'cheese', (-.04, 0, -.02), lung=.2, tinte=crosta)
    K(m, 'cheese-cut', (.07, 0, .085), lung=.13, schiaccia=(1, 2.6, 1), ry=-20, tinte={'giallo': '#ecc968', 'arancio': '#c8922e'})
    K(m, 'cheese-cut', (-.04, h, -.02), lung=.11, schiaccia=(1, 1.2, 1), ry=35, tinte={'giallo': '#ecc968', 'arancio': '#c8922e'})


def prosciutto(m):
    K(m, 'wholer-ham', lung=.35, ry=90, tinte={'arancio': '#b4603e', 'rosso': '#984030', 'chiaro': '#f0e0b8', 'grigio': '#e0cca0'})
    for x, r, tinta in ((.162, .066, '#ead8b0'), (.166, .056, '#b0463c'), (.168, .012, '#ead8b0')):   # il taglio: grasso, carne, osso
        Tu(m, 'liscio', tinta, (x, .078, 0), (x + .006, .078, 0), r, 16)


def mortadella(m):
    r = .068
    Tu(m, 'liscio', '#c9817a', (-.15, r, 0), (.05, r, 0), r, 18)
    for x in (-.12, -.075, -.03, .015):
        Tu(m, 'cartone', '#e8dcc0', (x - .003, r, 0), (x + .003, r, 0), r * 1.025, 18)
    Sf(m, 'cartone', '#e8dcc0', -.15, r, 0, .014, .02, .02, 8, 5)
    rng = random.Random(5)                            # il taglio rosa coi lardelli, e due fette davanti
    Tu(m, 'liscio', '#eaa9a0', (.05, r, 0), (.054, r, 0), r * .93, 18)
    for _ in range(12):
        a, q = rng.random() * TAU, rng.random() ** .5 * r * .75
        Sf(m, 'liscio', '#f6ece0', .0545, r + q * math.cos(a), q * math.sin(a), .002, .008, .008, 6, 4)
    fetta(m, .085, 0, .035, .05, '#eaa9a0', '#c9817a', '#f6ece0', 7)
    fetta(m, .1, .005, .05, .05, '#eaa9a0', '#c9817a', '#f6ece0', 8)


def uova_paese(m):
    B(m, 'cartone', '#a8946c', -.11, 0, -.075, .11, .03, .075)
    for i, x in enumerate((-.07, 0, .07)):
        for j, z in enumerate((-.036, .036)):
            K(m, 'egg', (x, .018, z), alto=.07, tinte='#efdcb8' if (i + j) % 2 else '#e2bc8c')


def salsicce(m):
    for i, z in enumerate((-.06, 0, .06)):
        salsiccia(m, 0, .012, z, 90 + (i - 1) * 4, .24)
    B(m, 'cartone', '#c8a878', -.14, 0, -.1, .14, .012, .1)


def ortaggi(m):
    B(m, 'legno', '#8a6436', -.16, 0, -.1, .16, .02, .1)
    for s in (-1, 1):
        B(m, 'legno', '#9a7444', -.16, .02, s * .1 - .006, .16, .07, s * .1 + .006)
        B(m, 'legno', '#9a7444', s * .16 - .006, .02, -.1, s * .16 + .006, .07, .1)
    K(m, 'cabbage', (-.09, .02, -.02), lung=.14)
    K(m, 'carrot', (.04, .05, .04), lung=.17, rz=90)
    K(m, 'carrot', (.05, .045, .072), lung=.16, rz=90, ry=8)
    K(m, 'tomato', (.02, .02, -.04), alto=.08)
    K(m, 'tomato', (.1, .02, -.045), alto=.075)
    K(m, 'onion', (.11, .025, .02), alto=.085, tinte='#b8864a')


def erbe(m):
    rng = random.Random(9)
    for i in range(34):
        a, q = i * 2.4, .012 + .05 * (i % 5) / 5
        punta = (q * math.cos(a), .14 + rng.random() * .05, q * math.sin(a) * .6)
        piede = (q * .15 * math.cos(a), .0, q * .15 * math.sin(a))
        Tu(m, 'erba', '#6a8a40', piede, punta, .0028, 4)
        for f in (.6, .8, 1.0):
            Sf(m, 'erba', rng.choice(['#44682a', '#557a30', '#36561f']), punta[0] * f, punta[1] * f, punta[2] * f, .014, .009, .008, 6, 3)
    nt.anello(m, 'tessuto', '#c8a868', 0, .045, 0, .016, .006, 12, 5, 'xz')


def latte(m):
    K(m, 'carton-small', alto=.24, tinte={'viola': '#3d5f86', 'chiaro': '#ece6d4', 'grigio': '#ece6d4'})
    w = .142 / 2                                      # carton-small e' largo 0,59 volte l'altezza
    B(m, 'liscio', '#efe9d8', -w * .86, .055, -w - .001, w * .86, .1, w + .001)
    scritta2(m, 'LATTE', .063, w + .001, .032, '#2a4a78', w * 1.7)


def farina(m):
    K(m, 'bag', alto=.22, ry=90, tinte='#e8dcba')
    B(m, 'liscio', '#efe9d8', -.05, .05, -.05, .05, .135, .05)
    scritta2(m, 'FARINA', .1, .05, .024, '#6a3a18', .092)
    figura(m, 'loaf-round', 0, .058, .052, .055, rx=0, tinte=PANE)


def zucchero(m):
    scatola(m, .12, .18, .075, '#31528a', 'ZUCCHERO')
    for x, y in ((-.022, .045), (.012, .04), (-.004, .072)):
        B(m, 'liscio', '#f4f2ea', x - .015, y, -.04, x + .015, y + .028, .04)


def brodo_dadi(m):
    scatola(m, .12, .13, .07, '#d8a818', 'DADI', '#a8261c', '#f4ead0')
    figura(m, 'bowl-broth', 0, .012, .036, .075, rx=62, tinte=CERAMICA)


def cracker(m):
    scatola(m, .15, .2, .065, '#a8301e', 'CRACKER', '#efe0b0')
    for x, y, a in ((-.028, .025, -8), (.022, .055, 12)):
        for s in (-1, 1):
            z = s * .0335
            nt.poli(m, 'crosta', '#e0b262', [(x - .032, y), (x + .032, y + a * .001), (x + .032 - a * .001, y + .064), (x - .032 - a * .001, y + .062)], z - .0015, z + .0015)
            for dx in (-.014, .014):
                for dy in (.018, .044):
                    Sf(m, 'liscio', '#8a5a26', x + dx, y + dy, s * .0352, .0035, .0035, .0012, 6, 3)


def biscotti(m):
    scatola(m, .17, .22, .065, '#2f5f94', 'BISCOTTI')
    figura(m, 'cookie', -.022, .02, .037, .09, tinte={'arancio': '#d0964a', 'rosso': '#6a3a1c'})
    figura(m, 'cookie', .032, .07, .04, .075, tinte={'arancio': '#d8a258', 'rosso': '#6a3a1c'})


def merendine(m):
    scatola(m, .2, .12, .08, '#b23a5e', 'MERENDINE')
    figura(m, 'chocolate-wrapper', 0, .012, .044, .15, tinte={'viola': '#d8b040', 'chiaro': '#efe6cc'})


def cacao(m):
    K(m, 'can', alto=.15, tinte={'rosso': '#6a3418', 'arancio': '#6a3418', 'viola': '#6a3418', 'chiaro': '#c8a04a', 'grigio': '#a8823a'})
    r = .15 * .30 / .32 / 2
    Cil(m, 'liscio', '#efe4c4', 0, 0, .066, .112, r + .002, 8)
    scritta2(m, 'CACAO', .08, r, .026, '#5a2a10', .095)
    figura(m, 'chocolate', 0, .022, r + .004, .075, tinte='#8a4a22')


def lievito(m):
    B(m, 'cartone', '#a8281c', -.05, 0, -.022, .05, .05, .022)
    B(m, 'liscio', '#efe6cc', -.046, .008, -.023, .046, .042, .023)
    scritta2(m, 'LIEVITO', .016, .023, .018, '#8a1c14', .088)


def patatine(m):
    nt.patatine(m)


def sigarette(m):
    B(m, 'cartone', '#e8e0cc', -.032, 0, -.013, .032, .085, .013)
    B(m, 'cartone', '#9a2a20', -.033, 0, -.014, .033, .034, .014)
    for i, x in enumerate((-.016, 0, .016)):
        h = .11 + (i == 1) * .009
        Cil(m, 'liscio', '#f4f0e4', x, 0, .08, h - .018, .0062, 8)
        Cil(m, 'liscio', '#c8843c', x, 0, h - .018, h, .0064, 8)
    scritta2(m, 'SOLE', .026, .014, .024, '#9a2a20')


def sigari(m):
    B(m, 'legno', '#7a4f2a', -.09, 0, -.06, .09, .035, .06)
    B(m, 'legno', '#8c5d33', -.09, .035, -.068, .09, .14, -.06)         # coperchio aperto
    B(m, 'liscio', '#d9b13a', -.05, .065, -.0598, .05, .11, -.0592)
    nt.scritta(m, 'SIGARI', 0, .078, -.0585, .018, '#5a2a10', .0018)
    for i in range(7):
        x = -.066 + i * .022
        Tu(m, 'cartone', '#6a3c1c', (x, .044, -.048), (x, .044, .05), .0095, 8)
        Sf(m, 'cartone', '#6a3c1c', x, .044, .05, .0095, .0095, .009, 8, 4)
        Tu(m, 'liscio', '#c89a30', (x, .044, .008), (x, .044, .024), .0102, 8)


def castagne(m):
    B(m, 'legno', '#8a6436', -.13, 0, -.075, .13, .015, .075)
    for s in (-1, 1):
        B(m, 'legno', '#9a7444', -.13, .015, s * .075 - .006, .13, .055, s * .075 + .006)
        B(m, 'legno', '#9a7444', s * .13 - .006, .015, -.075, s * .13 + .006, .055, .075)
    rng = random.Random(3)
    for k, (nx, nz) in enumerate(((5, 3), (4, 2), (2, 1))):
        for i in range(nx):
            for j in range(nz):
                x, z = (i - (nx - 1) / 2) * .047, (j - (nz - 1) / 2) * .044
                y = .032 + k * .025
                Sf(m, 'liscio', rng.choice(['#5e2e14', '#6e3818', '#4e2410']), x, y, z, .024, .019, .021, 10, 6)
                Sf(m, 'liscio', '#c09868', x + rng.uniform(-.004, .004), y - .006, z + .013, .013, .009, .01, 8, 4)
                Tu(m, 'liscio', '#d8c090', (x, y + .016, z), (x + .003, y + .027, z), .004, 4, r1=.0005)


# ----------------------------------------------------------------- i piatti
def piatto_vuoto(m):
    piatto(m)


def piatto_pane(m):
    K(m, 'cutting-board-round', lung=.3, tinte={'arancio': '#8a6236'})
    K(m, 'loaf-round', (-.025, .014, -.02), lung=.21, schiaccia=(1, 1.1, 1.15), tinte=PANE, mat='crosta')
    for x, z, a in ((.075, .075, 20), (.1, .03, -25)):
        K(m, 'bread', (x, .016 + (a < 0) * .008, z), lung=.085, ry=a, schiaccia=(1, 3, 1), tinte=PANE)


def piatto_maccheroni(m):
    y = piatto(m, True, .29)
    disco(m, '#86240f', y, .1)
    maccheroni(m, random.Random(62), y, 70, .08)
    salsiccia(m, -.025, y + .034, .01, 20, .09)
    salsiccia(m, .035, y + .03, -.02, -50, .08)
    for x, z in ((.0, .015), (.022, .03)):
        Sf(m, 'erba', '#3a6a24', x, y + .066, z, .018, .003, .01, 6, 3)


def piatto_sugo(m):
    y = piatto(m, True, .27)
    disco(m, '#86240f', y, .093)
    maccheroni(m, random.Random(66), y, 55, .072)
    disco(m, '#9a2a10', y + .03, .03)
    Sf(m, 'erba', '#3a6a24', 0, y + .036, 0, .02, .003, .012, 6, 3)


def piatto_stocco(m):
    y = piatto(m, True, .29)
    disco(m, '#b4602a', y, .1)
    rng = random.Random(63)
    for x, z, a in ((-.035, .02, 25), (.035, -.02, -20), (0, -.055, 75)):     # tranci di stocco: il pesce del kit, bianco
        K(m, 'fish', (x, y, z), lung=.135, rz=90, ry=a + 90, tinte='#f4ecd0')
    for _ in range(6):                                                        # patate a spicchi
        a, q = rng.random() * TAU, .06 + rng.random() * .02
        Sf(m, 'crosta', '#dcb04c', q * math.cos(a), y + .014, q * math.sin(a), .023, .015, .017, 6, 4)
    for i in range(6):
        a, q = i * 2.4, .06 + .05 * (i % 3) / 2
        Sf(m, 'liscio', '#241a14' if i % 3 else '#4a5a1a', q * math.cos(a), y + .03, q * math.sin(a), .01, .009, .013, 7, 4)
    K(m, 'pepper', (.01, y + .034, .015), lung=.085, ry=40, tinte={'rosso': '#8a1a10', 'arancio': '#9a2410'})


def piatto_cicoria(m):
    K(m, 'bowl', lung=.25, schiaccia=(1, .8, 1), tinte=TERRACOTTA)
    y = .05
    disco(m, '#a88a48', y, .085)
    rng = random.Random(64)
    for i in range(24):
        a, q = i * 2.4, rng.random() ** .5 * .065
        Sf(m, 'erba', rng.choice(['#33521e', '#43662a', '#2a421a']), q * math.cos(a), y + .008 + rng.random() * .016, q * math.sin(a),
           .012 + rng.random() * .02, .005, .012, 6, 3)
    for i in range(22):
        a, q = i * 2.4 + 1, .015 + .06 * ((i * 7) % 22) / 22
        Sf(m, 'liscio', '#ead9b4' if i % 3 else '#c89868', q * math.cos(a), y + .017, q * math.sin(a), .011, .006, .008, 7, 4)


def piatto_nacatole(m):
    y = piatto(m, False, .27)
    disco(m, '#f0ead8', y, .085)
    rng = random.Random(65)
    for k in range(5):
        a = k * TAU / 5
        nt.nacatola(m, .07 * math.cos(a), y + .012, .07 * math.sin(a), -a + math.pi / 2, rng)
    for k in range(3):
        nt.nacatola(m, .03 * math.cos(k * 2.1), y + .035, .03 * math.sin(k * 2.1), k * 1.1, rng)


def piatto_zeppole(m):
    y = piatto(m, False, .29)
    rng = random.Random(67)
    for i, (x, z, h) in enumerate(((-.05, -.04, 0), (.05, -.035, 0), (-.045, .045, 0), (.055, .045, 0), (0, 0, 0),
                                   (-.02, -.01, .03), (.03, .015, .03), (0, .005, .055))):
        b = rng.uniform(0, math.pi)                   # la zeppola calabrese: lunga, storta, dorata
        dx, dz = .03 * math.cos(b), .03 * math.sin(b)
        tinta = rng.choice(['#dc9c38', '#d08c30', '#c07c28'])
        Tu(m, 'crosta', tinta, (x - dx, y + h + .017, z - dz), (x + dx, y + h + .019, z + dz), .017, 8)
        for t in (-1, 1):
            Sf(m, 'crosta', tinta, x + dx * t, y + h + .018, z + dz * t, .018, .017, .018, 8, 5)
    for _ in range(40):
        a, q = rng.random() * TAU, rng.random() ** .5 * .055
        Sf(m, 'liscio', '#fbf6ea', q * math.cos(a), y + .075 - q * .7, q * math.sin(a), .003, .002, .003, 5, 3)


# ----------------------------------------------------------------- pezzi sciolti
def pentola_sugo(m):
    K(m, 'pot-stew', lung=.3, tinte={'grigio': '#4a4640', 'chiaro': '#8a847a', 'arancio': '#8e2c14', 'rosso': '#7a1e0c', 'giallo': '#b4501e'})


def pagnotta(m):
    K(m, 'loaf-round', lung=.26, schiaccia=(1, 1.1, 1.1), tinte=PANE, mat='crosta')


def fetta_pane(m):
    K(m, 'bread', lung=.11, schiaccia=(1, 2.2, 1), tinte=PANE)


def fetta_prosciutto(m):
    fetta(m, 0, 0, 0, .062, '#a03c34', '#e8d4ac', '#c8746a', 11)


def fetta_mortadella(m):
    fetta(m, 0, 0, 0, .065, '#e6a69e', '#c07870', '#f6ece0', 12)


def fetta_formaggio(m):
    K(m, 'cheese-cut', lung=.11, tinte={'giallo': '#ecc968', 'arancio': '#c8922e'})


def salame(m):
    K(m, 'sausage', lung=.3, tinte={'arancio': '#7a3424', 'rosso': '#642418', 'chiaro': '#d8c4a0'})


def formaggio(m):
    K(m, 'cheese', lung=.2, tinte={'giallo': '#d8ac44', 'arancio': '#b07c28'})


def tazza_latte(m):
    K(m, 'cup-saucer', lung=.15, tinte=CERAMICA)
    K(m, 'cup-coffee', (0, .008, 0), lung=.11, tinte={'chiaro': '#e6dcc4', 'grigio': '#d8ceb6', 'arancio': '#efe6cc', 'rosso': '#efe6cc'})


def bicchiere_vino(m):
    Cil(m, 'vetro', '#cfe0e4', 0, 0, 0, .006, .028, 12)
    Cil(m, 'vetro', '#cfe0e4', 0, 0, .006, .085, .024, 12, r1=.033)
    Cil(m, 'liscio', '#6a1420', 0, 0, .0852, .086, .03, 12)


def bottiglia_vino(m):
    K(m, 'wine-red', alto=.31, tinte={'arancio': '#c8b488', 'rosso': '#6a1418', 'grigio': '#1c2e1a'})


def frutta(m):
    K(m, 'bowl', lung=.28, schiaccia=(1, .7, 1), tinte=TERRACOTTA)
    for i, (x, z, y) in enumerate(((-.05, -.02, .02), (.05, -.03, .02), (0, .05, .02), (.0, -.005, .065))):
        K(m, 'apple' if i == 1 else 'orange', (x, y, z), alto=.08)


def arancia(m):
    K(m, 'orange', alto=.08)


# ----------------------------------------------------------------- surgelati
def lasagne(m):
    scatola(m, .2, .26, .06, '#a8301c', 'LASAGNE', inchiostro='#8a1c10')
    for verso in (1, -1):                              # la fetta a strati, davanti e dietro
        z = verso * .031
        for k, t in enumerate(('#e8c050', '#8e2c14', '#f0dc98', '#8e2c14', '#e8c050', '#f4ead0')):
            B(m, 'liscio', t, -.08 + .003 * (k % 2), .025 + .02 * k, min(z, z + verso * .004), .08 - .004 * (k % 2), .045 + .02 * k, max(z, z + verso * .004))
        B(m, 'liscio', '#c8782a', -.065, .145, min(z, z + verso * .006), .06, .156, max(z, z + verso * .006))


def tortellino(m, x, y, z, r):
    for k in range(7):
        a, b = k * TAU / 8, (k + 1) * TAU / 8
        Tu(m, 'crosta', '#e4b848', (x + r * math.cos(a), y + r * math.sin(a), z), (x + r * math.cos(b), y + r * math.sin(b), z), r * .46, 6)


def tortellini(m):
    B(m, 'liscio', '#2f6a44', -.085, 0, -.035, .085, .22, .035)
    B(m, 'liscio', '#24543a', -.092, .22, -.012, .092, .25, .012)          # la saldatura della busta
    B(m, 'liscio', '#efe6cc', -.087, .14, -.037, .087, .2, .037)
    scritta2(m, 'TORTELLINI', .156, .037, .028, '#8a1c10', .16)
    for x, y in ((-.045, .045), (.015, .038), (.052, .085), (-.02, .095), (-.055, .11)):
        for verso in (1, -1):
            tortellino(m, x * verso, y, .043 * verso, .019)


# ----------------------------------------------------------------- il sabato a funghi
def ciuffo(m, cappello, gambo):
    rng = random.Random(3)
    def tinta(rgb, p):
        v = max(rgb)
        c, base = (gambo, .87) if v > .77 else (cappello, .63)
        return hexa(*(int(c[i:i + 2], 16) / 255 * v / base for i in (1, 3, 5)))
    for x, z, alto in ((0, 0, .125), (-.055, .02, .09), (.05, .03, .1), (.02, -.055, .075), (-.035, -.045, .065)):
        K(m, 'mushroom', (x, 0, z), alto=alto, ry=rng.uniform(0, 360), rz=-x * 140, rx=z * 140, schiaccia=(.85, 1, .85), tinte=tinta)


def fungo_buono(m):
    ciuffo(m, '#d07c18', '#5a3418')                     # arancio, gambo di velluto scuro


def fungo_cattivo(m):
    ciuffo(m, '#e0c828', '#98a838')                     # zolfo sopra, verde sotto


def cestino_funghi(m):
    Cil(m, 'legno', '#6a4420', 0, 0, 0, .018, .125, 16)
    for k in range(7):                                   # il giro di vimini, aperto sopra
        y, r = .025 + .024 * k, .132 + .006 * k
        for i in range(16):
            a, b = i * TAU / 16, (i + 1) * TAU / 16
            Tu(m, 'legno', ('#a8762e', '#8a5c24')[(i + k) % 2], (r * math.cos(a), y, r * math.sin(a)), (r * math.cos(b), y, r * math.sin(b)), .013 if k < 6 else .017, 6)
    for i in range(12):
        a, b = i * math.pi / 12, (i + 1) * math.pi / 12
        Tu(m, 'legno', '#6a4420', (-.172 * math.cos(a), .17 + .15 * math.sin(a), 0), (-.172 * math.cos(b), .17 + .15 * math.sin(b), 0), .012, 6)


# ----------------------------------------------------------------- cassette, cartoni e mobili della bottega
def cassetta(m, w=.5, d=.36, h=.2, legno='#a8814c'):
    """Cassetta di legno a doghe, aperta."""
    B(m, 'legno', legno, -w / 2, 0, -d / 2, w / 2, .018, d / 2)
    for sx in (-1, 1):
        for sz in (-1, 1):
            B(m, 'legno', '#70522a', sx * (w / 2 - .035), .018, sz * (d / 2 - .035), sx * w / 2, h, sz * d / 2)
    for y in (.028, h - .065):
        for s_ in (-1, 1):
            B(m, 'legno', legno, -w / 2 + .03, y, s_ * (d / 2 - .014), w / 2 - .03, y + .055, s_ * (d / 2 - .001))
            B(m, 'legno', legno, s_ * (w / 2 - .014), y, -d / 2 + .03, s_ * (w / 2 - .001), y + .055, d / 2 - .03)


def mucchio(m, pezzo, alto, nx, nz, y, tinte, w=.46, d=.32, seme=1, **kw):
    rng = random.Random(seme)
    for i in range(nx):
        for j in range(nz):
            K(m, pezzo, (-w / 2 + (i + .5) * w / nx, y + rng.uniform(0, .015), -d / 2 + (j + .5) * d / nz),
              alto=alto, ry=rng.uniform(0, 360), tinte=tinte, **kw)


def cassetta_arance(m):
    cassetta(m)
    mucchio(m, 'orange', .095, 5, 3, .05, {'arancio': '#d8741a', 'giallo': '#d8741a'})
    mucchio(m, 'orange', .095, 3, 2, .12, {'arancio': '#d8741a', 'giallo': '#d8741a'}, w=.3, d=.2, seme=2)


def cassetta_cavoli(m):
    cassetta(m)
    mucchio(m, 'cabbage', .14, 3, 2, .07, {'verde': '#6a8a44'}, seme=4)


def cassetta_carote(m):
    cassetta(m, h=.16)
    rng = random.Random(5)
    for k in range(14):
        K(m, 'carrot', (rng.uniform(-.09, .09), .025 + .011 * (k % 6), rng.uniform(-.1, .1)), lung=.24, rz=90,
          ry=90 + rng.uniform(-20, 20), tinte={'arancio': '#c86418', 'rosso': '#b0520e', 'verde': '#4a6a2a'})


def cassa_bottiglie(m):
    R = '#8c2a20'
    B(m, 'liscio', R, -.22, 0, -.16, .22, .03, .16)
    for y in (.03, .15):
        for z in (-1, 1):
            B(m, 'liscio', R, -.22, y, z * .145, .22, y + .045, z * .16)
            B(m, 'liscio', R, z * .205, y, -.145, z * .22, y + .045, .145)
    for x in (-.22, -.077, .062, .205):
        for z in (-.16, .145):
            B(m, 'liscio', R, x, .075, z, x + .015, .15, z + .015)
    for i in range(4):
        for j in range(3):
            x, z = -.15 + .1 * i, -.095 + .095 * j
            Cil(m, 'vetro', '#244a2c', x, z, .03, .2, .036, 10)
            Cil(m, 'vetro', '#244a2c', x, z, .2, .235, .036, 10, r1=.014)
            Cil(m, 'vetro', '#244a2c', x, z, .235, .285, .013, 8)
            Cil(m, 'liscio', '#c8a830', x, z, .285, .296, .016, 8)


def cartone_chiuso(m):
    B(m, 'cartone', '#b08a5a', -.27, 0, -.2, .27, .34, .2)
    B(m, 'liscio', '#d0b078', -.035, .3398, -.202, .035, .342, .202)       # nastro da pacchi
    for z in (-1, 1):
        B(m, 'liscio', '#d0b078', -.035, .26, z * .2, .035, .34, z * .2015)
    B(m, 'liscio', '#7a5a34', -.27, .34, -.002, -.036, .3405, .002)        # le due falde
    B(m, 'liscio', '#7a5a34', .036, .34, -.002, .27, .3405, .002)
    scritta2(m, 'PASTA SOLE', .13, .2, .05, '#6a2418', .42)


def espositore_frutta(m):
    K(m, MERCATO + 'display-fruit', lung=.75, tinte={'rosso': '#a02c1c', 'arancio': '#8a6036', 'verde': '#4a6a2a'})


def espositore_pane(m):
    def tinta(rgb, p):
        if max(rgb) > .82 and s_(rgb) > .28 and p[1] > .24 and -.11 < p[2] < .16:
            return '#c08438'                           # le pagnotte
        if s_(rgb) > .28 and classe(rgb) in ('arancio', 'rosso'):
            return '#8a6036' if max(rgb) > .8 else '#70481e'
        return '#4a3420' if classe(rgb) != 'chiaro' or max(rgb) < .98 else '#e4dcc4'
    K(m, MERCATO + 'display-bread', lung=.8, tinte=tinta)


def frigo_bibite(m):
    def tinta(rgb, p):
        v = max(rgb)
        if v > .84 and s_(rgb) < .11:
            return '#48606a' if p[2] > -.11 else '#d8d0b8'       # i vetri delle due ante
        if p[2] > -.11 and v > .58:
            return '#b8b4a8'                           # i telai
        return '#e4dcc4' if v > .55 else '#4a4640' if v < .3 else '#c8c0a8'
    K(m, MERCATO + 'freezers-standing', lung=.95, schiaccia=(1, 1.9, 1.15), tinte=tinta)
    B(m, 'liscio', '#8a2418', -.4, 1.49, .268, .4, 1.6, .28)
    nt.scritta(m, 'BIBITE', 0, 1.515, .2815, .065, '#f0e8d0', .006)


NOMI = ['pane_forno', 'uova_paese', 'mortadella', 'prosciutto', 'formaggio_malga', 'castagne', 'farina', 'latte', 'patatine', 'brodo_dadi',
        'cracker', 'zucchero', 'lievito', 'merendine', 'biscotti', 'cacao', 'sigarette', 'sigari', 'carne_paese', 'ortaggi', 'erbe',
        'piatto_vuoto', 'piatto_pane', 'piatto_maccheroni', 'piatto_stocco', 'piatto_cicoria', 'piatto_nacatole', 'piatto_zeppole', 'piatto_sugo',
        'pentola_sugo', 'pagnotta', 'fetta_pane', 'fetta_prosciutto', 'fetta_mortadella', 'fetta_formaggio', 'salame', 'formaggio',
        'tazza_latte', 'bicchiere_vino', 'bottiglia_vino', 'frutta', 'arancia',
        'lasagne', 'tortellini', 'fungo_buono', 'fungo_cattivo', 'cestino_funghi', 'cassetta_arance', 'cassetta_cavoli', 'cassetta_carote',
        'cassa_bottiglie', 'cartone_chiuso', 'espositore_frutta', 'espositore_pane', 'frigo_bibite']
MOBILI = {'cassetta_arance', 'cassetta_cavoli', 'cassetta_carote', 'cassa_bottiglie', 'cartone_chiuso', 'espositore_frutta', 'espositore_pane',
          'frigo_bibite', 'cestino_funghi'}


# ----------------------------------------------------------------- scrittura
def meta(f, modello):
    """Il .meta accanto a f, con le impostazioni di un vicino e un guid nuovo (se c'e' gia', resta)."""
    dest = f.with_name(f.name + '.meta')
    if not dest.exists():
        testo = re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, modello.read_text(encoding='utf-8'), count=1)
        dest.write_text(testo, encoding='utf-8', newline='\n')


def main():
    vicini = USCITA.parent / 'prodotti'
    (USCITA / 'texture').mkdir(parents=True, exist_ok=True)
    meta(USCITA, USCITA.parent / 'prodotti.meta')
    meta(USCITA / 'texture', USCITA.parent / 'prodotti.meta')
    usate = set()
    for nome in NOMI:
        m = Mod(nome)
        {'carne_paese': salsicce}.get(nome, globals().get(nome))(m)
        punti = pv.scrivi(nome, USCITA)
        # centrato e appoggiato: si sposta tutto in un colpo
        righe = (USCITA / (nome + '.obj')).read_text().splitlines()
        lo = [min(p[i] for p in punti) for i in range(3)]
        hi = [max(p[i] for p in punti) for i in range(3)]
        off = ((lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2)
        # coordinate Unity (come natale.py, se no le scritte escono a specchio): nel file x e' cambiata di segno e le facce rigirate
        def riga(r):
            p = r.split()
            if p[0] == 'v':
                x, y, z = (round(float(q) - o, 4) for q, o in zip(p[1:], off))
                return 'v {:g} {:g} {:g}'.format(-x, y, z)
            return ' '.join(['f'] + p[:0:-1]) if p[0] == 'f' else r
        righe = [riga(r) for r in righe]
        righe[0] = '# {} - dal Food Kit di Kenney (CC0), 1 unita = 1 metro, base a y=0'.format(nome)
        (USCITA / (nome + '.obj')).write_text('\n'.join(righe) + '\n', newline='\n')
        d = [hi[i] - lo[i] for i in range(3)]
        assert nome in MOBILI or d[0] <= .36 and d[1] <= .32 and d[2] <= .3, (nome, d)     # sta sui ripiani e sulla tavola
        meta(USCITA / (nome + '.obj'), vicini / 'pane_forno.obj.meta')
        meta(USCITA / (nome + '.mtl'), vicini / 'pane_forno.mtl.meta')
        usate |= {r.split('/')[-1] for r in (USCITA / (nome + '.mtl')).read_text().split() if r.startswith('texture/')}
        print('{:18s} {:.3f} x {:.3f} x {:.3f} m'.format(nome, *d))
    for t in sorted(usate):
        shutil.copy(vicini / 'texture' / t if (vicini / 'texture' / t).exists() else RADICE / 'design' / 'modelli-3d' / 'obj_v3' / 'texture' / t, USCITA / 'texture' / t)
        meta(USCITA / 'texture' / t, vicini / 'texture' / 'legno.png.meta')


if __name__ == '__main__':
    main()
