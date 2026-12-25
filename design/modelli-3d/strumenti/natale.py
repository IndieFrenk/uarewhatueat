#!/usr/bin/env python3
"""v5: il Natale 1996 (decorazioni, neve, tavola di casa con le ricette di Anna, cibo industriale, prologo) e i 4 prodotti di Natale.

Uso: python natale.py [--check]  ->  design/modelli-3d/obj_v5/natale{,/tavola}, obj_v5/prologo + natale.json,
     copia (con i .meta) in Assets/Resources/Models/v5/. --check: compenetrazioni della tavola apparecchiata (serve numpy).
Coordinate come gli interni (Unity, senza specchio): metri, y su, fronte +z (le scritte si leggono da +z), origine al centro della base
(eccezioni in natale.json, campo "pivot").
Le foto sono oggetti separati (foto*, UV 0..1) a cui Unity assegna la texture.
"""
import json
import math
import random
import shutil
import sys

CHECK = '--check' in sys.argv
if CHECK:
    import controlla_bar as cb          # registra ogni Mod.add come solido convesso
import interni_paese as ip
import interni_v5 as iv
import macello
import prodotti_v5 as pv
from genera import _orienta
from geo import REG, Mod, conta_tri, tutte_le_parti
from interni_v5 import B, Cil, Sf, Tu

RADICE = iv.RADICE
UNITY = RADICE.parents[1] / 'Assets' / 'Resources' / 'Models' / 'v5'
MODELLI = {}   # nome -> (sottocartella, Mod, quads, pivot)
TAU = math.tau


def modello(cartella, nome, pivot='centro della base'):
    m = Mod(nome)
    MODELLI[nome] = (cartella, m, [], pivot)
    return m


def foto(nome, quad, cx, y0, z, w, h):
    """Quad foto rivolto a +z: bl/br visti da chi guarda."""
    MODELLI[nome][2].append((quad, [(cx + w / 2, y0, z), (cx - w / 2, y0, z), (cx - w / 2, y0 + h, z), (cx + w / 2, y0 + h, z)]))


# ----------------------------------------------------------------- aiutanti
TRATTI = dict(ip.TRATTI)
TRATTI.update({'B': '00-04-14-23-12-02 12-21-10-00', 'K': '00-04 24-02-20', 'Z': '04-24-00-20', 'Q': '00-04-24-20-00 11-20',
               '0': '00-04-24-20-00', '1': '03-14-10', '2': '04-24-22-02-00-20', '3': '04-24-20-00 12-22', '4': '04-02-22 24-20',
               '5': '24-04-02-22-20-00', '6': '24-04-00-20-22-02', '7': '04-24-10', '8': '00-04-24-20-00 02-22', '9': '22-02-04-24-20-00',
               '.': '10-11', '-': '02-22', "'": '14-13'})


def scritta(m, testo, cx, y, z, alto, tinta, spess=None):
    """Lettere a tratti sul piano z, rivolte a +z (si leggono da +z), centrate in cx, base y."""
    passo, s = alto * .68, spess or alto * .06
    x = -(len(testo) * passo - alto * .28) / 2
    for ch in testo:
        for tratto in TRATTI[ch].split():
            pts = [(x + int(q[0]) * alto * .2, y + int(q[1]) * alto * .25) for q in tratto.split('-')]
            for (u0, v0), (u1, v1) in zip(pts, pts[1:]):
                ln = math.hypot(u1 - u0, v1 - v0) or 1
                du, dv = (u1 - u0) / ln * s, (v1 - v0) / ln * s
                q = [(cx - u, v, z) for u, v in ((u0 - du + dv, v0 - dv - du), (u1 + du + dv, v1 + dv - du),
                                                 (u1 + du - dv, v1 + dv + du), (u0 - du - dv, v0 - dv + du))]
                a, b, c = q[0], q[1], q[2]
                verso = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
                m.add('liscio', tinta, q if verso > 0 else q[::-1], [(0, 1, 2), (0, 2, 3)])
        x += passo


def poli(m, mat, tinta, pts, z0, z1, e=0):
    """Poligono convesso (x, y) estruso lungo z."""
    n = len(pts)
    v = [(x, y, z0) for x, y in pts] + [(x, y, z1) for x, y in pts]
    tri = []
    for i in range(1, n - 1):
        tri += [(0, i, i + 1), (n, n + i, n + i + 1)]
    for i in range(n):
        j = (i + 1) % n
        tri += [(i, j, n + j), (i, n + j, n + i)]
    m.add(mat, tinta, v, _orienta(v, tri), e=e)


def disco(m, mat, tinta, x, y, z, rx, rz, n=10):
    """Superficie piana orizzontale (impronte, sughi)."""
    v = [(x, y, z)] + [(x + rx * math.cos(i * TAU / n), y, z + rz * math.sin(i * TAU / n)) for i in range(n)]
    m.add(mat, tinta, v, [(0, 1 + (i + 1) % n, 1 + i) for i in range(n)])


def catena(m, mat, tinta, pts, r, n=5, e=0):
    for a, b in zip(pts, pts[1:]):
        Tu(m, mat, tinta, a, b, r, n, e=e)


def anello(m, mat, tinta, cx, cy, cz, R, r, seg=16, n=5, piano='xy'):
    p = lambda a: (cx + R * math.cos(a), cy + R * math.sin(a), cz) if piano == 'xy' else (cx + R * math.cos(a), cy, cz + R * math.sin(a))
    catena(m, mat, tinta, [p(i * TAU / seg) for i in range(seg + 1)], r, n)


def bacca(m, tinta, x, y, z, r, e=0, mat='liscio'):
    Sf(m, mat, tinta, x, y, z, r, r, r, 5, 3, e=e)


def lampadina(m, x, y, z, tinta, r=.02, accesa=True):
    """Ottaedro: 8 triangoli."""
    v = [(x + r * .7, y, z), (x - r * .7, y, z), (x, y + r, z), (x, y - r, z), (x, y, z + r * .7), (x, y, z - r * .7)]
    tri = [(a, b, c) for a in (0, 1) for b in (2, 3) for c in (4, 5)]
    m.add('liscio' if accesa else 'vetro', tinta, v, _orienta(v, tri), e=2 if accesa else 0)


COLORI = ['#ff3a2a', '#ffc020', '#30d060', '#3090ff', '#ff60c0']


# ================================================================= casa e paese
def cornice(nome, w, h, telaio, filetto, vecchia=False):
    """Cornice da mobile con piede dietro e quad separato per la foto (nome del quad = nome del modello senza 'foto_' + _immagine)."""
    m = modello('natale' if nome == 'foto_giulia' else 'natale/tavola', nome)
    b = .024 if not vecchia else .034
    for x0, y0, x1, y1 in ((-w / 2, 0, w / 2, b), (-w / 2, h - b, w / 2, h), (-w / 2, b, -w / 2 + b, h - b), (w / 2 - b, b, w / 2, h - b)):
        B(m, 'legno', telaio, x0, y0, -.012, x1, y1, .012)
    B(m, 'cartone', '#e9e0c8', -w / 2 + b, b, -.006, w / 2 - b, h - b, .002)
    for x0, y0, x1, y1 in ((-w / 2 + b, b, w / 2 - b, b + .006), (-w / 2 + b, h - b - .006, w / 2 - b, h - b),
                           (-w / 2 + b, b + .006, -w / 2 + b + .006, h - b - .006), (w / 2 - b - .006, b + .006, w / 2 - b, h - b - .006)):
        B(m, 'metallo', filetto, x0, y0, .002, x1, y1, .009)
    if vecchia:
        for x in (-w / 2 + b / 2, w / 2 - b / 2):
            for y in (b / 2, h - b / 2):
                Sf(m, 'metallo', filetto, x, y, .013, .012, .012, .006, 6, 3)
    Tu(m, 'legno', telaio, (0, h * .6, -.012), (0, .006, -h * .42), .008, 5)
    foto(nome, 'foto_' + nome.split('_')[1] + '_immagine', 0, b + .014, .006, w - 2 * b - .028, h - 2 * b - .028)


def albero():
    m, rng = modello('natale', 'albero'), random.Random(5)
    Cil(m, 'cemento', '#9a4a30', 0, 0, 0, .26, .16, 14, r1=.21)
    Cil(m, 'cemento', '#a85438', 0, 0, .24, .29, .23, 14)
    Cil(m, 'terra', '#3a2a1c', 0, 0, .29, .295, .2, 10)
    Cil(m, 'corteccia', '#4a3320', 0, 0, .29, 1.62, .035, 7, r1=.012)
    rami = []
    for piano, (y, L, n) in enumerate(((.48, .55, 9), (.68, .48, 8), (.88, .4, 8), (1.08, .32, 7), (1.28, .23, 6), (1.46, .14, 5))):
        for k in range(n):
            if (piano, k) in ((1, 3), (2, 6), (0, 5)):          # spelacchiato: mancano dei rami
                continue
            a = k * TAU / n + piano * .5 + rng.uniform(-.15, .15)
            l = L * rng.uniform(.75, 1.08)
            c, s = math.cos(a), math.sin(a)
            p0, p1 = (0, y + .07, 0), (l * c, y - .05 + rng.uniform(-.03, .03), l * s)
            Tu(m, 'corteccia', '#4a3320', p0, p1, .011, 4, r1=.004)
            verde = rng.choice(['#2c5a30', '#356a36', '#24502c'])
            for j, t in enumerate((.42, .66, .9)):
                q = [p0[i] + (p1[i] - p0[i]) * t for i in range(3)]
                largo = (.095 - .015 * j) * min(1, L / .3)
                for lato in (-1, 1):
                    punta = (q[0] + c * .07 - s * lato * largo, q[1] - .035, q[2] + s * .07 + c * lato * largo)
                    Tu(m, 'aghi', verde, tuple(q), punta, .042, 3, r1=.002)
            Tu(m, 'aghi', verde, p1, (p1[0] + c * .07, p1[1] + .012, p1[2] + s * .07), .022, 4, r1=.002)
            rami.append(p1)
    for i, p in enumerate(rami[::2]):
        t = ['#c8242a', '#d8a828', '#2a5ab8', '#b8bcc4'][i % 4]
        x, z = p[0] * .93, p[2] * .93
        Tu(m, 'metallo', '#c9a227', (x, p[1], z), (x, p[1] - .035, z), .002, 3)
        Sf(m, 'metallo', t, x, p[1] - .068, z, .033, .033, .033, 7, 4)
    for i in range(46):
        t = i / 46
        a, y = t * TAU * 5, .46 + t * 1.08
        r = .5 * (1 - t) + .07
        lampadina(m, r * math.cos(a), y, r * math.sin(a), COLORI[i % 5], .019, i % 13 != 7)
    for i in range(5):                                          # puntale a stella
        a = math.pi / 2 + i * TAU / 5
        poli(m, 'metallo', '#f0c030', [(.09 * math.cos(a), 1.69 + .09 * math.sin(a)), (.036 * math.cos(a + .63), 1.69 + .036 * math.sin(a + .63)),
                                       (0, 1.69), (.036 * math.cos(a - .63), 1.69 + .036 * math.sin(a - .63))], -.012 - i * .0006, .012 + i * .0006)


def statuina(nome, veste, manto=None, tipo='uomo'):
    """Figura del presepe alta 0,16, fronte +z."""
    m = Mod(nome)
    Cil(m, 'tessuto', veste, 0, 0, 0, .1, .034, 8, r1=.018)
    Sf(m, 'pelle', '#e0ac84', 0, .122, 0, .022, .024, .022, 8, 5)
    for sx in (-1, 1):
        Tu(m, 'tessuto', veste, (sx * .018, .09, 0), (sx * .03, .055, .022), .009, 5)
        bacca(m, '#e0ac84', sx * .03, .052, .024, .008)
    if manto:
        Cil(m, 'tessuto', manto, 0, -.008, .01, .128, .038, 8, r1=.012)
        Sf(m, 'tessuto', manto, 0, .134, -.008, .026, .022, .024, 8, 4)
    if tipo == 'angelo':
        for sx in (-1, 1):
            poli(m, 'liscio', '#f4eeda', [(sx * .012, .075), (sx * .085, .14), (sx * .06, .06), (sx * .02, .05)][::sx], -.034, -.03)
        anello(m, 'metallo', '#f0c030', 0, .16, 0, .018, .003, 10, 4, 'xz')
    if tipo == 're':
        Cil(m, 'metallo', '#f0c030', 0, 0, .14, .165, .018, 8, r1=.022)
    if tipo == 'pastore':
        Tu(m, 'legno', '#7a5230', (.04, 0, .03), (.035, .15, .02), .004, 4)
        Cil(m, 'tessuto', '#4a3222', 0, 0, .138, .15, .03, 8, r1=.014)
    return m


def animale(nome, pelo, scala, corna=False, orecchie=False, lana=False):
    """Bue, asino, pecora: muso verso +x."""
    m = Mod(nome)
    k = scala
    for x in (-.035, .035):
        for z in (-.018, .018):
            Tu(m, 'pelle', '#3a2a20', (x * k, 0, z * k), (x * k, .045 * k, z * k), .007 * k, 5)
    Sf(m, 'tessuto' if lana else 'pelle', pelo, 0, .062 * k, 0, .058 * k, .032 * k, .032 * k, 9, 5)
    Sf(m, 'pelle', '#4a3a30' if lana else pelo, .066 * k, .085 * k, 0, .024 * k, .022 * k, .019 * k, 8, 4)
    for z in (-.014, .014):
        if corna:
            Tu(m, 'liscio', '#e8dcc0', (.062 * k, .1 * k, z * k), (.07 * k, .125 * k, z * 2.2 * k), .005 * k, 4, r1=.001)
        if orecchie:
            Tu(m, 'pelle', pelo, (.058 * k, .1 * k, z * k), (.05 * k, .14 * k, z * 1.5 * k), .006 * k, 4, r1=.002)
    return m


def capanna_nativita(m, figure):
    """Capanna 0,34 x 0,2 centrata in x=z=0 con la Sacra Famiglia, bue e asino; appoggiata a y=0."""
    B(m, 'legno', '#5a3a22', -.17, 0, -.1, .17, .006, .08)
    for x in (-.16, .16):
        for z in (-.09, .05):
            Tu(m, 'corteccia', '#6a4a2a', (x, .006, z), (x, .22, z), .011, 6)
    B(m, 'legno', '#6b4426', -.17, .006, -.105, .17, .2, -.095)
    for s in (-1, 1):
        for i in range(6):
            x0, x1 = s * i * .036, s * (i + 1) * .036
            ip.trave(m, 'legno', ('#c8a050', '#b89040')[i % 2], (x0, .3 - i * .014, -.02), (x1, .3 - (i + 1) * .014, -.02), .19 - (i % 2) * .012, .014)
    B(m, 'legno', '#7a5230', -.028, .02, -.012, .028, .042, .024)
    Sf(m, 'cartone', '#d8b860', 0, .045, .006, .032, .012, .022, 8, 4)
    Sf(m, 'pelle', '#e8b890', .012, .062, .008, .011, .011, .011, 7, 4)
    Sf(m, 'tessuto', '#f4f0e2', -.006, .056, .008, .02, .009, .012, 7, 4)
    m.ins(figure['maria'], -.075, .006, -.005, 40)
    m.ins(figure['giuseppe'], .08, .006, -.01, -40)
    m.ins(figure['bue'], -.085, .006, -.062, -10)
    m.ins(figure['asino'], .085, .006, -.062, 190)
    Sf(m, 'liscio', '#ffd040', 0, .345, -.02, .022, .022, .008, 8, 4, e=2)
    for i in range(3):
        Tu(m, 'liscio', '#ffd040', (0, .345, -.02), (-.06 - i * .02, .37 - i * .018, -.02), .004, 4, r1=.001, e=2)


def figure_presepe():
    return dict(maria=statuina('p_maria', '#c84a4a', '#2a4a9a'), giuseppe=statuina('p_giuseppe', '#6a5a30', '#8a5a2a', 'pastore'),
                bue=animale('p_bue', '#8a5a3a', 1.0, corna=True), asino=animale('p_asino', '#8a8680', .95, orecchie=True),
                pecora=animale('p_pecora', '#ece6d6', .55, lana=True), pastore=statuina('p_pastore', '#5a7a3a', None, 'pastore'),
                pastora=statuina('p_pastora', '#a85a2a', '#d8c8a0'), re1=statuina('p_re1', '#7a2a6a', '#c8a030', 're'),
                re2=statuina('p_re2', '#1a6a5a', '#8a2020', 're'), angelo=statuina('p_angelo', '#f0ece0', None, 'angelo'))


def muschio(m, w, d, rng, n):
    for i in range(n):
        x, z = rng.uniform(-w / 2 + .05, w / 2 - .05), rng.uniform(-d / 2 + .04, d / 2 - .04)
        Sf(m, 'erba', rng.choice(['#4a6a2a', '#5a7a30', '#3e5a26']), x, .028, z, rng.uniform(.03, .065), .012, rng.uniform(.025, .045), 6, 3)


def presepi(f):
    for nome, grande in (('presepe_casa', False), ('presepe_chiesa', True)):
        m, rng = modello('natale', nome), random.Random(8 + grande)
        s = 2.2 if grande else 1.0
        base = Mod(nome + '_scena')
        w, d = 1.1 if grande else .84, .56 if grande else .42
        B(base, 'legno', '#6b4426', -w / 2, 0, -d / 2, w / 2, .022, d / 2)
        muschio(base, w, d, rng, 60 if grande else 30)
        cap = Mod(nome + '_capanna')
        capanna_nativita(cap, f)
        base.ins(cap, 0, .022, -.04)
        for x, z, tipo, rot in ((-.3, .1, 'pastore', 50), (.28, .12, 'pastora', -50)):
            base.ins(f[tipo], x, .032, z, rot)
        for x, z, rot in ((-.22, .14, 20), (-.33, .02, -30), (.2, .15, 160)):
            base.ins(f['pecora'], x, .032, z, rot)
        for x, z, sy in ((-w / 2 + .09, -d / 2 + .08, .1), (w / 2 - .1, -d / 2 + .09, .13)):     # monti di carta
            Cil(base, 'roccia', '#8a7a60', x, z, .02, .02 + sy, .085, 7, r1=.015)
        if grande:
            for x, z, tipo, rot in ((.42, .0, 're1', -70), (.45, .14, 're2', -80), (-.45, .14, 'pastore', 70)):
                base.ins(f[tipo], x, .032, z, rot)
            base.ins(f['angelo'], -.12, .27, -.09)
            Tu(base, 'metallo', '#8a8a8a', (-.12, .2, -.12), (-.12, .29, -.11), .002, 3)
            for x, z, rot in ((-.4, -.1, 0), (-.12, .21, 90), (.1, .22, 200)):
                base.ins(f['pecora'], x, .032, z, rot)
            Cil(base, 'pietra', '#a8a292', .3, -.14, .022, .08, .045, 10)                       # pozzo
            disco(base, 'vetro', '#2a4a6a', .3, .081, -.14, .033, .033)
            for k in range(3):                                                                   # fuoco del bivacco
                Tu(base, 'legno', '#4a2f1a', (-.36 + .025 * math.cos(k * 2.1), .03, .19 + .025 * math.sin(k * 2.1)), (-.36, .055, .19), .006, 4)
            Sf(base, 'liscio', '#ff7a1a', -.36, .058, .19, .016, .024, .016, 6, 4, e=2)
        m.ins(base, 0, 0, 0, 0, s)


def luminaria(L, n_arco, guaste):
    m = modello('natale', 'luminaria_%d' % L, 'centro della linea tra i due attacchi (asse x); l\'arco sale di 1 m')
    h = .9
    y = lambda x: h * (1 - (2 * x / L) ** 2)
    xs = [-L / 2 + i * L / 14 for i in range(15)]
    catena(m, 'gomma', '#1b1b1d', [(x, y(x), 0) for x in xs], .012, 3)
    catena(m, 'gomma', '#1b1b1d', [(x, y(x) * .55 - .28, 0) if abs(x) < L / 2 - .01 else (x, 0, 0) for x in xs], .009, 3)
    for i in range(n_arco):
        x = -L / 2 + (i + .5) * L / n_arco
        lampadina(m, x, y(x) - .06, 0, COLORI[i % 5] if i not in guaste else '#3a4048', .07, i not in guaste)
        if i % 2:
            yy = y(x) * .55 - .28
            lampadina(m, x, yy - .06, 0, '#ffe8a0', .055, i + 1 not in guaste)
    for x in xs[2:-2:2]:
        Tu(m, 'gomma', '#1b1b1d', (x, y(x), 0), (x, y(x) * .55 - .28, 0), .006, 3)
    cy = h * .55                                                                               # stella al centro
    for i in range(8):
        a = i * TAU / 8
        R = .34 if i % 2 == 0 else .2
        Tu(m, 'metallo', '#c9a227', (0, cy, .02), (R * math.cos(a), cy + R * math.sin(a), .02), .008, 3)
        lampadina(m, R * math.cos(a), cy + R * math.sin(a), .02, '#ffd030', .045)
    lampadina(m, 0, cy, .045, '#fff4c0', .07)
    for sx in (-1, 1):
        anello(m, 'metallo', '#6a6e72', sx * (L / 2 + .02), 0, 0, .03, .007, 8, 3)


def stella_cometa():
    m = modello('natale', 'stella_cometa', 'centro della stella')
    for i in range(5):
        a = math.pi / 2 + i * TAU / 5
        pts = [(.22 * math.cos(a), .22 * math.sin(a)), (.09 * math.cos(a + .63), .09 * math.sin(a + .63)), (0, 0), (.09 * math.cos(a - .63), .09 * math.sin(a - .63))]
        poli(m, 'liscio', '#ffd838', pts, -.02 - i * .001, .02 + i * .001, e=2)
    for k, (dy, L) in enumerate(((.14, .85), (0, 1.0), (-.14, .75))):
        pts = [(.14 + L * t, .1 * dy + dy * t - .35 * t * t, 0) for t in (i / 8 for i in range(9))]
        for i, (a, b) in enumerate(zip(pts, pts[1:])):
            Tu(m, 'liscio', '#ffb830', a, b, .03 * (1 - i / 8) + .004, 5, r1=.03 * (1 - (i + 1) / 8) + .004, e=2)
        for p in pts[2::2]:
            lampadina(m, p[0], p[1] + .045, 0, '#fff4c0', .02)


def ghirlanda():
    m, rng = modello('natale', 'ghirlanda', 'centro dell\'anello, retro a z=0'), random.Random(9)
    anello(m, 'corteccia', '#4a3320', 0, 0, .025, .2, .022, 18, 6)
    for i in range(70):
        a = i * TAU / 70
        p = (.2 * math.cos(a), .2 * math.sin(a), .045)
        q = a + 1.6 + rng.uniform(-.7, .7)
        Tu(m, 'aghi', rng.choice(['#2c5a30', '#356a36', '#24502c']), p, (p[0] + .09 * math.cos(q), p[1] + .09 * math.sin(q), .045 + rng.uniform(-.015, .045)), .016, 3, r1=.002)
    for i in range(12):
        a = i * TAU / 12 + .2
        bacca(m, '#c8242a', (.2 + rng.uniform(-.03, .03)) * math.cos(a), (.2 + rng.uniform(-.03, .03)) * math.sin(a), .08, .016)
    fiocco(m, 0, -.2, .09, .09)
    anello(m, 'tessuto', '#b0202a', 0, .24, .01, .04, .006, 10, 4)


def fiocco(m, x, y, z, s, tinta='#b0202a'):
    for sx in (-1, 1):
        poli(m, 'tessuto', tinta, [(x, y), (x + sx * s, y + s * .55), (x + sx * s, y - s * .35)][::sx], z - .008, z + .008)
        poli(m, 'tessuto', tinta, [(x + sx * s * .05, y), (x + sx * s * .75, y - s * 1.2), (x + sx * s * .35, y - s * 1.3)][::sx], z - .006, z + .006)
    Sf(m, 'tessuto', tinta, x, y, z, s * .17, s * .17, .016, 7, 4)


def festone_vetrina():
    m, rng = modello('natale', 'festone_vetrina', 'centro in alto, sul vetro (z=0); largo 2 m'), random.Random(12)
    for campata in (-1, 0):
        pts = [(campata + i / 8, -.24 * 4 * (i / 8) * (1 - i / 8), .05) for i in range(9)]
        catena(m, 'aghi', '#2c5a30', pts, .035, 6)
        for a, b in zip(pts, pts[1:]):
            for _ in range(5):
                t = rng.random()
                p = [a[i] + (b[i] - a[i]) * t for i in range(3)]
                q = rng.uniform(0, TAU)
                Tu(m, 'aghi', '#356a36', tuple(p), (p[0] + .03 * math.cos(q), p[1] + .08 * math.sin(q), p[2] + rng.uniform(-.02, .04)), .014, 3, r1=.002)
        for i, p in enumerate(pts[1:-1]):
            lampadina(m, p[0], p[1] - .05, .09, COLORI[(i + campata) % 5], .022)
    for x in (-1, 0, 1):
        fiocco(m, x, -.01, .1, .08)
        Tu(m, 'metallo', '#c9a227', (x, 0, 0), (x, 0, .05), .008, 5)


def zampognaro():
    """Sagoma di compensato dipinta, con piede."""
    m = modello('natale', 'zampognaro')
    B(m, 'legno', '#6b4426', -.34, 0, -.2, .34, .04, .2)
    for sx in (-1, 1):
        poli(m, 'legno', '#3a2416', [(sx * .05, .04), (sx * .17, .04), (sx * .13, .46), (sx * .04, .46)][::sx], -.012, .012)
        B(m, 'pelle', '#4a3020', sx * .04, .04, .012, sx * .19, .1, .03)
        for y in (.14, .22, .3):
            ip.trave(m, 'tessuto', '#e8dcc0', (sx * .055, y, .016), (sx * .15, y + .04, .016), .012, .006)
    poli(m, 'tessuto', '#5a3a24', [(-.28, .4), (.28, .4), (.17, 1.16), (-.17, 1.16)], -.016, .016)          # mantello
    poli(m, 'tessuto', '#7a2a22', [(-.11, .5), (.11, .5), (.09, 1.12), (-.09, 1.12)], .016, .024)
    Sf(m, 'pelle', '#d8a078', 0, 1.27, 0, .11, .12, .03, 10, 6)
    Sf(m, 'capelli', '#c8c4bc', 0, 1.2, .028, .085, .065, .018, 9, 4)                                       # barba
    for x in (-.035, .035):
        bacca(m, '#22201c', x, 1.29, .03, .011)
    poli(m, 'tessuto', '#2a3a2a', [(-.22, 1.33), (.22, 1.33), (.19, 1.38), (-.19, 1.38)], -.03, .045)        # cappellaccio
    poli(m, 'tessuto', '#2a3a2a', [(-.12, 1.38), (.12, 1.38), (.04, 1.62), (-.05, 1.6)], -.025, .035)
    Sf(m, 'pelle', '#b89870', .06, .82, .07, .17, .2, .05, 12, 7)                                           # otre
    for a, b, r in (((.02, .98, .09), (-.05, 1.19, .07), .014), ((.1, .66, .1), (.2, .27, .1), .022), ((.01, .68, .1), (-.02, .3, .1), .018),
                    ((.15, .72, .1), (.3, .42, .1), .016)):
        Tu(m, 'legno', '#7a4a22', a, b, r, 7)
        Sf(m, 'legno', '#3a2416', *b, r * 1.6, r * 1.2, r * 1.6, 7, 4)
    for a, mano in (((-.14, 1.07, .03), (-.03, .72, .13)), ((.15, 1.07, .03), (.09, .56, .13))):
        Tu(m, 'tessuto', '#5a3a24', a, mano, .038, 7, r1=.026)
        bacca(m, '#d8a078', *mano, .032)
    Tu(m, 'legno', '#6b4426', (0, .7, -.02), (0, .03, -.19), .016, 6)


def pupazzo_neve():
    m = modello('natale', 'pupazzo_neve')
    for y, r in ((.27, .3), (.66, .22), (.97, .15)):
        Sf(m, 'intonaco', '#eef2f6', 0, y, 0, r, r * .93, r, 14, 9)
    for x in (-.055, .055):
        bacca(m, '#1b1b1d', x, 1.01, .135, .022)
    Tu(m, 'liscio', '#e8701a', (0, .97, .14), (0, .96, .28), .028, 8, r1=.003)
    for i, x in enumerate((-.06, -.03, 0, .03, .06)):
        bacca(m, '#1b1b1d', x, .915 - .012 * (2 - abs(i - 2)), .135, .011)
    for y in (.56, .68, .77):
        bacca(m, '#1b1b1d', 0, y, math.sqrt(max(.22 ** 2 - (y - .66) ** 2, 0)) + .008, .022)
    anello(m, 'tessuto', '#b0202a', 0, .845, 0, .12, .035, 14, 6, 'xz')
    B(m, 'tessuto', '#b0202a', .04, .62, .2, .11, .84, .235)
    Cil(m, 'tessuto', '#2a2a30', 0, 0, 1.09, 1.11, .17, 14)
    Cil(m, 'tessuto', '#2a2a30', 0, 0, 1.11, 1.28, .11, 14, r1=.095)
    Cil(m, 'tessuto', '#b0202a', 0, 0, 1.115, 1.15, .112, 14, r1=.109)
    for sx in (-1, 1):
        Tu(m, 'corteccia', '#4a3320', (sx * .19, .72, 0), (sx * .5, .9, .03), .016, 6, r1=.008)
        Tu(m, 'corteccia', '#4a3320', (sx * .4, .843, .018), (sx * .45, .99, .02), .008, 4, r1=.003)


def slitta():
    m = modello('natale', 'slitta')
    for x in (-.2, .2):
        pts = [(x, .03, -.42), (x, .02, .3), (x, .06, .42), (x, .14, .48), (x, .22, .46), (x, .25, .39)]
        catena(m, 'metallo', '#6a6e72', pts, .016, 7)
        for z in (-.3, .0, .26):
            Tu(m, 'legno', '#7a4a22', (x, .03, z), (x, .19, z), .016, 6)
        B(m, 'legno', '#8a5a2a', x - .022, .19, -.4, x + .022, .215, .36)
    for i in range(6):
        z = -.37 + i * .128
        B(m, 'legno', ('#a8743f', '#96683c')[i % 2], -.24, .215, z, .24, .236, z + .105)
    catena(m, 'tessuto', '#b0202a', [(-.2, .06, .42), (-.1, .01, .62), (.08, .008, .66), (.2, .06, .42)], .008, 5)


def pacchi():
    m = modello('natale', 'pacchi')
    for x, z, w, h, d, t, n in ((-.14, 0, .3, .2, .26, '#b0202a', '#e8c030'), (.17, .05, .24, .3, .22, '#1a6a3a', '#e8e4d4'),
                                (.04, .27, .2, .12, .16, '#2a4a9a', '#e8c030'), (-.14, -.01, .2, .14, .18, '#d8a828', '#b0202a')):
        y = .2 if (x, z) == (-.14, -.01) else 0
        B(m, 'cartone', t, x - w / 2, y, z - d / 2, x + w / 2, y + h, z + d / 2)
        B(m, 'tessuto', n, x - .018, y + .001, z - d / 2 - .003, x + .018, y + h + .003, z + d / 2 + .003)
        B(m, 'tessuto', n, x - w / 2 - .0015, y + .002, z - .018, x + w / 2 + .0015, y + h + .0015, z + .018)
        if y or x > -.1:
            for sx in (-1, 1):
                anello(m, 'tessuto', n, x + sx * .032, y + h + .022, z, .028, .007, 9, 4)


def cassetta_letterina():
    m = modello('natale', 'cassetta_letterina')
    B(m, 'pietra', '#8a8578', -.14, 0, -.12, .14, .06, .12)
    Cil(m, 'legno', '#6b4426', 0, 0, .06, .7, .035, 10)
    B(m, 'liscio', '#b8202a', -.2, .7, -.13, .2, 1.14, .13)
    poli(m, 'liscio', '#eef2f6', [(-.23, 1.14), (.23, 1.14), (.16, 1.21), (0, 1.24), (-.16, 1.21)], -.15, .15)   # neve sul tettuccio
    B(m, 'liscio', '#140c0c', -.12, 1.03, .13, .12, 1.06, .133)
    B(m, 'metallo', '#c9a227', -.13, 1.063, .13, .13, 1.08, .15)
    B(m, 'cartone', '#f4f0e2', -.175, .84, .13, .175, .96, .134)
    scritta(m, 'LETTERINE', 0, .87, .135, .055, '#8a1c1c')
    poli(m, 'liscio', '#f4f0e2', [(-.06, .73), (.06, .73), (.06, .8), (-.06, .8)], .13, .134)
    catena(m, 'liscio', '#8a1c1c', [(-.06, .8, .136), (0, .76, .136), (.06, .8, .136)], .003, 3)


def manifesto_novena():
    m = modello('natale', 'manifesto_novena', 'centro in basso, retro a z=0 (parete)')
    B(m, 'liscio', '#efe6cc', -.34, 0, 0, .34, 1.0, .006)
    for x0, y0, x1, y1 in ((-.31, .03, .31, .042), (-.31, .958, .31, .97), (-.31, .042, -.298, .958), (.298, .042, .31, .958)):
        B(m, 'liscio', '#8a1c1c', x0, y0, .006, x1, y1, .008)
    z = .0075
    scritta(m, 'NOVENA', 0, .83, z, .11, '#8a1c1c')
    scritta(m, 'DI NATALE', 0, .73, z, .065, '#1c2230')
    scritta(m, 'OGNI SERA ALLE 18', 0, .65, z, .042, '#1c2230')
    for i, g in enumerate(range(16, 25)):
        x, y = .17 - (i % 3) * .17, .5 - (i // 3) * .11        # si legge da sinistra (x alta) a destra
        anello(m, 'liscio', '#8a1c1c', x, y + .03, z, .05, .003, 14, 3)
        scritta(m, str(g), x, y + .008, z, .046, '#1c2230')
    scritta(m, 'IL 24 A MEZZANOTTE', 0, .17, z, .04, '#8a1c1c')
    scritta(m, 'CHIESA MADRE', 0, .09, z, .042, '#1c2230')
    for x in (-.29, .29):
        Sf(m, 'metallo', '#8d9499', x, .935, .009, .012, .012, .006, 6, 3)


# ----------------------------------------------------------------- neve
def coltre(m, w, d, h, seed, nx, nz, orlo=0.0, tinta='#eef2f6'):
    """Cumulo: griglia con bordo a quota 'orlo' (fianchi chiusi fino a y=0 se orlo > 0)."""
    rng = random.Random(seed)
    v = []
    for j in range(nz + 1):
        for i in range(nx + 1):
            u, t = i / nx, j / nz
            e = min(1, math.sin(math.pi * u) * 2.2) * min(1, math.sin(math.pi * t) * 2.2)
            y = orlo * (.7 + .6 * rng.random()) + h * max(e, 0) * (.55 + .45 * rng.random()) if (orlo or e > 1e-6) else 0
            inner = 0 < i < nx and 0 < j < nz
            v.append((-w / 2 + w * u + (rng.uniform(-.25, .25) * w / nx if inner else 0), y,
                      -d / 2 + d * t + (rng.uniform(-.25, .25) * d / nz if inner else rng.uniform(-.1, .1) * d / nz)))
    tri = []
    for j in range(nz):
        for i in range(nx):
            a = j * (nx + 1) + i
            tri += [(a, a + nx + 2, a + 1), (a, a + nx + 1, a + nx + 2)]
    m.add('intonaco', tinta, v, tri)
    if orlo:
        giro = [i for i in range(nx + 1)] + [j * (nx + 1) + nx for j in range(1, nz + 1)] + [nz * (nx + 1) + i for i in range(nx - 1, -1, -1)] + [j * (nx + 1) for j in range(nz - 1, 0, -1)]
        for a, b in zip(giro, giro[1:] + giro[:1]):
            p, q = v[a], v[b]
            m.add('intonaco', '#d8e0ea', [p, q, (q[0], 0, q[2]), (p[0], 0, p[2])], [(0, 1, 2), (0, 2, 3)])


def neve():
    coltre(modello('natale', 'cumulo_bordo'), 2.0, .55, .16, 21, 16, 6)
    coltre(modello('natale', 'cumulo_davanzale'), 1.0, .18, .065, 22, 10, 4)
    coltre(modello('natale', 'coltre_tetto_1', 'centro della base: ruotare sulla falda'), 2.0, 2.0, .06, 23, 8, 8, .045)
    coltre(modello('natale', 'coltre_tetto_2', 'centro della base: ruotare sulla falda'), 3.0, 2.0, .075, 24, 12, 8, .045)
    m = modello('natale', 'coltre_tetto_3', 'centro della base, gronda con ghiaccioli a +z')
    coltre(m, 3.0, .5, .09, 25, 14, 3, .06)
    rng = random.Random(26)
    for i in range(34):
        x, l = -1.45 + i * .088 + rng.uniform(-.02, .02), rng.uniform(.05, .2)
        Tu(m, 'vetro', '#cfe4f4', (x, .005, .235), (x, -l, .235), .012, 4, r1=.001)
    for nome, lung, larg in (('impronta_bambina', .17, .065), ('impronta_adulto', .29, .11)):
        for lato, sx in (('sx', 1), ('dx', -1)):
            m = modello('natale', '%s_%s' % (nome, lato), 'centro dell\'impronta a terra, punta verso +z')
            disco(m, 'liscio', '#a9b8cc', sx * larg * .06, .004, lung * .16, larg / 2, lung * .32, 12)
            disco(m, 'liscio', '#a9b8cc', -sx * larg * .02, .004, -lung * .31, larg * .4, lung * .19, 10)


# ================================================================= tavola
LEGNO = '#6b4426'


def stoviglia(m, r, tinta='#f2eee2', bordo='#2a5a8a', fondo=False):
    Cil(m, 'liscio', tinta, 0, 0, 0, .008, r * .62, 20, r1=r * .72)
    Cil(m, 'liscio', tinta, 0, 0, .008, .018 if not fondo else .03, r * .72, 20, r1=r)
    top = .0185 if not fondo else .0305
    anello(m, 'liscio', bordo, 0, top, 0, r * .91, .0022, 20, 3, 'xz')
    return top


def bicchiere(m, x, y, z, vino=True):
    Cil(m, 'vetro', '#cfe0e4', x, z, y, y + .006, .028, 10)
    Cil(m, 'vetro', '#cfe0e4', x, z, y + .006, y + .085, .024, 10, r1=.033)
    if vino:
        disco(m, 'liscio', '#6a1420', x, y + .0855, z, .028, .028)


def posate(m, x, y, z, rot):
    c, s = math.cos(rot), math.sin(rot)
    for d, lama in ((-.165, False), (.165, True)):
        p = lambda u, v: (x + u * c + v * s, y + .004, z - u * s + v * c)
        Tu(m, 'metallo', '#c8ccd0', p(d, -.09), p(d, .03), .0035, 5)
        if lama:
            Tu(m, 'metallo', '#dde0e4', p(d, .03), p(d, .09), .007, 4, r1=.003)
        else:
            for k in (-.008, 0, .008):
                Tu(m, 'metallo', '#c8ccd0', p(d, .03), p(d + k, .09), .0022, 3)


def candela_tavola(m, x, y, z):
    Cil(m, 'metallo', '#c9a227', x, z, y, y + .012, .045, 12)
    Cil(m, 'metallo', '#c9a227', x, z, y + .012, y + .05, .016, 10)
    Cil(m, 'liscio', '#c8242a', x, z, y + .05, y + .22, .014, 10)
    Cil(m, 'liscio', '#ffb040', x, z, y + .225, y + .265, .008, 6, r1=.001, e=2)


def piano_apparecchiato(m, x0, x1, d):
    """Piano di legno con tovaglia ricamata (greca rossa e rombi) da x0 a x1, profondo d. Superficie a y=0,786."""
    B(m, 'legno', LEGNO, x0 + .02, .73, -d / 2 + .02, x1 - .02, .77, d / 2 - .02)
    B(m, 'intonaco', '#f1ead8', x0, .77, -d / 2 - .012, x1, .786, d / 2 + .012)
    for s in (-1, 1):
        a, b = sorted((s * (d / 2 + .012), s * (d / 2 + .002)))
        B(m, 'intonaco', '#f1ead8', x0, .56, a, x1, .77, b)
        z = s * (d / 2 + .0135)
        for y in (.585, .655):
            B(m, 'tessuto', '#a8262e', x0 + .03, y, z - .0012, x1 - .03, y + .009, z + .0012)
        n = int((x1 - x0) / .09)
        for i in range(n):
            x = x0 + (i + .5) * (x1 - x0) / n
            q = [(x - .022, .625), (x, .605), (x + .022, .625), (x, .645)]
            poli(m, 'tessuto', '#a8262e', q, z - .0012, z + .0012)
        for i in range(int((x1 - x0) / .05)):                                                  # smerlo
            x = x0 + .025 + i * .05
            poli(m, 'intonaco', '#f1ead8', [(x - .022, .56), (x, .535), (x + .022, .56)], b - .009 if s > 0 else a, b if s > 0 else a + .009)


POSTI = {'padre': (0, -.33, 0), 'giulia': (-.66, 0, 90), 'anna': (0, .33, 180)}
PIATTI = ((-.33, 0), (0, 0), (.33, 0), (.63, -.22), (.63, .22))
ASSE_X = 1.81                       # centro dell'asse che allunga la tavola
SEDIE_EXTRA = [(x, z, 0 if z < 0 else 180) for x in (1.22, 1.81, 2.4) for z in (-.72, .72)]


def tavola():
    m = modello('natale/tavola', 'tavola', 'centro a terra; lato lungo su x, superficie a y=0,786')
    piano_apparecchiato(m, -.9, .9, 1.0)
    for x in (-.78, .78):
        for z in (-.4, .4):
            Cil(m, 'legno', LEGNO, x, z, 0, .73, .032, 10, r1=.045)
    y = .786
    for nome, (x, z, rot) in POSTI.items():
        p = Mod('posto_' + nome)
        stoviglia(p, .125)
        m.ins(p, x, y, z)
        posate(m, x, y, z, math.radians(rot))
    bicchiere(m, -.19, y, -.38)
    bicchiere(m, -.62, y, .22, False)
    bicchiere(m, .19, y, .38, False)
    for x, z in ((-.57, .34), (.42, .38), (.42, -.38)):
        candela_tavola(m, x, y, z)
    for x in (-.23, -.71):                                                # tovaglioli
        B(m, 'tessuto', '#c8d4c0', x - .04, y, -.3, x + .04, y + .012, -.2)
    for nome, x, z, rot, t in (('sedia_padre', 0, -.74, 0, '#c9a25a'), ('sedia_giulia', -1.13, 0, 90, '#b85a4a')):
        m.ins(iv.sedia(nome, LEGNO, t), x, 0, z, rot)


def sedie():
    m = modello('natale/tavola', 'sedia_scialle', 'centro della seduta a terra, schienale a -z')
    m.ins(iv.sedia('sc_base', '#4a2f1a', '#c9a25a', 1.0), 0, 0, 0)
    t, t2 = '#5a3a6a', '#6e4a80'
    B(m, 'tessuto', t, -.19, .66, -.236, .19, 1.015, -.214)              # dietro lo schienale
    B(m, 'tessuto', t, -.19, 1.0, -.214, .19, 1.03, -.168)               # in cima
    poli(m, 'tessuto', t, [(-.19, 1.0), (-.2, .74), (-.05, .66), (.01, 1.0)], -.168, -.152)
    poli(m, 'tessuto', t2, [(.05, 1.0), (.03, .8), (.19, .72), (.19, 1.0)], -.168, -.15)
    for i in range(9):
        x = -.19 + i * .0475
        Tu(m, 'tessuto', t2, (x, .662, -.225), (x, .59, -.228), .004, 3)
    stili = [('#6b4426', '#c9a25a', .92), ('#3a2416', '#7a8a4a', .98), ('#a8814c', '#c9a25a', .84),
             ('#5a6a7a', '#8a7a50', .9), ('#8a3a2a', '#d8c8a0', .94), ('#c8c4b4', '#4a6a8a', .88)]
    for i, (legno, seduta, h) in enumerate(stili):
        m = modello('natale/tavola', 'sedia_spaiata_%d' % (i + 1), 'centro della seduta a terra, schienale a -z')
        if i == 2:                                                        # sgabello impagliato
            for x in (-.15, .15):
                for z in (-.15, .15):
                    Tu(m, 'legno', legno, (x * 1.2, 0, z * 1.2), (x, .44, z), .022, 7)
            Cil(m, 'tessuto', seduta, 0, 0, .44, .49, .2, 16)
        elif i == 4:                                                      # sedia curvata da caffe'
            for x in (-.17, .17):
                for z in (-.17, .17):
                    Tu(m, 'legno', legno, (x, 0, z), (x * .9, .45, z * .9), .018, 7)
            Cil(m, 'legno', legno, 0, 0, .45, .49, .21, 18)
            pts = [(.16 * math.cos(a), .48 + .46 * math.sin(a), -.17) for a in (k * math.pi / 10 for k in range(11))]
            catena(m, 'legno', legno, pts, .018, 7)
            anello(m, 'legno', legno, 0, .72, -.17, .07, .012, 12, 5)
        else:
            m.ins(iv.sedia('sp_%d' % i, legno, seduta, h, .4 + (i % 2) * .04), 0, 0, 0)


def asse_lunga():
    m = modello('natale/tavola', 'asse_lunga', 'centro a terra; si accosta al lato +x della tavola (vedi posti in natale.json)')
    piano_apparecchiato(m, -.9, .9, .9)
    for x in (-.62, .62):                                                # cavalletti
        B(m, 'legno', '#a8814c', x - .03, .68, -.38, x + .03, .73, .38)
        for z in (-.34, .34):
            for dx in (-.16, .16):
                Tu(m, 'legno', '#a8814c', (x + dx, .01, z), (x, .69, z), .022, 6)
    for i, (x, z) in enumerate((x, z) for x in (-.59, 0, .59) for z in (-.28, .28)):
        p = Mod('asse_posto_%d' % i)
        stoviglia(p, .115, '#f2eee2', ('#2a5a8a', '#8a2a2a', '#3a7a3a')[i % 3])
        m.ins(p, x, .786, z)
        bicchiere(m, x + .18, .786, z, i % 2 == 0)


# ----------------------------------------------------------------- le cinque ricette
def piatto_vuoto():
    stoviglia(modello('natale/tavola', 'piatto_vuoto'), .13)


def piatto_pane():
    m, rng = modello('natale/tavola', 'piatto_pane'), random.Random(61)
    Cil(m, 'legno', '#a8814c', 0, 0, 0, .016, .145, 20)
    Sf(m, 'crosta', '#b0743a', -.02, .072, -.01, .105, .06, .105, 16, 9)
    for a in (0, math.pi / 2):
        c, s = math.cos(a), math.sin(a)
        pts = [(-.02 + u * c, .133 - abs(u) * abs(u) * 3.6, -.01 + u * s) for u in (-.06, -.03, 0, .03, .06)]
        catena(m, 'crosta', '#e8c890', pts, .007 + a * .0003, 5)
    for _ in range(40):
        a, d = rng.random() * TAU, rng.random() * .075
        bacca(m, '#f0e4c8', -.02 + d * math.cos(a), .131 - d * d * 4.2, -.01 + d * math.sin(a), .0035)
    for x, z in ((.095, .07), (.075, .095)):                              # due fette
        y = .016 if x > .09 else .034
        Cil(m, 'crosta', '#a86a30', x, z, y, y + .018, .042, 12)
        Cil(m, 'liscio', '#efdcb0', x, z, y + .018, y + .0195, .035, 12)


def piatto_maccheroni():
    m, rng = modello('natale/tavola', 'piatto_maccheroni'), random.Random(62)
    top = stoviglia(m, .148, '#f4eedc', '#b0402a', True)
    disco(m, 'liscio', '#8a2414', 0, top + .0006, 0, .112, .112, 18)
    for i in range(75):
        a, d = rng.random() * TAU, rng.random() ** .6 * .085
        x, z = d * math.cos(a), d * math.sin(a)
        y = top + .008 + rng.random() * .032 * (1 - d / .1)
        b = rng.random() * math.pi
        dx, dz = .03 * math.cos(b), .03 * math.sin(b)
        Tu(m, 'liscio', rng.choice(['#e8b860', '#dca048', '#d8742c', '#c85a24']), (x - dx, y, z - dz), (x + dx, y + rng.uniform(-.008, .008), z + dz), .0065, 5)
    for x, z, y in ((-.03, .02, .05), (.04, -.025, .045), (.01, .05, .035), (-.05, -.04, .032)):
        Sf(m, 'crosta', '#6a2c18', x, top + y, z, .026, .018, .022, 7, 5)
    for x, z in ((.005, -.005), (.02, .012)):
        Sf(m, 'erba', '#3a7a2a', x, top + .062, z, .017, .003, .011, 6, 3)


def piatto_stocco():
    m, rng = modello('natale/tavola', 'piatto_stocco'), random.Random(63)
    top = stoviglia(m, .15, '#e8e0c8', '#3a6a3a', True)
    disco(m, 'liscio', '#c8702a', 0, top + .0006, 0, .115, .115, 18)

    def pezzo(x, y, z, a, sx, sy, sz, tinta, mat):
        v, t = iv.caja(-sx, 0, -sz, sx, sy, sz)
        c, s = math.cos(a), math.sin(a)
        v = [(x + px * c + pz * s + rng.uniform(-.004, .004), y + py + rng.uniform(-.003, .003), z - px * s + pz * c) for px, py, pz in v]
        m.add(mat, tinta, v, t)

    for x, z, a in ((-.035, .02, .4), (.035, -.02, -.3), (.0, -.055, 1.3), (-.06, -.04, 2.0)):        # stocco a tranci
        pezzo(x, top + .002, z, a, .032, .026, .02, '#f0e6cc', 'intonaco')
        pezzo(x, top + .03, z, a, .03, .003, .018, '#c8b890', 'intonaco')
    for x, z, a in ((.075, .035, .7), (.02, .07, .2), (-.075, .035, 1.1), (.075, -.05, 1.9), (-.02, -.005, .9)):
        pezzo(x, top + .002, z, a, .022, .03, .022, '#e8c050', 'crosta')
    for i in range(11):
        a, d = i * 2.4, .045 + .05 * (i % 3) / 2
        Sf(m, 'liscio', '#241a14' if i % 3 else '#4a5a1a', d * math.cos(a), top + .014 + (i % 2) * .026, d * math.sin(a), .011, .009, .014, 7, 4)
    for x, z, a in ((.0, .02, .3), (-.03, -.02, 1.7), (.045, .03, 2.6)):                               # peperone secco
        c, s = .03 * math.cos(a), .03 * math.sin(a)
        Tu(m, 'pelle', '#9a1410', (x - c, top + .05, z - s), (x, top + .06, z), .006, 5, r1=.012)
        Tu(m, 'pelle', '#9a1410', (x, top + .06, z), (x + c, top + .047, z + s), .012, 5, r1=.002)


def piatto_cicoria():
    m, rng = modello('natale/tavola', 'piatto_cicoria'), random.Random(64)
    Cil(m, 'cemento', '#9a4a2a', 0, 0, 0, .045, .075, 18, r1=.118)
    Cil(m, 'cemento', '#a8522e', 0, 0, .045, .075, .118, 18, r1=.108)
    anello(m, 'cemento', '#8a3e22', 0, .078, 0, .108, .007, 18, 5, 'xz')
    for sx in (-1, 1):
        catena(m, 'cemento', '#8a3e22', [(sx * .11, .062, -.03), (sx * .143, .066, -.016), (sx * .143, .066, .016), (sx * .11, .062, .03)], .008, 5)
    disco(m, 'liscio', '#b89858', 0, .076, 0, .103, .103, 18)
    for i in range(34):
        a, d = rng.random() * TAU, rng.random() ** .5 * .075
        x, z = d * math.cos(a), d * math.sin(a)
        b = rng.random() * math.pi
        Sf(m, 'erba', rng.choice(['#33521e', '#43662a', '#2a421a']), x, .082 + rng.random() * .012, z, .006 + .02 * abs(math.cos(b)), .005, .006 + .02 * abs(math.sin(b)), 6, 3)
    for i in range(30):
        a, d = i * 2.4, .02 + .075 * ((i * 7) % 30) / 30
        Sf(m, 'liscio', '#f0e2c0' if i % 4 else '#c89868', d * math.cos(a), .083 + (.012 if d < .06 else 0), d * math.sin(a), .011, .006, .008, 6, 3)


def nacatola(m, x, y, z, a, rng):
    """Treccia ovale fritta: due cordoni attorcigliati su un anello allungato."""
    c, s = math.cos(a), math.sin(a)
    for fase in (0, math.pi):
        pts = []
        for i in range(17):
            t = i * TAU / 16
            u, v = .036 * math.cos(t), .019 * math.sin(t)
            torc = 4 * t + fase
            r = .0055 * math.cos(torc)
            u2, v2 = u + r * math.cos(t), v + r * math.sin(t)
            pts.append((x + u2 * c + v2 * s, y + .0055 * math.sin(torc), z - u2 * s + v2 * c))
        catena(m, 'crosta', '#c88430' if fase else '#b87428', pts, .0058, 4)
    for _ in range(9):
        t = rng.random() * TAU
        u, v = .036 * math.cos(t), .019 * math.sin(t)
        bacca(m, '#fbf8f0', x + u * c + v * s, y + .011, z - u * s + v * c, .0028)


def piatto_nacatole():
    m, rng = modello('natale/tavola', 'piatto_nacatole'), random.Random(65)
    top = stoviglia(m, .135, '#f4eedc', '#2a5a8a')
    disco(m, 'tessuto', '#f8f4ea', 0, top + .0006, 0, .098, .098, 8)
    for k in range(5):
        a = k * TAU / 5
        nacatola(m, .068 * math.cos(a), top + .014, .068 * math.sin(a), -a + math.pi / 2, rng)
    for k in range(3):
        nacatola(m, .028 * math.cos(k * 2.1), top + .037, .028 * math.sin(k * 2.1), k * 1.1, rng)


def quaderni():
    for aperto in (False, True):
        m = modello('natale/tavola', 'quaderno_aperto' if aperto else 'quaderno_chiuso')
        rng = random.Random(70 + aperto)
        if not aperto:
            B(m, 'cartone', '#3a2a22', -.085, 0, -.115, .085, .006, .115)
            B(m, 'liscio', '#e8dcb8', -.08, .006, -.11, .078, .03, .11)
            B(m, 'cartone', '#4a2e24', -.085, .03, -.115, .085, .036, .115)
            B(m, 'tessuto', '#8a1c1c', -.087, 0, -.115, -.07, .037, .115)
            for x0, z0, x1, z1, t in ((.03, .09, .075, .15, '#f4ecc8'), (-.05, -.15, .0, -.09, '#dce8f0'), (.06, -.03, .115, .03, '#f0d8c8')):
                B(m, 'liscio', t, x0, .012 + abs(x0) * .1, z0, x1, .0135 + abs(x0) * .1, z1)
            B(m, 'liscio', '#efe6cc', -.05, .0362, -.06, .06, .0372, -.01)
            etichetta = [(-.038, -.048), (.045, -.048), (-.03, -.025), (.035, -.025)]
            for (xa, za), (xb, zb) in zip(etichetta[::2], etichetta[1::2]):
                Tu(m, 'liscio', '#1c2a5a', (xa, .0378, za), (xb, .0378, zb), .0022, 3)
            disco(m, 'liscio', '#6a4a20', .04, .0366, .06, .022, .018, 9)                 # macchia d'unto
        else:
            B(m, 'cartone', '#4a2e24', -.175, 0, -.12, .175, .006, .12)
            for sx in (-1, 1):
                a, b = sorted((sx * .006, sx * .168))
                B(m, 'liscio', '#eee2c0', a, .006, -.112, b, .018, .112)
                for r in range(9):
                    z = .085 - r * .021
                    x, fine = sx * .024, sx * rng.uniform(.1, .155)
                    while abs(x) < abs(fine):
                        passo = sx * rng.uniform(.014, .034)
                        x1 = x + passo if abs(x + passo) < abs(fine) else fine
                        Tu(m, 'liscio', '#1c2a5a' if r else '#8a1c1c', (x, .019, z), (x1, .019, z + rng.uniform(-.003, .003)), .0016, 3)
                        x = x1 + sx * .007
                disco(m, 'liscio', '#d0b878', sx * .1, .0184, -.05 * sx, .026, .02, 10)
            Tu(m, 'tessuto', '#8a1c1c', (0, .02, -.11), (.004, .02, .11), .003, 4)
            for k, (x0, z0, x1, z1, t) in enumerate(((.09, .05, .19, .13, '#f4ecc8'), (-.2, -.13, -.12, -.06, '#dce8f0'), (-.19, .04, -.13, .09, '#f0d8c8'))):
                y = .021 + k * .002
                B(m, 'liscio', t, x0, y, z0, x1, y + .0012, z1)
                for r in range(3):
                    Tu(m, 'liscio', '#3a3a4a', (x0 + .012, y + .002, z0 + .014 + r * .014), (x1 - .02, y + .002, z0 + .014 + r * .014), .001, 3)


# ----------------------------------------------------------------- ingredienti del posto
def spago(m, x, y0, y1, z, hx, hz, tinta='#c8b080'):
    catena(m, 'tessuto', tinta, [(x, y0, z - hz), (x, y1, z - hz), (x, y1, z + hz), (x, y0, z + hz)], .0028, 4)
    catena(m, 'tessuto', tinta, [(x - hx, y0, z), (x - hx, y1 + .002, z), (x + hx, y1 + .002, z), (x + hx, y0, z)], .0028, 4)


def ingredienti():
    m = modello('natale/tavola', 'ing_farina')
    ip.sacco(m, -.03, 0, random.Random(71), 0, .08, .22)
    Sf(m, 'tessuto', '#d8cca8', .1, .032, .03, .05, .034, .048, 10, 6)                       # lievito madre nel panno
    Sf(m, 'liscio', '#efe4c0', .1, .062, .03, .028, .014, .026, 8, 4)
    disco(m, 'liscio', '#f4f0e6', .04, .002, .08, .05, .035, 11)
    m = modello('natale/tavola', 'ing_capra')
    B(m, 'cartone', '#c8a878', -.14, 0, -.09, .14, .075, .09)
    poli(m, 'cartone', '#c8a878', [(-.14, .075), (.14, .075), (.09, .1), (-.09, .1)], -.075, .075)
    spago(m, 0, 0, .103, 0, .143, .093)
    B(m, 'liscio', '#efe6cc', .03, .02, .09, .11, .06, .0915)
    scritta(m, 'CAPRA', .07, .031, .0925, .02, '#3a2a1c')
    m = modello('natale/tavola', 'ing_olio')
    pv.bottiglia(m, '#7a8a20', .038, .15, .055, .013, .26, (.04, .11, '#efe3a8', 'stampa_a'), '#8a6a3a', .03)
    Cil(m, 'cemento', '#9a4a2a', .12, .03, 0, .035, .035, 14, r1=.062)
    for i in range(22):
        a, d = i * 2.4, .046 * ((i * 5) % 22) / 22
        Sf(m, 'liscio', ('#241a14', '#4a5a1a', '#6a3a5a')[i % 3], .12 + d * math.cos(a), .042 + (.012 if d < .02 else 0), .03 + d * math.sin(a), .01, .009, .013, 7, 4)
    m, rng = modello('natale/tavola', 'ing_cicoria'), random.Random(73)
    for i in range(26):
        z = (i - 13) * .004
        fine = (.11 + rng.uniform(-.02, .03), .012 + rng.random() * .05, z * 4 + rng.uniform(-.02, .02))
        Tu(m, 'erba', '#8aa858', (-.13, .012 + (i % 4) * .006, z), (-.03, .025 + (i % 3) * .006, z * .6), .0045, 4)
        Tu(m, 'erba', rng.choice(['#3a6a24', '#4a7a2a', '#33561e']), (-.03, .025 + (i % 3) * .006, z * .6), fine, .004, 3, r1=.016)
    for x in (-.05, -.035):
        anello_x = [(x, .028 + .026 * math.sin(k * TAU / 10), .035 * math.cos(k * TAU / 10)) for k in range(11)]
        catena(m, 'tessuto', '#c8b080', anello_x, .0032, 4)
    m = modello('natale/tavola', 'ing_uova')
    Cil(m, 'legno', '#8a6030', 0, 0, 0, .02, .085, 16)
    for k, y in enumerate((.02, .038, .056)):
        anello(m, 'legno', ('#a87838', '#8a6030', '#b88a48')[k], 0, y, 0, .09 + k * .007, .011, 18, 5, 'xz')
    catena(m, 'legno', '#8a6030', [(.102 * math.cos(a), .056 + .11 * math.sin(a), 0) for a in (k * math.pi / 12 for k in range(13))], .008, 6)
    disco(m, 'cartone', '#d8b860', 0, .035, 0, .085, .085, 14)
    for x, z, y in ((-.035, -.025, .055), (.035, -.03, .055), (0, .035, .055), (-.045, .03, .052), (.048, .022, .052), (.002, -.002, .085)):
        Sf(m, 'liscio', '#e8cca0' if x else '#f4ead8', x, y, z, .022, .027, .022, 10, 7)


# ----------------------------------------------------------------- industriale
def scatola_stampata(m, w, h, d, tinta, righe, x=0, y=0, z=0):
    """Scatola con scritte sul fronte +z. righe = [(testo, y relativa, alto, tinta)]."""
    B(m, 'liscio', tinta, x - w / 2, y, z - d / 2, x + w / 2, y + h, z + d / 2)
    for testo, ry, alto, t in righe:
        scritta(m, testo, x, y + ry, z + d / 2 + .0012, alto, t, alto * .09)


def stella_piatta(m, x, y, z, r, tinta):
    for i in range(5):
        a = math.pi / 2 + i * TAU / 5
        poli(m, 'liscio', tinta, [(x + r * math.cos(a), y + r * math.sin(a)), (x + r * .42 * math.cos(a + .63), y + r * .42 * math.sin(a + .63)),
                                  (x, y), (x + r * .42 * math.cos(a - .63), y + r * .42 * math.sin(a - .63))], z, z + .001 + i * .0001)


def panettone_scatola(m):
    scatola_stampata(m, .19, .2, .19, '#1c4ab8', [('PANETTONE', .14, .024, '#ffe040'), ('DOLCEVETTA', .03, .02, '#ffffff')])
    Sf(m, 'liscio', '#e8a838', 0, .09, .096, .045, .036, .006, 12, 6)
    stella_piatta(m, .062, .105, .096, .022, '#ff4040')
    stella_piatta(m, -.062, .08, .096, .018, '#ffe040')
    B(m, 'liscio', '#e8203a', -.095, .178, -.0962, .095, .19, .0962)
    catena(m, 'tessuto', '#e8c030', [(-.04, .2, 0), (-.03, .235, 0), (.03, .235, 0), (.04, .2, 0)], .005, 5)


def torrone(m):
    scatola_stampata(m, .2, .045, .065, '#d81828', [('TORRONE', .022, .016, '#fff0a0'), ('STELLA', .004, .013, '#ffffff')])
    for x in (-.08, .08):
        stella_piatta(m, x, .022, .0335, .016, '#ffe040')
    for x in (-.105, .1):
        B(m, 'metallo', '#e8c030', x, .004, -.03, x + .005, .041, .03)


def bibita(m):
    pv.bottiglia(m, '#e86a10', .042, .19, .055, .015, .30, (.07, .15, '#20c0e0', 'liscio'), '#e8202a', .022, fasce=((.155, .17, '#ffe020', 'stampa_b'),))
    scritta(m, 'FRIZZ', 0, .098, .046, .018, '#ffffff', .0018)


def spumante(m):
    pv.bottiglia(m, '#1a4a22', .043, .17, .07, .016, .31, (.05, .13, '#f4ecd0', 'liscio'), '#e8c030', .075, fasce=((.135, .148, '#c8102a', 'stampa_b'),))
    scritta(m, 'BRINDOR', 0, .084, .047, .012, '#8a1020', .0012)


def patatine(m):
    B(m, 'liscio', '#ffc810', -.09, .015, -.035, .09, .25, .035)
    poli(m, 'liscio', '#ffc810', [(-.09, .25), (.09, .25), (.082, .28), (-.082, .28)], -.008, .008)
    poli(m, 'liscio', '#ffc810', [(-.082, 0), (.082, 0), (.09, .015), (-.09, .015)], -.008, .008)
    B(m, 'liscio', '#e0201c', -.09, .165, -.0362, .09, .215, .0362)
    scritta(m, 'CROK', 0, .174, .0375, .034, '#ffffff', .004)
    scritta(m, 'PATATINE', 0, .135, .0362, .019, '#c81818', .002)
    for x, y, r in ((-.035, .075, .032), (.02, .06, .036), (.045, .095, .024)):
        Sf(m, 'crosta', '#f0b838', x, y, .036, r, r * .75, .004 + r * .02, 10, 4)


def merendine(m):
    scatola_stampata(m, .2, .11, .09, '#f02a8a', [('GIOIOSA', .07, .03, '#ffffff'), ('6 MERENDINE', .012, .017, '#ffe040')])
    Sf(m, 'liscio', '#6a3010', 0, .052, .046, .048, .015, .004, 10, 4)
    Sf(m, 'liscio', '#ffd860', 0, .052, .0495, .03, .006, .003, 8, 4)
    for x, a in ((-.04, .3), (.05, -.2)):                                             # due merendine fuori dalla scatola
        c, s = .04 * math.cos(a), .04 * math.sin(a)
        Tu(m, 'liscio', '#8a4818', (x - c, .02, .09 - s), (x + c, .02, .09 + s), .02, 8)
        for t in (-1, 1):
            Tu(m, 'liscio', '#f04a9a', (x + c * t, .02, .09 + s * t), (x + c * t * 1.35, .02, .09 + s * t * 1.35), .02, 8, r1=.004)


def cioccolatini(m):
    B(m, 'liscio', '#6a1a7a', -.13, 0, -.09, .13, .012, .09)
    for x0, z0, x1, z1 in ((-.13, -.09, .13, -.082), (-.13, .082, .13, .09), (-.13, -.082, -.122, .082), (.122, -.082, .13, .082)):
        B(m, 'metallo', '#e8c030', x0, .012, z0, x1, .032, z1)
    for i in range(5):
        for j in range(3):
            x, z = -.092 + i * .046, -.048 + j * .048
            Cil(m, 'metallo', ('#e8c030', '#d81840', '#2060d8')[(i + j) % 3], x, z, .012, .03, .019, 10, r1=.012)
    scritta(m, 'PRALI', 0, .002, .0912, .009, '#ffffff', .001)


def lasagne_scatola(m):
    scatola_stampata(m, .3, .07, .22, '#e82a1a', [('LASAGNE', .025, .03, '#ffffff'), ('SURGELATE', .006, .015, '#a0e8ff')])
    B(m, 'liscio', '#f8d050', -.12, .07, -.08, .12, .0712, .06)
    for k in range(3):
        B(m, 'liscio', '#c8481c', -.1, .0712, -.065 + k * .045, .1, .0722, -.04 + k * .045)
    B(m, 'liscio', '#ffffff', -.11, .0712, .065, .11, .072, .1)
    for x in (-.135, .135):
        for i in range(6):
            a = i * math.pi / 6
            poli(m, 'liscio', '#d8f4ff', [(x - .012 * math.cos(a), .035 - .012 * math.sin(a)), (x + .012 * math.sin(a) * .2, .035 - .012 * math.cos(a) * .2),
                                          (x + .012 * math.cos(a), .035 + .012 * math.sin(a))], .111 + i * .0002, .1112 + i * .0002)


def lasagne_vaschetta(m):
    B(m, 'metallo', '#c8ccd0', -.12, 0, -.085, .12, .006, .085)
    for x0, z0, x1, z1 in ((-.135, -.1, .135, -.085), (-.135, .085, .135, .1), (-.135, -.085, -.12, .085), (.12, -.085, .135, .085)):
        B(m, 'metallo', '#c8ccd0', x0, .006, z0, x1, .04, z1)
    for y, t in ((.006, '#e8c870'), (.014, '#b03a1c'), (.022, '#e8c870'), (.03, '#c8481c')):
        B(m, 'liscio', t, -.118, y, -.083, .118, y + .008, .083)
    rng = random.Random(75)
    for _ in range(16):
        x, z = rng.uniform(-.09, .09), rng.uniform(-.06, .06)
        Sf(m, 'intonaco', rng.choice(['#f4e8c0', '#eef6fa']), x, .038, z, rng.uniform(.012, .026), .003, rng.uniform(.01, .02), 7, 3)


def tortellini_busta(m):
    poli(m, 'liscio', '#10903a', [(-.085, 0), (.085, 0), (.1, .04), (.1, .2), (-.1, .2), (-.1, .04)], -.028, .028)
    poli(m, 'liscio', '#10903a', [(-.1, .2), (.1, .2), (.09, .245), (-.09, .245)], -.006, .006)
    B(m, 'liscio', '#ffe020', -.1, .15, -.0292, .1, .19, .0292)
    scritta(m, 'TORTELLOTTI', 0, .159, .0305, .022, '#c81818', .0025)
    scritta(m, 'PRONTI IN 3', 0, .12, .0292, .017, '#ffffff', .0018)
    for x, y in ((-.04, .06), (.015, .05), (.05, .085), (-.01, .087)):
        anello(m, 'liscio', '#f4d060', x, y, .032, .015, .007, 10, 5)


INDUSTRIALI = dict(panettone_scatola=panettone_scatola, torrone=torrone, bibita=bibita, spumante=spumante, patatine=patatine, merendine=merendine,
                   cioccolatini=cioccolatini, lasagne_surgelate=lasagne_scatola, lasagne_vaschetta=lasagne_vaschetta, tortellini_busta=tortellini_busta)


def industriali():
    for nome, f in INDUSTRIALI.items():
        f(modello('natale/tavola', nome))
    m = modello('natale/tavola', 'panettone_fette')
    stoviglia(m, .15, '#f0ece0', '#c8a030')
    Cil(m, 'cartone', '#c8102a', -.025, -.02, .019, .08, .072, 18, r1=.078)
    Cil(m, 'crosta', '#e8b048', -.025, -.02, .08, .1, .075, 18)
    Sf(m, 'crosta', '#9a5018', -.025, .1, -.02, .082, .045, .082, 16, 7)
    for i in range(12):
        a, d = i * 2.4, .02 + .045 * (i % 4) / 3
        bacca(m, ('#4a2010', '#e86a10', '#4a2010')[i % 3], -.025 + d * math.cos(a), .142 - d * d * 5, -.02 + d * math.sin(a), .007)
    for x, z in ((.08, .065), (.03, .092)):                                        # fette
        poli(m, 'crosta', '#f0c868', [(x - .035, .0195), (x + .035, .0195), (x, .09)], z - .012, z + .012)
        for dx, y in ((-.01, .035), (.012, .045), (0, .062)):
            bacca(m, '#4a2010', x + dx, y, z + .012, .005)


# ================================================================= zeppole, lievito, cucina e giochi
def pallido(m, mat, tinta, x, y, z, rx, ry, rz, a=0.0, seg=10, an=6):
    """Ellissoide ruotato di a attorno a y (zeppole, maccheroni, impasti)."""
    v, t = iv.esfera(0, 0, 0, rx, ry, rz, seg, an)
    c, s = math.cos(a), math.sin(a)
    m.add(mat, tinta, [(x + px * c + pz * s, y + py, z - px * s + pz * c) for px, py, pz in v], t)


def zeppole_e_lievito():
    m, rng = modello('natale/tavola', 'piatto_zeppole'), random.Random(91)
    top = stoviglia(m, .15, '#e8e0c8', '#8a5a2a')
    disco(m, 'tessuto', '#f4efe2', 0, top + .0006, 0, .11, .11, 8)
    posti = [(.06 * math.cos(k * TAU / 6), .016, .06 * math.sin(k * TAU / 6), k * TAU / 6 + 1.6) for k in range(6)]
    posti += [(.0, .018, .0, .4), (-.02, .05, .02, 1.9), (.028, .048, -.018, -.5)]
    for x, y, z, a in posti:
        t = rng.choice(['#d8983c', '#c88430', '#e0a848'])
        for k in (-1, 0, 1):                                   # allungata e bitorzoluta: tre grumi
            u = k * .022
            pallido(m, 'crosta', t, x + u * math.cos(a) + rng.uniform(-.003, .003), top + y + rng.uniform(-.002, .003),
                    z - u * math.sin(a), rng.uniform(.018, .024), rng.uniform(.012, .017), rng.uniform(.013, .017), a, 7, 5)
    m = modello('natale/tavola', 'ing_lievito')
    Cil(m, 'cemento', '#a8522e', 0, 0, 0, .075, .06, 18, r1=.095)
    anello(m, 'cemento', '#8a3e22', 0, .075, 0, .092, .006, 18, 5, 'xz')
    Sf(m, 'tessuto', '#f0ead8', 0, .078, 0, .097, .045, .097, 18, 8)
    for a in (.6, 2.2, 3.9, 5.4):                              # lembi del panno che scendono
        c, sn = math.cos(a), math.sin(a)
        Tu(m, 'tessuto', '#f0ead8', (.09 * c, .08, .09 * sn), (.103 * c, .035, .103 * sn), .022, 4, r1=.003)
    for k in (-1, 1):
        catena(m, 'tessuto', '#a8262e', [(x, .078 + .0455 * math.sqrt(max(1 - (x / .097) ** 2 - .09, 0)), k * .029) for x in (-.085, -.06, -.03, 0, .03, .06, .085)], .003, 4)


def cucina():
    C = 'natale/cucina'
    m = modello(C, 'impasto_palla')
    disco(m, 'liscio', '#f6f2e8', 0, .001, 0, .11, .095, 16)
    Sf(m, 'liscio', '#f0e0b0', 0, .055, 0, .09, .056, .085, 18, 10)
    m = modello(C, 'impasto_steso')
    Cil(m, 'liscio', '#f0e0b0', 0, 0, 0, .012, .19, 24)
    anello(m, 'liscio', '#e8d4a0', 0, .012, 0, .182, .005, 24, 5, 'xz')
    for k in range(12):
        disco(m, 'liscio', '#f8f4ea', .12 * math.cos(k * 2.4) * (k % 4) / 3, .0127, .12 * math.sin(k * 2.4) * (k % 4) / 3, .018, .012, 7)
    m = modello(C, 'impasto_lievitato')
    Cil(m, 'legno', '#8a5a32', 0, 0, 0, .09, .11, 22, r1=.15)
    Sf(m, 'liscio', '#f4e8c0', 0, .09, 0, .143, .09, .143, 22, 11)
    for x, z in ((.04, .02), (-.05, -.03), (.01, -.06)):
        Sf(m, 'liscio', '#f4e8c0', x, .166, z, .026, .016, .026, 10, 5)
    m = modello(C, 'ferretto_maccherone')
    Tu(m, 'metallo', '#8d9499', (-.14, .009, 0), (.14, .009, 0), .0022, 6)
    Tu(m, 'liscio', '#eed898', (-.06, .009, 0), (.06, .009, 0), .009, 12, r1=.0085)
    catena(m, 'liscio', '#d8c080', [(-.058 + i * .0058, .009 + .0092 * math.sin(i * .9), .0092 * math.cos(i * .9)) for i in range(21)], .0008, 3)
    rng = random.Random(93)
    m = modello(C, 'nacatola_cruda')
    disco(m, 'liscio', '#f6f2e8', 0, .001, 0, .06, .04, 14)
    nacatola(m, 0, .012, 0, 0, rng)
    for k in list(m.parti):                                    # stessa treccia, ma di pasta cruda e senza zucchero
        if k[1] in ('#c88430', '#b87428', '#fbf8f0'):
            v = m.parti.pop(k)
            if k[1] != '#fbf8f0':
                m.add('liscio', '#f0dca0' if k[1] == '#c88430' else '#e8d090', *v)
    m = modello(C, 'zeppola_cruda')
    disco(m, 'liscio', '#f6f2e8', 0, .001, 0, .06, .035, 14)
    for k in (-1, 0, 1):
        pallido(m, 'liscio', '#f0e0b0', k * .024, .017, k * k * .002, .024, .016 - k * k * .002, .018, .1 * k)
    m = modello(C, 'padella_olio', 'centro della base, manico verso +x')
    Cil(m, 'metallo', '#2a2c30', 0, 0, 0, .008, .15, 26, r1=.16)
    for r0, y in ((.163, .02), (.17, .038), (.175, .055)):
        anello(m, 'metallo', '#34363a', 0, y, 0, r0, .011, 20, 4, 'xz')
    disco(m, 'vetro', '#c89a18', 0, .033, 0, .163, .163, 26)
    for i in range(16):
        a, d = i * 2.4, .03 + .11 * ((i * 3) % 16) / 16
        bacca(m, '#f8dc70', d * math.cos(a), .035, d * math.sin(a), .006)
    catena(m, 'metallo', '#2a2c30', [(.175, .052, 0), (.23, .075, 0), (.42, .08, 0)], .012, 8)
    anello(m, 'metallo', '#2a2c30', .442, .08, 0, .022, .006, 12, 5, 'xz')
    m = modello(C, 'schiumarola', 'centro della base; manico verso +x')
    Cil(m, 'metallo', '#8d9499', 0, 0, 0, .006, .03, 18)
    for r0 in (.042, .056, .068):
        anello(m, 'metallo', '#a8adb2', 0, .006, 0, r0, .0035, 22, 4, 'xz')
    for i in range(8):
        a = i * TAU / 8
        Tu(m, 'metallo', '#a8adb2', (.028 * math.cos(a), .006, .028 * math.sin(a)), (.068 * math.cos(a), .006, .068 * math.sin(a)), .0028, 4)
    catena(m, 'metallo', '#8d9499', [(.068, .006, 0), (.11, .03, 0), (.36, .045, 0)], .006, 6)
    anello(m, 'metallo', '#8d9499', .378, .046, 0, .017, .004, 12, 5, 'xz')
    m = modello(C, 'coltello', 'centro del manico/lama a terra, lungo x, punta verso +x')
    macello.solido(m, 'metallo', '#d8dce0', [(-.01, .006, -.022), (.11, .006, -.022), (.17, .006, .014), (-.01, .006, .016),
                                            (-.01, .009, -.022), (.11, .009, -.022), (.17, .009, .014), (-.01, .009, .016)])
    B(m, 'legno', '#5a3a22', -.13, 0, -.014, -.01, .018, .014)
    for x in (-.105, -.04):
        Cil(m, 'metallo', '#c9a227', x, 0, .018, .02, .005, 8)
    m = modello(C, 'ciotola')
    Cil(m, 'cemento', '#e8e0c8', 0, 0, 0, .02, .055, 22, r1=.09)
    Cil(m, 'cemento', '#e8e0c8', 0, 0, .02, .085, .09, 22, r1=.135)
    anello(m, 'liscio', '#2a5a8a', 0, .087, 0, .132, .006, 26, 5, 'xz')
    anello(m, 'liscio', '#2a5a8a', 0, .055, 0, .118, .004, 26, 4, 'xz')
    disco(m, 'liscio', '#f4efe2', 0, .0856, 0, .128, .128, 26)
    Sf(m, 'liscio', '#fbf8f0', 0, .083, 0, .08, .028, .08, 16, 8)
    m = modello(C, 'stocco_mollo')
    Cil(m, 'metallo', '#8d9499', 0, 0, 0, .09, .15, 24, r1=.18)
    anello(m, 'metallo', '#b9bec2', 0, .092, 0, .178, .007, 26, 5, 'xz')
    disco(m, 'vetro', '#9fc0cc', 0, .0906, 0, .172, .172, 26)
    for x, z, a in ((-.04, .03, .4), (.035, -.035, -.2), (.02, .065, .1)):
        pallido(m, 'intonaco', '#f0e6cc', x, .093, z, .095, .016, .038, a, 12, 6)
        pallido(m, 'intonaco', '#c8b890', x, .107, z, .085, .004, .01, a, 10, 4)


def giochi():
    G = 'natale/giochi'
    m = modello(G, 'corda_saltare')
    pts = [(.34 * math.sin(t * 1.0) * (1 - t / 16) + .05 * math.sin(t * 3), .008, .22 * math.cos(t * 1.0) * (1 - t / 16)) for t in (i * .28 for i in range(36))]
    pts = [(-.45, .016, .26)] + pts + [(.45, .016, .26)]
    catena(m, 'tessuto', '#c8b080', pts, .008, 6)
    for x in (-.45, .45):
        Tu(m, 'legno', '#b0202a', (x, .016, .26), (x + (.11 if x > 0 else -.11), .016, .27), .016, 10)
    m = modello(G, 'gessetti')
    B(m, 'cartone', '#d8b860', -.07, 0, -.05, .07, .02, .05)
    for i, t in enumerate(('#f4f4f0', '#f0a0b0', '#90c0f0', '#f0e080', '#a0e0a0')):
        x = -.05 + i * .025
        Tu(m, 'intonaco', t, (x, .029, -.042), (x, .029, .042), .009, 10)
    for x, z, a, t in ((.12, .03, .5, '#f0a0b0'), (.13, -.04, 2.0, '#f4f4f0')):
        Tu(m, 'intonaco', t, (x, .009, z), (x + .06 * math.cos(a), .009, z + .06 * math.sin(a)), .009, 10)
    m = modello(G, 'campana_gesso', 'centro in basso (casella 1 verso +z), a terra')
    gesso = '#eceae2'

    def riga(x0, z0, x1, z1, y=.004):
        dx, dz = x1 - x0, z1 - z0
        ln = math.hypot(dx, dz) or 1
        ox, oz = -dz / ln * .012, dx / ln * .012
        m.add('intonaco', gesso, [(x0 + ox, y, z0 + oz), (x1 + ox, y, z1 + oz), (x1 - ox, y, z1 - oz), (x0 - ox, y, z0 - oz)], [(0, 1, 2), (0, 2, 3)])

    caselle = [(0, 0), (0, 1), (0, 2), (-.5, 3), (.5, 3), (0, 4), (-.5, 5), (.5, 5)]
    for n, (cx, r) in enumerate(caselle):
        x, z = -cx * .42, -r * .42                             # si parte dal lato +z
        for a, b, c, d in ((-.2, -.2, .2, -.2), (.2, -.2, .2, .2), (.2, .2, -.2, .2), (-.2, .2, -.2, -.2)):
            riga(x + a, z + b, x + c, z + d, .004 + n * .0001)
        for tratto in TRATTI[str(n + 1)].split():             # numero, letto da chi sta a +z
            p = [(x + .045 - int(q[0]) * .045, z + .07 - int(q[1]) * .035) for q in tratto.split('-')]
            for (x0, z0), (x1, z1) in zip(p, p[1:]):
                riga(x0, z0, x1, z1, .006)
    m = modello(G, 'pallone')
    Sf(m, 'pelle', '#d8701a', 0, .11, 0, .11, .11, .11, 20, 14)
    for piano in range(3):
        pts = []
        for i in range(25):
            a = i * TAU / 24
            u, v = .1105 * math.cos(a), .1105 * math.sin(a)
            pts.append(((u, .11 + v, 0), (0, .11 + u, v), (u, .11, v))[piano])
        catena(m, 'gomma', '#2a1a10', pts, .0028, 4)
    m = modello(G, 'cartella_scuola')
    B(m, 'pelle', '#8a2a22', -.17, 0, -.06, .17, .25, .06)
    poli(m, 'pelle', '#a8362a', [(-.175, .11), (-.15, .095), (.15, .095), (.175, .11), (.175, .262), (-.175, .262)], .06, .072)
    B(m, 'pelle', '#a8362a', -.175, .25, -.062, .175, .262, .06)
    for x in (-.09, .09):
        B(m, 'pelle', '#5a1a14', x - .016, .07, .072, x + .016, .2, .08)
        B(m, 'metallo', '#c9a227', x - .022, .085, .08, x + .022, .12, .086)
        catena(m, 'pelle', '#5a1a14', [(x, .24, -.062), (x * 1.1, .21, -.1), (x * 1.15, .08, -.095), (x, .03, -.062)], .012, 6)
    catena(m, 'pelle', '#5a1a14', [(-.05, .262, 0), (-.035, .3, 0), (.035, .3, 0), (.05, .262, 0)], .011, 8)
    m = modello(G, 'quaderno_disegni')
    B(m, 'cartone', '#2a5a9a', -.215, 0, -.15, .215, .004, .15)
    for sx in (-1, 1):
        a, b = sorted((sx * .004, sx * .208))
        B(m, 'liscio', '#f8f6ee', a, .004, -.143, b, .012, .143)
    def segno(pts, t, r=.003):
        catena(m, 'liscio', t, [(x, .0135, z) for x, z in pts], r, 4)
    # pagina a +x (sinistra per chi guarda da +z): casa e sole; l'altra: papa', Giulia e la mamma. "Alto" = -z
    segno([(.05, .08), (.15, .08), (.15, .01), (.05, .01), (.05, .08)], '#c8302a')
    segno([(.04, .012), (.1, -.05), (.16, .012)], '#8a4a20')
    segno([(.11, .08), (.11, .045), (.085, .045), (.085, .08)], '#2a4a9a')
    segno([(.05 + .022 * math.cos(i * TAU / 12), -.085 + .022 * math.sin(i * TAU / 12)) for i in range(13)], '#e8b000')
    for i in range(8):
        a = i * TAU / 8
        segno([(.05 + .03 * math.cos(a), -.085 + .03 * math.sin(a)), (.05 + .045 * math.cos(a), -.085 + .045 * math.sin(a))], '#e8b000', .002)
    for x, h, t in ((-.05, .1, '#2a4a9a'), (-.105, .065, '#d8408a'), (-.16, .095, '#3a8a3a')):
        testa = .08 - h - .015
        segno([(x + .015 * math.cos(i * TAU / 10), testa + .015 * math.sin(i * TAU / 10)) for i in range(11)], t)
        segno([(x, testa + .015), (x, .05)], t)
        segno([(x - .016, .082), (x, .05), (x + .016, .082)], t)
        segno([(x - .02, .03), (x, .012), (x + .02, .03)], t)
    for k, t in enumerate(('#c8302a', '#2a4a9a', '#e8b000')):
        Tu(m, 'legno', t, (.235 + k * .022, .007, -.08), (.235 + k * .022, .007, .07), .007, 6)
        Tu(m, 'legno', '#d8b074', (.235 + k * .022, .007, .07), (.235 + k * .022, .007, .095), .007, 6, r1=.001)
    m = modello(G, 'slittino')
    for x in (-.14, .14):
        catena(m, 'legno', '#a8743f', [(x, .02, -.3), (x, .018, .18), (x, .045, .27), (x, .11, .31), (x, .15, .28)], .016, 8)
        for z in (-.2, .1):
            Tu(m, 'legno', '#8a5a2a', (x, .02, z), (x, .12, z), .014, 8)
    for i in range(5):
        x = -.17 + i * .07
        B(m, 'legno', ('#c89a60', '#b0844c')[i % 2], x, .12, -.28, x + .06, .14, .17)
    catena(m, 'tessuto', '#c8b080', [(-.14, .05, .27), (-.07, .012, .42), (.07, .012, .42), (.14, .05, .27)], .007, 6)


# ================================================================= prologo
def prologo():
    P = 'prologo'
    m = modello(P, 'culla')
    for z in (-.32, .32):                                                          # dondoli
        catena(m, 'legno', LEGNO, [(x, .03 + .45 * x * x, z) for x in (-.34, -.24, -.12, 0, .12, .24, .34)], .022, 7)
        for x in (-.2, .2):
            Tu(m, 'legno', LEGNO, (x, .05, z), (x, .24, z), .02, 8)
    B(m, 'legno', '#8a5a32', -.24, .24, -.36, .24, .27, .36)
    for x in (-.24, .22):
        B(m, 'legno', '#8a5a32', x, .27, -.36, x + .02, .29, .36)
        for i in range(7):
            Tu(m, 'legno', '#a8743f', (x + .01, .29, -.3 + i * .1), (x + .01, .46, -.3 + i * .1), .009, 6)
        Tu(m, 'legno', LEGNO, (x + .01, .47, -.36), (x + .01, .47, .36), .016, 8)
    for z, h in ((-.36, .62), (.34, .5)):
        poli(m, 'legno', '#8a5a32', [(-.24, .27), (.24, .27), (.24, h - .08), (.12, h), (-.12, h), (-.24, h - .08)], z, z + .02)
    B(m, 'tessuto', '#f4efe2', -.215, .27, -.335, .215, .35, .335)
    B(m, 'tessuto', '#e8a8a0', -.217, .35, -.06, .217, .385, .337)
    B(m, 'tessuto', '#f4efe2', -.217, .385, -.06, .217, .392, .01)
    Sf(m, 'tessuto', '#ffffff', 0, .37, -.23, .12, .035, .08, 10, 5)

    m = modello(P, 'cartello_bottega', 'centro in basso, retro a z=0')
    B(m, 'legno', '#4a2f1a', -.8, 0, 0, .8, .48, .025)
    B(m, 'legno', '#d8c89a', -.75, .045, .025, .75, .435, .035)
    scritta(m, 'ALIMENTARI', 0, .23, .0362, .16, '#7a1c1c', .012)
    scritta(m, 'DA ANNA', 0, .085, .0362, .1, '#2a5a3a', .008)
    for sx in (-1, 1):
        for i, (dx, dy) in enumerate(((0, 0), (.035, .03), (-.03, .032), (.005, .055))):
            Sf(m, 'liscio', '#6a7a2a' if i % 2 else '#4a5a1a', sx * .55 + dx, .12 + dy, .037, .014, .02, .005, 8, 4)
        Sf(m, 'metallo', '#8d9499', sx * .77, .45, .028, .012, .012, .006, 6, 3)

    m = modello(P, 'pentola_bruciata')
    Cil(m, 'metallo', '#3a3c40', 0, 0, 0, .15, .12, 20)
    anello(m, 'metallo', '#55585e', 0, .152, 0, .12, .006, 20, 5, 'xz')
    disco(m, 'liscio', '#0c0a08', 0, .1505, 0, .112, .112, 20)
    rng = random.Random(81)
    for _ in range(18):
        a, d = rng.random() * TAU, rng.random() ** .5 * .095
        Sf(m, 'crosta', rng.choice(['#1a120c', '#2a1a0e', '#0e0a08']), d * math.cos(a), .153, d * math.sin(a), rng.uniform(.012, .028), rng.uniform(.006, .018), rng.uniform(.012, .025), 6, 4)
    for sx in (-1, 1):
        catena(m, 'gomma', '#1b1b1d', [(sx * .118, .12, -.035), (sx * .158, .125, -.02), (sx * .158, .125, .02), (sx * .118, .12, .035)], .009, 6)
    for i in range(7):                                                              # fuliggine sul fianco
        a = 1.2 + i * .3
        Tu(m, 'liscio', '#141210', (.1212 * math.cos(a), .005, .1212 * math.sin(a)), (.1212 * math.cos(a), .05 + (i % 3) * .02, .1212 * math.sin(a)), .006, 3, r1=.001)
    Cil(m, 'legno', '#a8814c', .19, .03, 0, .008, .03, 8)
    Tu(m, 'legno', '#a8814c', (.19, .008, .03), (.12, .22, -.03), .008, 6)

    m = modello(P, 'spianatoia')
    rng = random.Random(82)
    B(m, 'legno', '#c89a60', -.4, 0, -.28, .4, .025, .28)
    B(m, 'legno', '#a87c48', -.4, .025, -.28, .4, .06, -.255)
    disco(m, 'liscio', '#f6f2e8', -.04, .0256, .02, .23, .17, 16)
    Sf(m, 'liscio', '#f4efe2', -.2, .04, -.08, .07, .028, .07, 12, 5)
    Sf(m, 'liscio', '#f0e0b0', .02, .055, .02, .1, .04, .085, 14, 7)
    Tu(m, 'legno', '#d8b074', (.19, .048, -.17), (.19, .048, .17), .022, 10)
    for z in (-.215, .215):
        Tu(m, 'legno', '#b88a50', (.19, .048, z * .79), (.19, .048, z), .011, 8)
    for i in range(7):                                                              # maccheroni gia' fatti e ferretto
        Tu(m, 'liscio', '#eed898', (-.34 + i * .024, .033, .13), (-.32 + i * .024, .033, .2), .007, 6)
    Tu(m, 'metallo', '#8d9499', (-.1, .03, .21), (.16, .03, .235), .0028, 5)
    for _ in range(25):
        bacca(m, '#f6f2e8', rng.uniform(-.34, .3), .027, rng.uniform(-.2, .2), rng.uniform(.002, .006))

    m = modello(P, 'radio_valvole')
    B(m, 'legno', '#5a321a', -.22, .012, -.11, .22, .2, .1)
    poli(m, 'legno', '#5a321a', [(-.22, .2), (.22, .2), (.2, .255), (.12, .285), (-.12, .285), (-.2, .255)], -.11, .1)
    for x in (-.18, .18):
        for z in (-.07, .06):
            Cil(m, 'legno', '#2a180c', x, z, 0, .012, .018, 8)
    poli(m, 'tessuto', '#b89868', [(-.18, .11), (.18, .11), (.18, .2), (.11, .255), (-.11, .255), (-.18, .2)], .1, .104)
    for i in range(7):
        B(m, 'legno', '#7a4a26', -.12 + i * .04 - .006, .11, .104, -.12 + i * .04 + .006, .253, .112)
    B(m, 'liscio', '#ffc860', -.11, .045, .1, .11, .088, .104, e=2)
    for i in range(13):
        B(m, 'liscio', '#4a2a10', -.1 + i * .0165, .07, .104, -.097 + i * .0165, .082, .1048)
    B(m, 'liscio', '#c81818', .02, .048, .104, .024, .084, .1052)
    for x in (-.17, .17):
        Tu(m, 'liscio', '#e8dcc0', (x, .065, .1), (x, .065, .128), .024, 14)
        Tu(m, 'metallo', '#c9a227', (x, .065, .128), (x, .065, .133), .011, 10)

    m = modello(P, 'fiori_bicchiere')
    rng = random.Random(83)
    Cil(m, 'vetro', '#bcd8dc', 0, 0, 0, .1, .03, 14, r1=.04)
    anello(m, 'vetro', '#e0f0f2', 0, .101, 0, .04, .002, 16, 3, 'xz')
    for i in range(13):
        a = i * 2.4
        d, h = .03 + rng.random() * .06, .17 + rng.random() * .09
        x, z = d * math.cos(a), d * math.sin(a)
        Tu(m, 'erba', '#4f7a34', (x * .2, .101, z * .2), (x, h, z), .0026, 4)
        t = ('#f4f0e8', '#e8c020', '#8a5ac8', '#d84a5a')[i % 4]
        for k in range(6):
            b = k * TAU / 6
            Sf(m, 'liscio', t, x + .012 * math.cos(b), h, z + .012 * math.sin(b), .009, .004, .009, 6, 3)
        bacca(m, '#e8a010', x, h + .004, z, .006)
        Sf(m, 'erba', '#5f8a3a', x * .65, h * .75, z * .65, .018, .004, .008, 5, 3)

    m = modello(P, 'poltrona_plaid')
    v, vs = '#5a6a4a', '#4a5a3c'
    for x in (-.34, .34):
        for z in (-.3, .3):
            Cil(m, 'legno', LEGNO, x, z, 0, .1, .02, 8, r1=.032)
    B(m, 'tessuto', v, -.4, .1, -.36, .4, .34, .36)
    B(m, 'tessuto', '#66774f', -.27, .34, -.2, .27, .45, .37)
    for sx in (-1, 1):
        a, b = sorted((sx * .27, sx * .4))
        B(m, 'tessuto', vs, a, .34, -.2, b, .56, .36)
        Tu(m, 'tessuto', vs, (sx * .345, .58, -.2), (sx * .345, .58, .365), .07, 12)
    poli(m, 'tessuto', vs, [(-.4, .34), (.4, .34), (.4, .86), (.28, 1.02), (-.28, 1.02), (-.4, .86)], -.36, -.2)
    Sf(m, 'tessuto', '#e8dcc0', -.03, .66, -.16, .19, .16, .07, 12, 7)
    B(m, 'tessuto', '#a82a2a', -.26, .452, .0, .2, .47, .385)                        # plaid sul sedile e giu'
    B(m, 'tessuto', '#a82a2a', -.26, .14, .385, .2, .47, .4)
    for x in (-.2, -.06, .08):
        B(m, 'tessuto', '#e8d8b0', x, .4705, .0, x + .025, .472, .385)
        B(m, 'tessuto', '#e8d8b0', x, .14, .4, x + .025, .4705, .402)
    for y in (.22, .34):
        B(m, 'tessuto', '#2a3a5a', -.26, y, .4005, .2, y + .018, .403)
    for i in range(12):
        x = -.25 + i * .04
        Tu(m, 'tessuto', '#a82a2a', (x, .14, .393), (x, .085, .396), .004, 3)

    m = modello(P, 'flaconi_acqua')
    Cil(m, 'legno', '#8a5a32', 0, 0, 0, .012, .13, 20)
    for x, z, r, h, t in ((-.055, -.02, .024, .085, '#8a4a18'), (.0, -.055, .02, .06, '#e8e4d8'), (-.01, .035, .018, .07, '#4a6a3a')):
        Cil(m, 'vetro', t, x, z, .012, .012 + h, r, 12)
        Cil(m, 'liscio', '#f0ead8', x, z, .012 + h * .25, .012 + h * .65, r * 1.04, 12)
        Cil(m, 'liscio', '#e8e4d8' if t != '#e8e4d8' else '#8a8a8a', x, z, .012 + h, .012 + h + .018, r * .6, 10)
    Cil(m, 'vetro', '#bcd8dc', .066, .02, .012, .11, .028, 14, r1=.035)
    disco(m, 'vetro', '#d8eef4', .066, .1105, .02, .03, .03, 14)
    B(m, 'tessuto', '#f4f0e8', .02, .012, .065, .08, .022, .11)

    m = modello(P, 'cappotto_anna')
    Cil(m, 'legno', LEGNO, 0, 0, 0, .03, .22, 16, r1=.19)
    Cil(m, 'legno', LEGNO, 0, 0, .03, 1.75, .025, 10)
    Sf(m, 'legno', LEGNO, 0, 1.77, 0, .045, .045, .045, 10, 6)
    for i in range(4):
        a = i * TAU / 4 + .4
        catena(m, 'legno', LEGNO, [(0, 1.62, 0), (.11 * math.cos(a), 1.63, .11 * math.sin(a)), (.14 * math.cos(a), 1.7, .14 * math.sin(a))], .012, 6)
    c = '#7a2434'

    def falda(y0, y1, w0, w1, d0, d1, z=.09):
        macello.solido(m, 'tessuto', c, [(-w0, y0, z - d0), (w0, y0, z - d0), (w0, y0, z + d0), (-w0, y0, z + d0),
                                         (-w1, y1, z - d1), (w1, y1, z - d1), (w1, y1, z + d1), (-w1, y1, z + d1)])

    falda(.6, 1.12, .27, .17, .065, .05)
    falda(1.12, 1.52, .17, .21, .05, .06)
    falda(1.52, 1.6, .21, .07, .06, .03)
    for sx in (-1, 1):
        Tu(m, 'tessuto', c, (sx * .19, 1.52, .09), (sx * .28, .95, .1), .055, 9, r1=.042)
        Tu(m, 'tessuto', '#5a1826', (sx * .281, .945, .1), (sx * .29, .9, .1), .045, 9)
        poli(m, 'tessuto', '#5a1826', [(sx * .005, 1.34), (sx * .1, 1.56), (sx * .03, 1.6)][::sx], .15, .162)
    for y in (1.3, 1.16, 1.02, .88):
        Sf(m, 'metallo', '#2a1a14', .025, y, .147 + (1.12 - y) * .03 if y < 1.12 else .147, .018, .018, .01, 8, 4)
    catena(m, 'tessuto', '#c8b8a0', [(-.06, 1.63, .08), (-.09, 1.52, .175), (-.07, 1.2, .175)], .028, 8)     # sciarpa

    m = modello(P, 'album_foto')
    B(m, 'pelle', '#5a1a1a', -.27, 0, -.17, .27, .012, .17)
    for sx in (-1, 1):
        a, b = sorted((sx * .006, sx * .258))
        B(m, 'cartone', '#3a3430', a, .012, -.16, b, .03, .16)
    Tu(m, 'metallo', '#c9a227', (0, .032, -.16), (0, .032, .16), .004, 6)
    k = 0
    for x in (.132, -.132):                                                            # pagine lette da +z: sinistra = x alta
        for z in (-.072, .072):
            k += 1
            B(m, 'liscio', '#f4f0e2', x - .085, .03, z - .058, x + .085, .0318, z + .058)
            MODELLI['album_foto'][2].append(('foto_album_%d' % k, [(x + .075, .0325, z + .048), (x - .075, .0325, z + .048),
                                                                  (x - .075, .0325, z - .048), (x + .075, .0325, z - .048)]))
            for sx in (-1, 1):
                for sz in (-1, 1):
                    B(m, 'metallo', '#c9a227', x + sx * .07, .033, z + sz * .043, x + sx * .082, .0342, z + sz * .054)


# ================================================================= scrittura
def costruisci():
    if MODELLI:
        return MODELLI
    f = figure_presepe()
    cornice('foto_giulia', .2, .26, '#8a5a32', '#c9a227')
    albero(), presepi(f)
    luminaria(6, 22, {4, 17}), luminaria(8, 28, {9, 10, 23}), luminaria(10, 34, {2, 19, 20})
    stella_cometa(), ghirlanda(), zampognaro(), festone_vetrina(), pupazzo_neve(), slitta(), pacchi(), cassetta_letterina(), manifesto_novena()
    neve()
    tavola(), sedie(), asse_lunga(), cornice('foto_anna', .2, .25, '#3a2416', '#b08d3c', True)
    piatto_vuoto(), piatto_pane(), piatto_maccheroni(), piatto_stocco(), piatto_cicoria(), piatto_nacatole()
    quaderni(), ingredienti(), industriali(), prologo()
    zeppole_e_lievito(), cucina(), giochi()
    return MODELLI


def meta_cartella(d):
    ip.meta(UNITY / 'interni.meta', d.with_name(d.name + '.meta'))


def copia(da, a, nome):
    for est in ('.obj', '.mtl'):
        shutil.copy(da / (nome + est), a / (nome + est))
        ip.meta(UNITY / 'interni' / ('bar_interno' + est + '.meta'), a / (nome + est + '.meta'))


def texture(cartelle):
    for da, a in cartelle:
        usate = {r.split('/')[-1] for f in da.glob('*.mtl') for r in f.read_text().split() if r.startswith('texture/')}
        for d in (da / 'texture', a / 'texture'):
            d.mkdir(exist_ok=True)
            for t in sorted(usate):
                shutil.copy(RADICE / 'obj_v3' / 'texture' / t, d / t)
        meta_cartella(a / 'texture')
        for t in sorted(usate):
            ip.meta(UNITY / 'interni' / 'texture' / 'legno.png.meta', a / 'texture' / (t + '.meta'))


def prodotti_da_scaffale():
    """I 4 articoli di Natale in prodotti/ (li richiama anche prodotti_v5.py, che svuota la cartella). Scritte come gli interni
    (x pre-specchiata): in Unity restano leggibili."""
    pv.USCITA.mkdir(parents=True, exist_ok=True)
    pv.UNITY.mkdir(parents=True, exist_ok=True)
    for nome, f in (('panettone', panettone_scatola), ('torrone', torrone), ('spumante', spumante), ('bibita', bibita)):
        if nome not in REG:                  # torrone, spumante e bibita sono gli stessi della tavola
            f(Mod(nome))
        pts = [p for _, v, _ in tutte_le_parti(nome) for p in v]
        d = [max(p[k] for p in pts) - min(p[k] for p in pts) for k in range(3)]
        assert d[0] <= .36 and d[1] <= .32 and d[2] <= .3, (nome, d)
        iv.scrivi(nome, pv.USCITA)
        copia(pv.USCITA, pv.UNITY, nome)
    texture([(pv.USCITA, pv.UNITY)])


def punto(nome, x, y, z, rot=0):
    return dict(nome=nome, x=round(x, 3), y=round(y, 3), z=round(z, 3), rot=rot)


def main():
    costruisci()
    dati, cartelle = [], {}
    for nome, (sotto, m, quads, pivot) in MODELLI.items():
        da, a = RADICE / 'obj_v5' / sotto, UNITY / sotto
        da.mkdir(parents=True, exist_ok=True)
        a.mkdir(parents=True, exist_ok=True)
        cartelle[da] = a
        iv.scrivi(nome, da)
        if quads:
            macello.appendi_quad(da, nome, quads)
        copia(da, a, nome)
        pts = [p for _, v, _ in tutte_le_parti(nome) for p in v] + [p for _, q in quads for p in q]
        lo, hi = [min(p[i] for p in pts) for i in range(3)], [max(p[i] for p in pts) for i in range(3)]
        dati.append(dict(nome=nome, percorso='Models/v5/%s/%s' % (sotto, nome), dimensioni=[round(b - c, 3) for c, b in zip(lo, hi)],
                         min=[round(v, 3) for v in lo], pivot=pivot, triangoli=conta_tri(nome) + 2 * len(quads), foto=[q for q, _ in quads]))
    for a in cartelle.values():
        meta_cartella(a)
    texture(cartelle.items())
    prodotti_da_scaffale()

    posti = [punto(n, x, .786, z, r) for n, (x, z, r) in POSTI.items()]
    posti.append(punto('foto_anna', -.25, .786, .4, 160))
    posti += [punto('piatto_%d' % (i + 1), x, .786, z) for i, (x, z) in enumerate(PIATTI)]
    posti.append(punto('sedia_anna', 0, 0, .74, 180))
    posti.append(punto('asse_lunga', ASSE_X, 0, 0))
    posti += [punto('sedia_extra_%d' % (i + 1), x, 0, z, r) for i, (x, z, r) in enumerate(SEDIE_EXTRA)]
    out = dict(modelli=dati, posti=posti, piatti=['piatto_pane', 'piatto_maccheroni', 'piatto_stocco', 'piatto_cicoria', 'piatto_nacatole'],
               punta_albero=punto('punta_albero', 0, 1.78, 0), passo_bambina=.38, passo_adulto=.68, scarto_impronte=.09)
    testo = json.dumps(out, indent=1)
    for d in (RADICE / 'obj_v5' / 'natale', UNITY / 'natale'):
        (d / 'natale.json').write_text(testo, newline='\n')
    ip.meta(UNITY / 'interni' / 'interni.json.meta', UNITY / 'natale' / 'natale.json.meta')

    tri = {d['nome']: d['triangoli'] for d in dati}
    for d in dati:
        print('{:24s} {:6d}  {}'.format(d['nome'], d['triangoli'], d['dimensioni']))
    completa = tri['tavola'] + tri['sedia_scialle'] + tri['foto_anna'] + sum(tri[p] for p in out['piatti'])
    print('tavola completa:', completa)
    assert completa <= 25000 and tri['albero'] <= 6000 and all(tri['luminaria_%d' % L] <= 2000 for L in (6, 8, 10))
    assert all(d['triangoli'] <= 2000 for d in dati if d['nome'] in ('piatto_zeppole', 'ing_lievito') or '/natale/cucina/' in d['percorso'] or '/natale/giochi/' in d['percorso'])
    assert all(d['triangoli'] <= 3000 for d in dati if d['percorso'].startswith('Models/v5/prologo'))


def controlla():
    """Compenetrazioni tra oggetti diversi della tavola apparecchiata (e allungata)."""
    costruisci()
    n = 0
    for scena, piatti in (('scena_vera', ['piatto_pane', 'piatto_maccheroni', 'piatto_stocco', 'piatto_cicoria', 'piatto_nacatole']),
                          ('scena_zeppole', ['piatto_zeppole', 'ing_lievito']), ('scena_confezionata', ['panettone_fette', 'lasagne_vaschetta', 'lasagne_surgelate', 'bibita', 'spumante'])):
        m = Mod(scena)
        M = lambda k: MODELLI[k][1]
        m.ins(M('tavola'))
        m.ins(M('sedia_scialle'), 0, 0, .74, 180)
        m.ins(M('foto_anna'), -.25, .786, .4, 160)
        for p, (x, z) in zip(piatti, PIATTI):
            m.ins(M(p), x, .786, z)
        if scena == 'scena_vera':
            m.ins(M('asse_lunga'), ASSE_X)
            for i, (x, z, r) in enumerate(SEDIE_EXTRA):
                m.ins(M('sedia_spaiata_%d' % (i + 1)), x, 0, z, r)
        ss = [cb.Solido(via[0] if via else scena, bool(via), riga, v, t) for via, riga, fn, v, t in cb.piatti(scena) if len(t)]
        peggio = {}
        for i, a in enumerate(ss):
            for b in ss[i + 1:]:
                if a.g != b.g and (p := cb.profondita(a, b)) > .005:
                    k = (a.g, b.g)
                    peggio[k] = max(peggio.get(k, 0), p)
        print('==', scena, len(peggio), 'coppie compenetrate', {k: round(v * 100, 1) for k, v in peggio.items()})
        n += len(peggio)
    sys.exit(1 if n else 0)


if __name__ == '__main__':
    controlla() if CHECK else main()
