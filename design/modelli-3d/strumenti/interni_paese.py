#!/usr/bin/env python3
"""v5: gli interni dei luoghi del paese in cui si entra con la dissolvenza: chiesa, panificio, macelleria, fioraia, setta, piu' il macello del finale (macello.py).

Uso: python3 interni_paese.py  ->  design/modelli-3d/obj_v5/interni/{chiesa,panificio,macelleria,fioraia,setta}_interno.{obj,mtl},
     candela_accesa / candela_spenta, interni.json; copia tutto (con i .meta) in Assets/Resources/Models/v5/interni/.
Controlli: controlla_interni.py (compenetrazioni, complanari, stanza chiusa, punti raggiungibili). Render: render_interni.py.

Coordinate come il bar (vedi interni_v5.py): coordinate STANZA, origine nell'angolo sud-ovest, x verso est, z verso nord,
y = 0 pavimento, porta nel muro sud (z = 0). In Unity il modello si posa all'origine della stanza senza rotazione.
rot = yaw in gradi come Quaternion.Euler(0, rot, 0): 0 guarda +z (nord), 90 +x (est), 180 -z (sud), 270 -x (ovest).

FORMATO di interni.json (leggibile con JsonUtility):
{ "stanze": [ {
    "nome": "panificio_interno",                    // nome del modello in Models/v5/interni
    "chiave": "panificio",                          // chiesa | panificio | macelleria | fioraia | setta
    "larghezza": 6.0, "profondita": 5.0, "altezza": 3.0,
    "porta": {"x": 4.8, "larghezza": 1.0, "altezza": 2.2},     // centro del varco nel muro sud
    "spawn": {"x": 4.8, "y": 0, "z": 1.0, "rot": 0},           // dove compare il giocatore
    "scatole": [ {"nome": "banco", "cx":..,"cy":..,"cz":.., "dx":..,"dy":..,"dz":..} ],   // collisioni arredi: centro e dimensioni (muri esclusi)
    "punti":   [ {"nome": "cassa", "x":..,"y":..,"z":.., "rot":..} ],
    "luci":    [ {"x":..,"y":..,"z":.., "colore": "#ffc070", "raggio": 4.0, "intensita": 1.0} ]
} ] }
Punti: negozi = negoziante, cliente, banco, cassa, merce_1..n (y = piano su cui posare il prodotto, rot = verso cui sta il fronte).
       chiesa = altare, ambone, offerte, candela_1..n (posare candela_accesa o candela_spenta a (x,y,z)), confessionale, scomparsi,
       registro, madonna, acquasantiera, panca_<fila>_<posto> (fila 1 = davanti all'altare, posto 1..6 da ovest; y = seduta).
       setta = predicatore, predicatore_2, rinfresco, offerte, catino, giradischi, sedia_<fila>_<posto> (fila 1 = davanti alla pedana),
               divano_1..4 (y = seduta), pista_1..6.
Nella chiesa la scatola "pedana" (alta 12 cm) e' il gradino del presbiterio: ci si sale con lo stepOffset del giocatore.
"""
import json
import math
import random
import shutil
import sys
import uuid

import interni_v5 as iv
import macello
from genera import _orienta
from geo import Mod, cross, sub, tutte_le_parti
from interni_v5 import B, Cil, Qd, Sf, Tu

USCITA, UNITY = iv.USCITA, iv.UNITY
STANZE = []


# ----------------------------------------------------------------- muri con vani di qualsiasi forma
def rett(a0, a1, y0, y1):
    return {'a': [a0, a1], 'lo': lambda a: y0, 'hi': lambda a: y1}


def arco(a0, a1, y0, imposta, n=12):
    """Vano ad arco a tutto sesto: stipiti fino a 'imposta', poi semicerchio."""
    c, r = (a0 + a1) / 2, (a1 - a0) / 2
    return {'a': [c - r * math.cos(i * math.pi / n) for i in range(n + 1)], 'lo': lambda a: y0,
            'hi': lambda a: imposta + math.sqrt(max(r * r - (a - c) ** 2, 0))}


def tondo(c, yc, r, n=16):
    return {'a': [c - r * math.cos(i * math.pi / n) for i in range(n + 1)], 'lo': lambda a: yc - math.sqrt(max(r * r - (a - c) ** 2, 0)),
            'hi': lambda a: yc + math.sqrt(max(r * r - (a - c) ** 2, 0))}


# pareti: sud, nord, ovest, est. (asse, verso dell'esterno)
def lati(W, D):
    return {'S': ('z', 0, W, -1), 'N': ('z', D, W, 1), 'W': ('x', 0, D, -1), 'E': ('x', W, D, 1)}


def P(asse, c, a, y, n=0.0):
    return iv.P(asse, c, a, y, n)


def muro(m, mat, t, asse, c, s, a0, a1, y0, alto, buchi=(), extra=()):
    """Parete piana verso l'interno da y0 ad 'alto' (numero o funzione di a), ritagliata dai vani."""
    top = alto if callable(alto) else (lambda a: alto)
    bp = sorted({round(v, 5) for v in [a0, a1, *extra] + [v for h in buchi for v in h['a']] if a0 - 1e-6 <= v <= a1 + 1e-6})
    for u0, u1 in zip(bp, bp[1:]):
        mid = (u0 + u1) / 2
        cl = lambda v, u: min(max(v, y0), top(u))
        cur = (y0, y0)
        for h in sorted((h for h in buchi if h['a'][0] < mid < h['a'][-1]), key=lambda h: h['lo'](mid)):
            lo = (cl(h['lo'](u0), u0), cl(h['lo'](u1), u1))
            if max(lo[0] - cur[0], lo[1] - cur[1]) > 1e-4:
                Qd(m, mat, t, P(asse, c, u0, cur[0]), P(asse, c, u1, cur[1]), P(asse, c, u1, lo[1]), P(asse, c, u0, lo[0]), P(asse, c, mid, y0, -s))
            cur = (max(cur[0], cl(h['hi'](u0), u0)), max(cur[1], cl(h['hi'](u1), u1)))
        su = (max(top(u0), cur[0]), max(top(u1), cur[1]))
        if max(su[0] - cur[0], su[1] - cur[1]) > 1e-4:
            Qd(m, mat, t, P(asse, c, u0, cur[0]), P(asse, c, u1, cur[1]), P(asse, c, u1, su[1]), P(asse, c, u0, su[0]), P(asse, c, mid, y0, -s))


def contorno(h):
    """Poligono (a, y) del vano, antiorario."""
    pts = [(a, h['lo'](a)) for a in h['a']] + [(a, h['hi'](a)) for a in reversed(h['a'])]
    return [p for i, p in enumerate(pts) if math.dist(p, pts[i - 1]) > 1e-4]


def spalle(m, mat, t, asse, c, s, h, prof):
    pts = contorno(h)
    ca, cy = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
    for i, (a, y) in enumerate(pts):
        a2, y2 = pts[i - 1]
        Qd(m, mat, t, P(asse, c, a, y), P(asse, c, a2, y2), P(asse, c, a2, y2, s * prof), P(asse, c, a, y, s * prof), P(asse, c, ca, cy, s * prof / 2))


def riempi(m, mat, t, asse, c, s, h, n, e=0):
    """Chiude il vano con un piano a profondita' n (verso l'esterno)."""
    for u0, u1 in zip(h['a'], h['a'][1:]):
        Qd(m, mat, t, P(asse, c, u0, h['lo'](u0), s * n), P(asse, c, u1, h['lo'](u1), s * n),
           P(asse, c, u1, h['hi'](u1), s * n), P(asse, c, u0, h['hi'](u0), s * n), P(asse, c, (u0 + u1) / 2, 1, -s * 9), e)


def trave(m, mat, t, p0, p1, largo, alto):
    """Trave a sezione rettangolare tra due punti (capriate, falde)."""
    d = sub(p1, p0)
    u = cross(d, (0, 1, 0) if abs(d[0]) + abs(d[2]) > 1e-6 else (1, 0, 0))
    w = cross(u, d)
    u = [v * largo / 2 / math.hypot(*u) for v in u]
    w = [v * alto / 2 / math.hypot(*w) for v in w]
    v = [tuple(p[k] + i * u[k] + j * w[k] for k in range(3)) for p in (p0, p1) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
    tri = []
    for q in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        tri += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
    m.add(mat, t, v, _orienta(v, tri))


# ----------------------------------------------------------------- stanza
class Stanza:
    def __init__(self, nome, W, D, H, porta_x, porta_w=1.0, porta_h=2.2):
        self.m, self.nome, self.W, self.D, self.H = Mod(nome), nome, W, D, H
        self.porta = dict(x=porta_x, larghezza=porta_w, altezza=porta_h)
        self.scatole, self.punti, self.luci = [], [], []
        self.spawn, self.quads = None, []                 # quads: foto su oggetti separati (macello.py)
        STANZE.append(self)

    def ins(self, p, x, z, rot=0, y=0.0, coll=None, s=1.0):
        """Posa un pezzo; coll = nome della scatola di collisione (dai suoi limiti), None = non collide."""
        self.m.ins(p, x, y, z, rot, s)
        if coll:
            pts = [q for _, v, _ in tutte_le_parti(p.nome, (math.radians(rot), s, x, y, z)) for q in v]
            lo, hi = [min(q[i] for q in pts) for i in range(3)], [max(q[i] for q in pts) for i in range(3)]
            self.scatola(coll, lo, hi)

    def scatola(self, nome, lo, hi):
        c, d = [(a + b) / 2 for a, b in zip(lo, hi)], [b - a for a, b in zip(lo, hi)]
        self.scatole.append(dict(nome=nome, **{k: round(v, 3) for k, v in zip(('cx', 'cy', 'cz', 'dx', 'dy', 'dz'), c + d)}))

    def punto(self, nome, x, y, z, rot=0):
        self.punti.append(dict(nome=nome, x=round(x, 3), y=round(y, 3), z=round(z, 3), rot=rot))

    def luce(self, x, y, z, colore='#ffc070', raggio=4.0, intensita=1.0):
        self.luci.append(dict(x=x, y=y, z=z, colore=colore, raggio=raggio, intensita=intensita))

    def dati(self):
        return dict(nome=self.nome, chiave=self.nome.split('_')[0], larghezza=self.W, profondita=self.D, altezza=self.H, porta=self.porta,
                    spawn=self.spawn or dict(x=self.porta['x'], y=0, z=1.0, rot=0), scatole=self.scatole, punti=self.punti, luci=self.luci)


# ----------------------------------------------------------------- pezzi piccoli
def vaso(m, x, y, z, r, rng, tipo='foglie', coccio='#a9603c'):
    """Vaso troncoconico con terra e pianta: 'foglie', 'fiori', 'piantina', 'aromi', 'alta'."""
    h = r * 1.6
    Cil(m, 'cemento', coccio, x, z, y, y + h, r * .72, 8, r1=r)
    Cil(m, 'cemento', coccio, x, z, y + h - r * .22, y + h + .005, r * 1.1, 8)
    Cil(m, 'terra', '#3f2d1f', x, z, y + h + .005, y + h + .012, r * .92, 8)
    top = y + h + .012
    verdi = ['#4f7a34', '#5f8a3a', '#3f6a30', '#73994a']
    if tipo == 'piantina':
        for k in range(3):
            a = k * 2.1 + rng.random()
            Sf(m, 'erba', rng.choice(verdi), x + r * .35 * math.cos(a), top + .03, z + r * .35 * math.sin(a), r * .32, .012, r * .22, 5, 3)
        Cil(m, 'erba', '#4f7a34', x, z, top, top + .035, .004, 4)
        return
    n, alt = {'foglie': (5, .12), 'fiori': (4, .14), 'aromi': (6, .1), 'alta': (8, .42)}[tipo]
    fiore = rng.choice(['#b8404a', '#d8a93a', '#d8d4c8', '#8a5aa8', '#c96a3a'])
    for k in range(n):
        a, q = k * 2.4 + rng.random(), rng.random()
        d = r * (.25 + .65 * q) * (.6 if tipo == 'alta' else 1)
        px, pz, py = x + d * math.cos(a), z + d * math.sin(a), top + .03 + alt * (rng.random() if tipo != 'alta' else (k + 1) / n)
        Tu(m, 'erba', '#46602c', (x, top, z), (px, py, pz), .004, 3)
        fr = r * (.22 if tipo == 'aromi' else .42)
        Sf(m, 'erba', rng.choice(verdi), px, py, pz, fr * 1.2, fr * .5, fr * .85, 5, 3)
        if tipo == 'fiori' and k % 2 == 0:
            Sf(m, 'liscio', fiore, px, py + fr * .6, pz, r * .22, r * .14, r * .22, 5, 3)


def cassetta(m, x, y, z, w, d, h, legno='#a8814c'):
    """Cassetta di legno a doghe, aperta, centro in (x, z), base y."""
    B(m, 'legno', legno, x - w / 2, y, z - d / 2, x + w / 2, y + .015, z + d / 2)
    for sx in (-1, 1):
        for sz in (-1, 1):
            B(m, 'legno', '#80602f', x + sx * (w / 2 - .03), y + .015, z + sz * (d / 2 - .03), x + sx * (w / 2), y + h, z + sz * (d / 2))
    for y0 in (y + .025, y + h - .07):
        for sz in (-1, 1):
            B(m, 'legno', legno, x - w / 2 + .03, y0, z + sz * (d / 2 - .012), x + w / 2 - .03, y0 + .06, z + sz * (d / 2 - .001))
        for sx in (-1, 1):
            B(m, 'legno', legno, x + sx * (w / 2 - .012), y0, z - d / 2 + .03, x + sx * (w / 2 - .001), y0 + .06, z + d / 2 - .03)


def pagnotta(m, x, y, z, rng, tipo=0):
    """0 pagnotta tonda, 1 filone, 2 ciambella (pane di casa calabrese), 3 panino."""
    t = rng.choice(['#c98f4a', '#b77c3a', '#d4a05c', '#a96c30'])
    if tipo == 0:
        Sf(m, 'crosta', t, x, y + .06, z, .11, .062, .11, 9, 5)
        B(m, 'liscio', '#e6c890', x - .06, y + .118, z - .006, x + .06, y + .124, z + .006)
    elif tipo == 1:
        Sf(m, 'crosta', t, x, y + .045, z, .06, .047, .17, 8, 5)
        for k in (-1, 0, 1):
            B(m, 'liscio', '#e6c890', x - .025, y + .087, z + k * .06 - .006, x + .025, y + .093, z + k * .06 + .006)
    elif tipo == 2:
        for k in range(10):
            a = k * math.pi / 5
            Sf(m, 'crosta', t, x + .085 * math.cos(a), y + .035, z + .085 * math.sin(a), .042, .036, .042, 6, 4)
    else:
        Sf(m, 'crosta', t, x, y + .033, z, .055, .035, .045, 8, 4)


def sacco(m, x, z, rng, y=0.0, r=.2, h=.55):
    t = rng.choice(['#cdbb8e', '#c2ad7c', '#d6c79e'])
    Cil(m, 'tessuto', t, x, z, y, y + h * .65, r, 12, r1=r * 1.04)
    Cil(m, 'tessuto', t, x, z, y + h * .65, y + h * .88, r * 1.04, 12, r1=r * .45)
    Cil(m, 'tessuto', '#6a4a2a', x, z, y + h * .86, y + h * .9, r * .48, 8)
    Cil(m, 'tessuto', t, x, z, y + h * .9, y + h, r * .42, 8, r1=r * .62)
    Cil(m, 'stampa_a', '#8a3a2a', x, z, y + h * .28, y + h * .46, r * 1.05, 12)


def registratore(m, x, y, z):
    """Registratore di cassa anni 90, tasti verso +z."""
    B(m, 'liscio', '#cfc6a8', x - .2, y, z - .18, x + .2, y + .09, z + .18)
    B(m, 'liscio', '#bfb595', x - .2, y + .09, z - .18, x + .2, y + .23, z - .03)
    B(m, 'vetro', '#1b3a2a', x - .12, y + .16, z - .03, x + .12, y + .215, z - .024, e=1)
    for i in range(4):
        for j in range(3):
            B(m, 'liscio', '#6a6a60' if j else '#e8e4d4', x - .16 + i * .06, y + .09, z + .0 + j * .048, x - .12 + i * .06, y + .108, z + .034 + j * .048)
    B(m, 'liscio', '#8a3a2a', x + .1, y + .09, z + .0, x + .17, y + .108, z + .13)


def bilancia(m, x, y, z):
    """Bilancia a piatto con quadrante, quadrante verso +z."""
    B(m, 'metallo', '#c9c4b4', x - .13, y, z - .11, x + .13, y + .08, z + .11)
    Cil(m, 'metallo', '#8d9499', x, z + .03, y + .08, y + .11, .02, 8)
    Cil(m, 'metallo', '#c8cdd0', x, z + .03, y + .11, y + .125, .12, 16)
    B(m, 'metallo', '#c9c4b4', x - .09, y + .08, z - .1, x + .09, y + .3, z - .07)
    Tu(m, 'liscio', '#f4f1e6', (x, y + .24, z - .07), (x, y + .24, z - .062), .065, 14)
    Tu(m, 'liscio', '#b3322a', (x, y + .24, z - .058), (x + .035, y + .275, z - .058), .004, 4)


def cornicetta(m, asse, c, s, a, y, w, h, tinta, telaio='#4a2f1a'):
    """Quadro a parete (dal lato interno)."""
    iv.bx(m, 'legno', telaio, asse, c, a - w / 2 - .03, y - .03, -s * .001, a + w / 2 + .03, y + h + .03, -s * .022)
    iv.bx(m, 'stampa_b', tinta, asse, c, a - w / 2, y, -s * .022, a + w / 2, y + h, -s * .027)


def pavimento(m, W, D, passo, t1, t2, mat='piastrelle'):
    B(m, 'cemento', '#5a5248', 0, -.04, 0, W, -.02, D)
    for i in range(int(math.ceil(W / passo))):
        for j in range(int(math.ceil(D / passo))):
            x0, z0 = i * passo, j * passo
            x1, z1 = min(x0 + passo, W), min(z0 + passo, D)
            if x1 - x0 > .01 and z1 - z0 > .01:
                m.add(mat, t1 if (i + j) % 2 else t2, *iv.lastra(x0 + .002, 0, z0 + .002, x1 - .002, 0, z1 - .002, (W / 2, 1, D / 2)))


def guscio_negozio(st, zoc_mat, zoc_t, alto_t, h_zoc, finestre, travi='#4a3222', soffitto='#d8ceb4', porta_t='#3d2a1c', tenda='#8a3a30'):
    """Muri (zoccolatura + intonaco), soffitto con travi, porta a vetri a sud e finestre sul muro sud (a0, a1, y0, y1)."""
    m, W, D, H, pt = st.m, st.W, st.D, st.H, st.porta
    ps = (pt['x'] - pt['larghezza'] / 2, pt['x'] + pt['larghezza'] / 2)
    buchi_s = [rett(*ps, 0, pt['altezza'])] + [rett(*f) for f in finestre]
    for k, (asse, c, L, s) in lati(W, D).items():
        bu = buchi_s if k == 'S' else []
        muro(m, zoc_mat, zoc_t, asse, c, s, 0, L, 0, h_zoc, bu)
        muro(m, 'intonaco', alto_t, asse, c, s, 0, L, h_zoc, H, bu)
        # cimasa della zoccolatura
        vani = [(h['a'][0], h['a'][-1]) for h in bu if h['lo'](h['a'][0]) < h_zoc < h['hi'](h['a'][0]) + .05]
        for a0, a1 in iv.tagli(0 if asse == 'z' else .025, L if asse == 'z' else L - .025, vani, .1):
            iv.bx(m, 'legno', travi, asse, c, a0, h_zoc - .02, 0, a1, h_zoc + .025, -s * .025)
    m.add('intonaco', soffitto, *iv.lastra(0, H, 0, W, H, D, (W / 2, 1, D / 2)))
    n = int(D / 1.2)
    for i in range(n):
        z = (i + .5) * D / n
        B(m, 'legno', travi, 0, H - .12, z - .07, W, H + .02, z + .07)
    iv.porta_int(m, 'z', 0, -1, ps[0], ps[1], pt['altezza'], porta_t, travi, vetro=True)
    px = pt['x']
    B(m, 'stampa_a', '#d8ceb4', px - .22, 1.55, .015, px + .22, 1.75, .026)                          # cartello APERTO
    B(m, 'liscio', '#8a2a20', px - .17, 1.62, .026, px + .17, 1.68, .03)
    for f in finestre:
        iv.finestra_int(m, 'z', 0, -1, f[0], f[1], f[2], f[3], porta_t, tenda, cielo='#3a4a54', tenda_h=.5)
    # zerbino
    B(m, 'tessuto', '#5a4a30', px - .4, .001, .08, px + .4, .012, .55)


def lampada(nome, H, tinta='#2f5d46', filo=.35):
    """Lampada a campana appesa: origine sul pavimento sotto il punto di attacco al soffitto."""
    m = Mod(nome)
    y = H - filo
    Tu(m, 'metallo', '#1b1b1d', (0, y, 0), (0, H - .005, 0), .006, 5)
    Cil(m, 'metallo', tinta, 0, 0, y - .16, y, .2, 14, r1=.04)
    Cil(m, 'liscio', '#ffd9a0', 0, 0, y - .175, y - .16, .15, 12, e=2)
    return m


# ================================================================= PANIFICIO
def mensola_merce(nome, L=1.6, legno='#7a5230'):
    """Scaffaletto basso per la merce in vendita: piani liberi a 0,55 e 1,0. Fronte +z, retro a z=-0.2."""
    m = Mod(nome)
    for sx in (-1, 1):
        B(m, 'legno', legno, sx * (L / 2) - .02, 0, -.2, sx * (L / 2) + .02, 1.45, .2)
    B(m, 'legno', '#5a3a22', -L / 2 + .02, 0, -.2, L / 2 - .02, 1.45, -.18)
    for y in (.12, .55, 1.0, 1.43):
        B(m, 'legno', legno, -L / 2 + .02, y - .035, -.18, L / 2 - .02, y, .19)
        B(m, 'legno', '#5a3a22', -L / 2 + .02, y - .05, .19, L / 2 - .02, y + .02, .205)
    return m


def banco_pane():
    """Banco 3,6 x 0,7 con vetrina aperta sul davanti (pane sui vassoi), piano di marmo. Fronte +z = clienti."""
    m, rng = Mod('pan_banco'), random.Random(3)
    L = 1.8
    B(m, 'gomma', '#2a241e', -L, 0, -.33, L, .08, .3)
    B(m, 'legno', '#8a5a32', -L, .08, -.35, L, .5, .35)
    for i in range(7):
        u = -L + i * 2 * L / 7
        B(m, 'legno', '#a8743f', u + .04, .12, .35, u + 2 * L / 7 - .04, .46, .366)
    # vetrina: a sinistra (x 0.. -L visto dal cliente) aperta sul pane, a destra piano pieno per cassa e bilancia
    B(m, 'legno', '#8a5a32', -L, .5, -.35, .4, .54, .35)
    B(m, 'legno', '#8a5a32', -L, .54, -.35, .4, 1.0, -.31)
    for u in (-L, -1.08, -.37, .36):
        B(m, 'metallo', '#b08d3c', u, .54, .31, u + .035, 1.0, .345)
    B(m, 'metallo', '#b08d3c', -L + .035, .965, .31, .36, 1.0, .345)
    B(m, 'legno', '#c9a26a', -L + .06, .74, -.31, .33, .755, .24)                                  # ripiano interno
    for k, x in enumerate((-1.6, -1.34, -.88, -.62, -.16, .12)):
        pagnotta(m, x, .755, -.04, rng, (0, 1, 3, 2, 0, 1)[k])
        for j in range(2):
            pagnotta(m, x - .06 + j * .12, .54, .1 - j * .2, rng, 3)
    B(m, 'liscio', '#fff0c8', -L + .05, .95, -.3, .33, .965, -.27, e=2)
    B(m, 'legno', '#8a5a32', .4, .5, -.35, L, 1.0, .35)
    for i in range(2):
        u = .4 + i * .7
        B(m, 'legno', '#a8743f', u + .05, .55, .35, u + .65, .95, .366)
    B(m, 'pietra', '#d8d2c0', -L, 1.0, -.37, L, 1.05, .39)
    registratore_mod(m, 1.3, 1.05, -.06)
    bilancia(m, .72, 1.05, -.05)
    return m


def registratore_mod(m, x, y, z):
    """La cassa guarda il negoziante (-z)."""
    s = Mod(m.nome + '_cassa')
    registratore(s, 0, 0, 0)
    m.ins(s, x, y, z, 180)


def scaffale_pane():
    """Scaffale del pane 3,2 m a ripiani inclinati di ceste e pagnotte. Fronte +z, retro a z=-0.22."""
    m, rng = Mod('pan_scaffale'), random.Random(11)
    L = 1.6
    for u in (-L, 0, L):
        B(m, 'legno', '#5a3a22', u - .03, 0, -.22, u + .03, 2.2, .2)
    B(m, 'legno', '#3a2616', -L, 0, -.22, L, 2.2, -.2)
    for k, y in enumerate((.45, .95, 1.4, 1.85)):
        for u0, u1 in ((-L + .03, -.03), (.03, L - .03)):
            B(m, 'legno', '#9a6f3c', u0, y - .03, -.2, u1, y, .2)
            B(m, 'legno', '#80602f', u0, y, .18, u1, y + .05, .205)
            x = u0 + .18
            tipo = rng.randrange(3)
            while x < u1 - .12:
                pagnotta(m, x, y, -.02, rng, tipo)
                x += (.26, .15, .29)[tipo]
    B(m, 'legno', '#5a3a22', -L - .04, 2.2, -.22, L + .04, 2.26, .22)
    return m


def forno():
    """Forno a legna a vista: base in mattoni, bocca ad arco con brace, cappa fino a y=3. Fronte +z, retro a z=-0.6; largo 1,8."""
    m, rng = Mod('pan_forno'), random.Random(13)
    matt = ['#a4583c', '#8f4a34', '#b06a48', '#96523a']
    B(m, 'pietra', '#8a8578', -.9, 0, -.6, .9, .12, .6)
    for sx in (-1, 1):                                                        # spalle della legnaia
        B(m, 'mattone', '#a4583c', sx * .9, .12, -.6, sx * .55, .82, .58)
    B(m, 'mattone', '#8f4a34', -.55, .12, -.6, .55, .82, -.4)
    for i in range(14):
        x, y = -.46 + (i % 5) * .22 + (i // 5) * .05, .19 + (i // 5) * .13
        Tu(m, 'legno', rng.choice(['#7a5230', '#96683c', '#6b4426']), (x, y, -.38), (x, y, .4 + rng.random() * .1), .065, 7)
    B(m, 'pietra', '#b8b2a0', -.94, .82, -.6, .94, .9, .66)                    # piano
    bocca = arco(-.38, .38, .9, 1.1, 10)
    muro(m, 'mattone', '#a4583c', 'z', .5, -1, -.9, .9, .9, 1.9, [bocca])
    spalle(m, 'mattone', '#4a2a1c', 'z', .5, -1, bocca, .55)
    riempi(m, 'liscio', '#140c08', 'z', .5, -1, bocca, .55)
    for sx in (-1, 1):
        B(m, 'mattone', '#96523a', sx * .9, .9, -.6, sx * .86, 1.9, .49)
    B(m, 'mattone', '#8f4a34', -.86, .9, -.6, .86, 1.9, -.56)
    for i in range(11):                                                        # ghiera di mattoni
        a = math.pi * (i + .5) / 11
        trave(m, 'mattone', matt[i % 4], (.4 * math.cos(a), 1.1 + .4 * math.sin(a), .53), (.55 * math.cos(a), 1.1 + .55 * math.sin(a), .53), .105, .06)
    for i in range(9):                                                         # brace e fiamme
        x, z = -.28 + i * .07, .14 + rng.random() * .2
        Sf(m, 'liscio', rng.choice(['#ff7a1a', '#ff5510', '#ffb030']), x, .925, z, .045, .022, .045, 6, 3, e=2)
    for x in (-.14, .02, .17):
        Cil(m, 'liscio', '#ff9a20', x, .08, .93, 1.07, .04, 6, r1=.004, e=2)
    Tu(m, 'legno', '#4a2f1a', (-.3, .95, .1), (.26, .97, .26), .035, 6)
    B(m, 'pietra', '#b8b2a0', -.96, 1.9, -.6, .96, 1.98, .56)
    trave(m, 'intonaco', '#c9bfa3', (0, 1.98, -.1), (0, 2.45, -.28), 1.4, .55)
    B(m, 'intonaco', '#c9bfa3', -.38, 2.3, -.6, .38, 2.995, -.14)
    # pala appoggiata
    Tu(m, 'legno', '#a8814c', (-1.02, .02, .7), (-.99, 1.75, .56), .018, 6)
    B(m, 'legno', '#a8814c', -1.13, 1.7, .555, -.89, 2.05, .575)
    return m


def madia():
    """Madia: cassone del pane con coperchio e gambe tornite, sopra farina e matterello. Fronte +z, 1,2 x 0,5."""
    m = Mod('pan_madia')
    for x in (-.52, .52):
        for z in (-.18, .18):
            Cil(m, 'legno', '#6b4426', x, z, 0, .45, .025, 8, r1=.04)
    B(m, 'legno', '#8a5a32', -.6, .45, -.25, .6, .82, .25)
    for x in (-.55, .05):
        B(m, 'legno', '#a8743f', x, .5, .25, x + .5, .77, .264)
    B(m, 'legno', '#9a6a3a', -.62, .82, -.27, .62, .86, .27)
    B(m, 'tessuto', '#e8e0cc', -.45, .86, -.18, .2, .866, .2)
    Sf(m, 'liscio', '#efe8d4', -.25, .875, .0, .14, .035, .12, 9, 4)
    Tu(m, 'legno', '#c9a26a', (.3, .885, -.15), (.3, .885, .17), .025, 8)
    Sf(m, 'crosta', '#e0c48a', -.02, .89, .05, .09, .035, .07, 8, 4)
    return m


def panificio():
    st = Stanza('panificio_interno', 6.0, 5.0, 3.0, 4.8)
    m, W, D, H, rng = st.m, st.W, st.D, st.H, random.Random(21)
    pavimento(m, W, D, .4, '#b5663f', '#a4583c')
    guscio_negozio(st, 'piastrelle_muro', '#d8ceb0', '#d9c49a', 1.3, [(1.0, 3.2, .95, 2.2)])
    st.ins(banco_pane(), 1.84, 2.65, 180, coll='banco')
    st.ins(scaffale_pane(), 1.9, D - .25, 180, coll='scaffale_pane')
    st.ins(forno(), 4.84, D - .64, 180, coll='forno')
    st.ins(madia(), W - .3, 2.7, 270, coll='madia')
    sk = Mod('pan_sacchi')
    for x, z in ((0, 0), (-.01, .43), (0, .86)):
        sacco(sk, x, z, rng)
    sacco(sk, -.01, .22, rng, .555, .17, .4)
    st.ins(sk, W - .24, .9, 0, coll='sacchi')
    sk2 = Mod('pan_sacchi_retro')
    sacco(sk2, 0, 0, rng)
    sacco(sk2, .43, .02, rng, h=.5)
    st.ins(sk2, .3, 3.45, 0, coll='sacchi_retro')
    st.ins(mensola_merce('pan_merce', 1.6), .23, 1.25, 90, coll='scaffale_merce')
    # cestone di filoni vicino alla vetrina
    c = Mod('pan_cesto')
    Cil(c, 'cartone', '#a8814c', 0, 0, 0, .5, .2, 14, r1=.26)
    Cil(c, 'cartone', '#80602f', 0, 0, .5, .54, .275, 14)
    for k in range(9):
        a = k * .7
        d = .05 + .1 * (k % 3) / 2
        Tu(c, 'crosta', '#b77c3a', (d * math.cos(a), .5, d * math.sin(a)), (d * 1.7 * math.cos(a), .95 - .03 * (k % 4), d * 1.7 * math.sin(a)), .028, 8, r1=.022)
    st.ins(c, 3.5, .5, 0, coll='cesto')
    lp = lampada('pan_lampada', H, '#7a3a2a')
    st.ins(lp, 1.8, 2.3)
    st.ins(lp, 4.3, 1.5)
    # pareti: quadri, mensola con barattoli, calendario
    cornicetta(m, 'x', W, 1, 1.95, 1.6, .5, .4, '#8aa0b0')
    cornicetta(m, 'x', 0, -1, 3.3, 1.55, .4, .55, '#c9a26a')
    cornicetta(m, 'z', D, 1, 3.75, 1.5, .26, .4, '#e8e0cc')
    B(m, 'legno', '#5a3a22', 0, 1.9, 2.9, .22, 1.93, 4.2)
    for k, z in enumerate((3.05, 3.3, 3.55, 3.8, 4.05)):
        Cil(m, 'vetro', ['#c9a227', '#8a3a2a', '#5a7a3a'][k % 3], .11, z, 1.93, 2.1, .07, 10)
        Cil(m, 'tessuto', '#d8ceb4', .11, z, 2.1, 2.13, .076, 10)
    st.punto('negoziante', 1.6, 0, 3.6, 180)
    st.punto('cliente', 1.8, 0, 1.6, 0)
    st.punto('banco', 1.8, 1.05, 2.65, 180)
    st.punto('cassa', .54, 1.05, 2.65, 180)
    for i, (x, y, z, r) in enumerate(((.25, .55, .85, 90), (.25, .55, 1.25, 90), (.25, .55, 1.65, 90), (.25, 1.0, .85, 90), (.25, 1.0, 1.25, 90),
                                      (.25, 1.0, 1.65, 90), (1.75, 1.05, 2.65, 180), (3.0, 1.05, 2.65, 180))):
        st.punto('merce_%d' % (i + 1), x, y, z, r)
    st.luce(1.8, 2.4, 2.3, '#ffc580', 4.5, 1.1)
    st.luce(4.3, 2.4, 1.5, '#ffc580', 4.5, .9)
    st.luce(4.9, 1.1, 3.55, '#ff6a20', 2.5, 1.2)


# ================================================================= MACELLERIA
def salume(m, x, y_alto, z, tipo, rng):
    """Appeso: 0 salame, 1 salsiccia a ferro di cavallo, 2 prosciutto, 3 soppressata. y_alto = punto del gancio."""
    Tu(m, 'tessuto', '#c9bfa3', (x, y_alto, z), (x, y_alto - .1, z), .005, 4)
    y = y_alto - .1
    if tipo == 0:
        Tu(m, 'pelle', '#6e3328', (x, y, z), (x, y - .34, z), .045, 9)
        Sf(m, 'pelle', '#6e3328', x, y - .34, z, .045, .035, .045, 9, 4)
        for k in (.07, .17, .27):
            Cil(m, 'tessuto', '#c9bfa3', x, z, y - k - .006, y - k, .048, 9)
    elif tipo == 1:
        pts = [(x - .09, y), (x - .1, y - .15), (x - .07, y - .28), (x, y - .33), (x + .07, y - .28), (x + .1, y - .15), (x + .09, y)]
        Tu(m, 'tessuto', '#c9bfa3', (x - .09, y, z), (x + .09, y, z), .006, 4)
        for p, q in zip(pts, pts[1:]):
            Tu(m, 'pelle', '#8a3a2e', (p[0], p[1], z), (q[0], q[1], z), .027, 7)
    elif tipo == 2:
        Cil(m, 'liscio', '#d8c8a8', x, z, y - .06, y, .025, 8)
        Cil(m, 'pelle', '#7a4a2e', x, z, y - .22, y - .06, .1, 12, r1=.035)
        Sf(m, 'pelle', '#7a4a2e', x, y - .3, z, .12, .14, .09, 10, 6)
    else:
        Sf(m, 'pelle', '#5e2c24', x, y - .13, z, .06, .14, .045, 9, 5)


def banco_carni():
    """Banco frigo 3,2 x 0,75: vasche inclinate di tagli e salumi, telaio aperto, piano in acciaio. Fronte +z."""
    m, rng = Mod('mac_banco'), random.Random(31)
    L = 1.6
    B(m, 'gomma', '#1f1f22', -L, 0, -.34, L, .09, .32)
    B(m, 'metallo', '#c8cdd0', -L, .09, -.36, L, .72, .37)
    B(m, 'metallo', '#8a2a2a', -L + .03, .3, .37, L - .03, .48, .378)
    for k in range(9):
        B(m, 'metallo', '#8d9499', -L + .12 + k * .06, .12, .37, -L + .15 + k * .06, .22, .376)
    for u in (-L, -.55, .52):
        B(m, 'metallo', '#b9bec2', u, .72, .33, u + .03, 1.15, .36)
    B(m, 'metallo', '#b9bec2', -L, .72, .33, -L + .03, 1.15, -.36)
    B(m, 'metallo', '#b9bec2', .52, .72, -.36, .55, 1.12, .33)
    B(m, 'metallo', '#b9bec2', -L + .03, 1.12, .33, .52, 1.15, .36)
    B(m, 'metallo', '#c8cdd0', -L + .03, .72, -.36, .52, 1.12, -.34)
    B(m, 'liscio', '#cfe6f0', -L + .05, 1.1, .29, .5, 1.118, .33, e=2)
    carni = ['#8a3a34', '#9c4a40', '#7c322e', '#a85a4a']
    for i in range(6):
        x = -L + .2 + i * .34
        B(m, 'metallo', '#e4e6e8', x - .15, .72, -.28, x + .15, .74, .28)
        for j in range(3):
            z = -.18 + j * .18
            if i in (0, 1, 3):                                             # fette con bordo di grasso
                Sf(m, 'pelle', carni[(i + j) % 4], x - .02, .764, z, .095, .024, .06, 8, 4)
                Sf(m, 'liscio', '#d8c8b4', x + .075, .762, z, .03, .018, .045, 6, 3)
                Sf(m, 'liscio', '#d8c8b4', x - .03, .786, z, .045, .006, .008, 5, 3)
            elif i == 2:                                                   # salsiccia arrotolata
                for k in range(9):
                    a = k * .7
                    Sf(m, 'pelle', '#9a4a3a', x + .07 * math.cos(a), .765, z + .05 * math.sin(a), .032, .024, .03, 6, 3)
            elif i == 4:                                                   # salami coricati
                Tu(m, 'pelle', '#6e3328', (x - .12, .775, z), (x + .1, .775, z), .034, 9)
                Cil(m, 'liscio', '#b8605a', x + .108, z, .745, .8, .012, 8)
            else:                                                          # forme di formaggio
                Cil(m, 'crosta', '#d9b96a', x, z, .74, .8, .075, 14)
        B(m, 'liscio', '#efe6d0', x - .05, .74, .285, x + .05, .8, .295)
    B(m, 'pietra', '#c9c4b4', .55, .72, -.37, L, 1.05, .37)
    B(m, 'metallo', '#c8cdd0', .55, 1.05, -.38, L + .02, 1.07, .39)
    bilancia(m, .84, 1.07, -.04)
    registratore_mod(m, 1.33, 1.07, -.05)
    return m


def barra_ganci(nome, L, H, tipi):
    """Barra di ferro appesa con ganci a S e salumi; None = gancio vuoto."""
    m, rng = Mod(nome), random.Random(37)
    y = 2.35
    Tu(m, 'metallo', '#8d9499', (-L / 2, y, 0), (L / 2, y, 0), .016, 8)
    for sx in (-1, 1):
        Tu(m, 'metallo', '#6a6e72', (sx * (L / 2 - .05), y, 0), (sx * (L / 2 - .05), H - .125, 0), .008, 5)
    for i, t in enumerate(tipi):
        x = -L / 2 + .2 + i * (L - .4) / (len(tipi) - 1)
        pts = [(y + .025, 0), (y + .0, .025), (y - .05, 0), (y - .1, -.022), (y - .13, 0), (y - .11, .022)]
        for p, q in zip(pts, pts[1:]):
            Tu(m, 'metallo', '#b9bec2', (x, p[0], p[1]), (x, q[0], q[1]), .005, 4)
        if t is not None:
            salume(m, x, y - .13, 0, t, rng)
    return m


def ceppo():
    """Ceppo da macellaio su tre gambe con mannaia piantata."""
    m = Mod('mac_ceppo')
    for k in range(3):
        a = k * 2.094 + .4
        Tu(m, 'legno', '#5a3a22', (.24 * math.cos(a), .012, .24 * math.sin(a)), (.16 * math.cos(a), .5, .16 * math.sin(a)), .04, 7)
    Cil(m, 'legno', '#9a6f42', 0, 0, .5, .86, .28, 18)
    for y in (.54, .8):
        Cil(m, 'metallo', '#4a4d50', 0, 0, y, y + .025, .284, 18)
    Cil(m, 'legno', '#b8905a', 0, 0, .86, .875, .25, 18)
    for k, (x0, z0, x1, z1) in enumerate(((-.14, .04, .05, .12), (-.1, -.08, .12, -.02), (.0, .02, .16, .09))):
        trave(m, 'legno', '#7a5a38', (x0, .877, z0), (x1, .877, z1), .006, .004)
    B(m, 'metallo', '#c8cdd0', -.12, .862, -.006, .08, 1.02, .006)
    B(m, 'metallo', '#8d9499', -.12, 1.02, -.008, .08, 1.04, .008)
    Tu(m, 'legno', '#3a2a1c', (.08, .995, 0), (.24, 1.0, 0), .018, 8)
    return m


def cella():
    """Cella frigorifera: pareti di acciaio, porta pesante appena socchiusa sul buio, obló appannato. Fronte +z, 1,5 x 0,9, alta 2,4."""
    m = Mod('mac_cella')
    ac, sc = '#aeb4b8', '#8d9499'
    B(m, 'metallo', ac, -.75, 0, -.45, -.55, 2.4, .45)
    B(m, 'metallo', ac, .55, 0, -.45, .75, 2.4, .45)
    B(m, 'metallo', ac, -.55, 2.1, -.45, .55, 2.4, .45)
    B(m, 'liscio', '#07090b', -.55, 0, -.45, .55, 2.1, -.4)
    B(m, 'liscio', '#07090b', -.55, 0, -.4, -.545, 2.1, .3)
    B(m, 'metallo', '#4a5054', -.55, 0, -.4, .55, .02, .45)
    # porta: cardine a destra, ruotata di pochi gradi verso l'esterno
    a = math.radians(9)
    p = Mod('mac_cella_porta')
    B(p, 'metallo', '#b9bec2', -1.09, .025, 0, 0, 2.09, .09)
    B(p, 'metallo', sc, -1.0, .12, .09, -.09, 2.0, .102)
    B(p, 'metallo', '#b9bec2', -.95, .18, .102, -.14, 1.94, .108)
    Tu(p, 'metallo', '#4a4d50', (-.545, 1.6, .1), (-.545, 1.6, .122), .14, 18)
    Tu(p, 'vetro', '#9fc4cc', (-.545, 1.6, .122), (-.545, 1.6, .126), .105, 18, e=1)
    B(p, 'metallo', '#3a3d40', -.99, 1.0, .108, -.94, 1.3, .16)
    Tu(p, 'metallo', '#3a3d40', (-.965, 1.26, .16), (-.82, 1.1, .17), .018, 8)
    for y in (.45, 1.75):
        B(p, 'metallo', '#3a3d40', -.3, y, .108, -.0, y + .07, .125)
    for k, (x, y, h) in enumerate(((-.7, .28, .2), (-.66, .3, .22), (-.62, .29, .18))):      # graffi in basso
        trave(p, 'liscio', '#5a5f64', (x, y, .11), (x + .05, y + h, .11), .006, .003)
    m.ins(p, .545, 0, .47, 9)
    B(m, 'liscio', '#bfe4ee', -.52, .03, -.39, -.515, 1.9, -.37, e=1)                      # filo di luce fredda
    for x in (-.65, .65):
        for y in (.1, 1.2, 2.3):
            Sf(m, 'metallo', sc, x, y, .452, .018, .018, .008, 6, 3)
    B(m, 'gomma', '#2a2d30', -.3, 2.17, .45, .3, 2.33, .462)
    for k in range(6):
        B(m, 'metallo', '#6a6e72', -.26 + k * .09, 2.19, .462, -.21 + k * .09, 2.31, .468)
    return m


def macelleria():
    st = Stanza('macelleria_interno', 5.0, 5.0, 3.0, 3.9)
    m, W, D, H, rng = st.m, st.W, st.D, st.H, random.Random(41)
    pavimento(m, W, D, .3, '#7a2f2c', '#c9c2ae')
    guscio_negozio(st, 'piastrelle_muro', '#d9ddd6', '#c8c2ae', 2.0, [(.8, 2.7, .95, 2.2)], travi='#3a3230', tenda='#7a2a26')
    for k, (asse, c, L, s) in lati(W, D).items():                                             # fascia rossa sulle piastrelle
        vani = [(.72, 2.78), (3.3, 4.5)] if k == 'S' else []
        for a0, a1 in iv.tagli(0 if asse == 'z' else .009, L if asse == 'z' else L - .009, vani):
            iv.bx(m, 'piastrelle_muro', '#7a2a26', asse, c, a0, 1.55, 0, a1, 1.66, -s * .008)
    st.ins(banco_carni(), 1.64, 2.55, 180, coll='banco')
    st.ins(barra_ganci('mac_ganci', 2.6, H, (0, 3, 1, 2, 0, None, 1, 3)), 1.55, 3.55)
    st.ins(barra_ganci('mac_ganci_vetrina', 1.2, H, (1, 0, 2)), .75, 2.45)
    st.ins(ceppo(), W - .4, 3.3, 0, coll='ceppo')
    st.ins(cella(), 4.2, D - .48, 180, coll='cella')
    # retro: tagliere lungo con coltelli a parete
    t = Mod('mac_tavolo')
    B(t, 'metallo', '#c8cdd0', -.9, .86, -.28, .9, .9, .28)
    for x in (-.85, .85):
        for z in (-.23, .23):
            Cil(t, 'metallo', '#8d9499', x, z, 0, .86, .022, 8)
    B(t, 'metallo', '#8d9499', -.85, .25, -.23, .85, .28, .23)
    B(t, 'legno', '#b8905a', -.6, .9, -.18, .1, .935, .2)
    Cil(t, 'metallo', '#b9bec2', .55, -.05, .9, 1.02, .12, 14, r1=.16)
    Cil(t, 'liscio', '#d8d2c0', -.3, 0, .28, .52, .18, 14)
    st.ins(t, 2.2, D - .31, 180, coll='tavolo_retro')
    B(m, 'legno', '#4a3222', 1.45, 1.3, D - .03, 2.95, 1.42, D)
    for k, x in enumerate((1.6, 1.85, 2.15, 2.45, 2.75)):
        ln = (.22, .3, .18, .34, .26)[k]
        B(m, 'metallo', '#c8cdd0', x - .02, 1.36 - ln, D - .038, x + .02, 1.36, D - .032)
        B(m, 'legno', '#2a1d12', x - .016, 1.36, D - .042, x + .016, 1.47, D - .03)
    st.ins(mensola_merce('mac_merce', 1.6, '#5b4030'), .23, 1.25, 90, coll='scaffale_merce')
    # tabellone dei tagli (sagoma della mucca), grembiule appeso, sedia vuota
    iv.bx(m, 'legno', '#3a2a1c', 'x', W, 1.0, 1.25, -.001, 2.2, 2.15, -.022)
    iv.bx(m, 'stampa_a', '#d8ceb4', 'x', W, 1.04, 1.29, -.022, 2.16, 2.11, -.027)
    for z0, y0, z1, y1 in ((1.2, 1.6, 1.85, 1.95), (1.85, 1.8, 2.05, 2.02), (1.25, 1.4, 1.33, 1.6), (1.42, 1.4, 1.5, 1.6), (1.65, 1.4, 1.73, 1.6), (1.77, 1.4, 1.85, 1.6)):
        iv.bx(m, 'liscio', '#4a3428', 'x', W, z0, y0, -.027, z1, y1, -.03)
    for z in (1.4, 1.62):
        iv.bx(m, 'liscio', '#d8ceb4', 'x', W, z - .004, 1.6, -.03, z + .004, 1.95, -.033)
    Sf(m, 'metallo', '#8d9499', W - .02, 1.85, 4.0, .02, .02, .02, 6, 3)
    Qd(m, 'tessuto', '#d8d2c0', (W - .03, .8, 3.82), (W - .03, .8, 4.18), (W - .03, 1.55, 4.1), (W - .03, 1.55, 3.9), (0, 1, 4))
    for z in (3.93, 4.07):
        Tu(m, 'tessuto', '#d8d2c0', (W - .03, 1.55, z), (W - .02, 1.85, 4.0), .006, 4)
    Sf(m, 'liscio', '#8a6a58', W - .034, 1.05, 4.03, .003, .06, .045, 8, 4)
    st.ins(iv.sedia('mac_sedia', '#4a2f1a', '#8a7a50'), W - .27, .75, 270, coll='sedia')
    lp = lampada('mac_lampada', H, '#3a3d40', .3)
    st.ins(lp, 1.4, 1.7)
    st.ins(lp, 3.9, 2.0)
    st.punto('negoziante', 1.5, 0, 3.4, 180)
    st.punto('cliente', 1.8, 0, 1.45, 0)
    st.punto('banco', 1.6, 1.15, 2.55, 180)
    st.punto('cassa', .31, 1.07, 2.55, 180)
    for i, (x, y, z, r) in enumerate(((.25, .55, .85, 90), (.25, .55, 1.25, 90), (.25, .55, 1.65, 90), (.25, 1.0, .85, 90), (.25, 1.0, 1.25, 90),
                                      (.25, 1.0, 1.65, 90), (.25, 1.43, 1.0, 90), (.25, 1.43, 1.5, 90))):
        st.punto('merce_%d' % (i + 1), x, y, z, r)
    st.luce(1.4, 2.4, 1.7, '#ffd0a0', 4.5, 1.0)
    st.luce(3.9, 2.4, 2.0, '#ffd0a0', 4.0, .8)
    st.luce(1.6, 1.05, 2.3, '#cfe6f0', 1.6, .6)
    st.luce(3.9, 1.7, 3.9, '#9fd0e0', 2.0, .5)


# ================================================================= FIORAIA
def bancale(nome, L, prof, piani, rng, tipi):
    """Bancale da vivaio a gradini di legno con vasi. piani = [(y, z0, z1)] dal davanti (+z) al fondo."""
    m = Mod(nome)
    for y, z0, z1 in piani:
        n = int((z1 - z0) / .075)
        for i in range(n):
            a = z0 + i * (z1 - z0) / n
            B(m, 'legno', '#9a7a4c', -L / 2, y - .025, a + .006, L / 2, y, a + (z1 - z0) / n - .006)
        for x in (-L / 2 + .06, 0, L / 2 - .06):
            B(m, 'legno', '#6b4f30', x - .03, y - .085, z0, x + .03, y - .025, z1)
            B(m, 'legno', '#6b4f30', x - .03, 0, (z0 + z1) / 2 - .03, x + .03, y - .085, (z0 + z1) / 2 + .03)
        x = -L / 2 + .13
        k = 0
        while x < L / 2 - .1:
            tipo = tipi[k % len(tipi)]
            vaso(m, x, y, (z0 + z1) / 2, .075 if tipo == 'piantina' else .095, rng, tipo)
            x += .2 if tipo == 'piantina' else .26
            k += 1
    return m


def fioraia():
    st = Stanza('fioraia_interno', 5.0, 5.0, 3.0, 3.9)
    m, W, D, H, rng = st.m, st.W, st.D, st.H, random.Random(51)
    pavimento(m, W, D, .5, '#8a8272', '#9a9282', 'pietra')
    guscio_negozio(st, 'legno', '#5a6a4a', '#d6d0b8', 1.0, [(.5, 2.8, .8, 2.3)], travi='#4a3a22', porta_t='#3d5238', tenda='#6a7a4a')
    st.ins(bancale('fio_bancale', 2.8, .6, ((.45, .02, .3), (.8, -.3, -.02)), rng, ('foglie', 'fiori', 'piantina', 'piantina', 'aromi')), .34, 2.0, 90, coll='bancale')
    st.ins(bancale('fio_bancale_nord', 1.5, .4, ((.7, -.17, .17),), rng, ('alta', 'foglie')), .95, D - .22, 180, coll='bancale_nord')
    # isola centrale: tavolo con la merce (mezzo libero) e piantine
    t = Mod('fio_isola')
    for x in (-.55, .55):
        for z in (-.33, .33):
            B(t, 'legno', '#6b4f30', x - .035, 0, z - .035, x + .035, .72, z + .035)
    B(t, 'legno', '#9a7a4c', -.62, .72, -.4, .62, .76, .4)
    B(t, 'legno', '#80602f', -.55, .25, -.33, .55, .28, .33)
    for x in (-.35, 0, .35):
        cassetta(t, x, .28, 0, .3, .5, .18)
        for k in range(6):
            Sf(t, 'liscio', ['#8a6a3a', '#b08a5a'][k % 2], x - .06 + (k % 2) * .12, .33, -.15 + (k // 2) * .15, .058, .048, .068, 5, 3)
    for x, z, tp in ((-.45, -.22, 'fiori'), (-.45, .2, 'aromi'), (.46, -.2, 'piantina'), (.46, .22, 'piantina')):
        vaso(t, x, .76, z, .085, rng, tp)
    st.ins(t, 2.3, 2.2, 0, coll='isola')
    # cassette di ortaggi ed erbe a gradini sul muro est
    c = Mod('fio_ortaggi')
    for i, x in enumerate((-.72, -.24, .24, .72)):
        B(c, 'legno', '#6b4f30', x - .22, 0, -.28, x + .22, .3, -.02)
        cassetta(c, x, .3, -.15, .44, .26, .16)
        cassetta(c, x, 0, .17, .44, .3, .18)
        for y, z, q in ((.34, -.15, i), (.04, .17, (i + 2) % 4)):
            for k in range(8):
                px, pz = x - .14 + (k % 4) * .093 + rng.random() * .015, z - .045 + (k // 4) * .09
                if q == 0:
                    Sf(c, 'liscio', '#a83a2a', px, y + .05, pz, .046, .042, .046, 6, 3)
                    Cil(c, 'erba', '#4f7a34', px, pz, y + .086, y + .1, .008, 4)
                elif q == 1:
                    Tu(c, 'liscio', '#c8702a', (px, y + .03, pz - .03), (px, y + .08, pz + .03), .022, 6, r1=.008)
                    Sf(c, 'erba', '#5f8a3a', px, y + .09, pz + .045, .015, .02, .02, 4, 3)
                elif q == 2:
                    Sf(c, 'erba', rng.choice(['#5f8a3a', '#73994a']), px, y + .06, pz, .06, .055, .058, 6, 3)
                else:
                    Sf(c, 'liscio', rng.choice(['#c9a26a', '#b08a5a']), px, y + .04, pz, .048, .04, .058, 6, 3)
    st.ins(c, W - .35, 2.2, 270, coll='cassette')
    # banco
    b = Mod('fio_banco')
    B(b, 'legno', '#5a6a4a', -.85, 0, -.3, .85, .92, .3)
    for x in (-.8, -.26, .28):
        B(b, 'legno', '#6e8058', x, .1, .3, x + .52, .82, .316)
    B(b, 'legno', '#9a7a4c', -.9, .92, -.34, .9, .97, .36)
    registratore_mod(b, -.55, .97, -.05)
    B(b, 'cartone', '#b8a078', .35, .97, -.2, .75, 1.0, .15)
    Cil(b, 'tessuto', '#c9bfa3', .7, .2, .97, 1.08, .06, 10)
    vaso(b, .45, 1.0, -.03, .07, rng, 'fiori')
    st.ins(b, 3.75, 3.6, 180, coll='banco')
    # espositore delle sementi sul muro nord
    e = Mod('fio_sementi')
    B(e, 'legno', '#6b4f30', -.6, .9, -.05, .6, 2.1, -.03)
    for sx in (-1, 1):
        B(e, 'legno', '#6b4f30', sx * .62, 0, -.05, sx * .6, 2.15, .08)
    for j, y in enumerate((1.02, 1.29, 1.56, 1.83)):
        B(e, 'legno', '#9a7a4c', -.6, y - .02, -.03, .6, y, .08)
        for i in range(7):
            x = -.52 + i * .163
            t_ = rng.choice(['#c84a3a', '#d8a93a', '#5a8a3a', '#8a5aa8', '#c96a3a'])
            B(e, 'cartone', '#e8dfc4', x, y, .0, x + .12, y + .19, .014)
            B(e, 'stampa_a', t_, x + .012, y + .045, .014, x + .108, y + .15, .02)
        B(e, 'legno', '#80602f', -.6, y, .06, .6, y + .025, .08)
    B(e, 'legno', '#9a7a4c', -.6, .42, -.05, .6, .46, .3)
    sacco(e, -.3, .12, rng, 0, .15, .38)
    sacco(e, .1, .12, rng, 0, .15, .38)
    st.ins(e, 2.5, D - .08, 180, coll='sementi')
    # attrezzi sul muro est, verso il fondo
    for z, tipo in ((3.95, 0), (4.3, 1), (4.65, 2)):
        x = W - .045
        Sf(m, 'metallo', '#4a4d50', W - .02, 1.85, z, .02, .02, .02, 6, 3)
        Tu(m, 'legno', '#a8814c', (x, .75, z), (x, 1.84, z), .018, 7)
        if tipo == 0:
            B(m, 'metallo', '#8d9499', x - .012, .45, z - .1, x + .012, .76, z + .1)
        elif tipo == 1:
            B(m, 'metallo', '#6a6e72', x - .015, .72, z - .14, x + .015, .76, z + .14)
            for k in range(6):
                Tu(m, 'metallo', '#6a6e72', (x, .73, z - .125 + k * .05), (x - .02, .62, z - .125 + k * .05), .007, 4)
        else:
            Tu(m, 'metallo', '#8d9499', (x, .75, z), (x, .5, z), .05, 8, r1=.006)
    # annaffiatoi e sacchi di terriccio
    a = Mod('fio_annaffiatoi')
    for x, z, col in ((0, 0, '#8d9499'), (.05, .42, '#5a7a5a')):
        Cil(a, 'metallo', col, x, z, 0, .28, .12, 14)
        Cil(a, 'metallo', '#6a6e72', x, z, .28, .29, .125, 14)
        Tu(a, 'metallo', col, (x - .1, .08, z), (x - .3, .3, z), .025, 8, r1=.014)
        Tu(a, 'metallo', '#6a6e72', (x - .3, .3, z), (x - .33, .33, z), .014, 8, r1=.045)
        Tu(a, 'metallo', col, (x - .06, .29, z), (x + .02, .4, z), .012, 6)
        Tu(a, 'metallo', col, (x + .02, .4, z), (x + .11, .26, z), .012, 6)
    st.ins(a, W - .2, .45, 0, coll='annaffiatoi')
    s = Mod('fio_terriccio')
    for k, y in enumerate((0, .17, .34)):
        Sf(s, 'cartone', ['#5a6a4a', '#8a6a3a', '#5a6a4a'][k], 0, y + .09, 0, .32 - k * .02, .085, .22, 10, 5)
        B(s, 'stampa_a', '#d8ceb4', -.14, y + .1, .2, .14, y + .14, .226 - k * .008)
    st.ins(s, .4, .3, 0, coll='terriccio')
    # vasi grandi davanti alla vetrina e vasi appesi
    g = Mod('fio_vasi_grandi')
    for x, z, r in ((0, 0, .17), (.46, -.03, .14), (.85, .0, .16)):
        vaso(g, x, 0, z, r, rng, 'alta')
    st.ins(g, 1.3, .34, 0, coll='vasi')
    for i, (x, z) in enumerate(((1.3, 1.3), (2.6, 3.5), (3.6, 1.8), (1.5, 3.4))):
        v = Mod('fio_appeso_%d' % i)
        vaso(v, 0, 2.15, 0, .11, rng, 'foglie', '#8a5a38')
        for k in range(3):
            an = k * 2.094
            Tu(v, 'tessuto', '#a8946a', (.11 * math.cos(an), 2.32, .11 * math.sin(an)), (0, H - .005, 0), .004, 4)
        for k in range(6):
            an = k * 1.05
            for j in range(3):
                Sf(v, 'erba', '#4f7a34', (.14 + .01 * j) * math.cos(an), 2.3 - .1 * j - (k % 2) * .04, (.14 + .01 * j) * math.sin(an), .035, .045, .02, 5, 3)
        st.ins(v, x, z)
    cornicetta(m, 'x', 0, -1, 4.2, 1.5, .55, .45, '#7a9a8a')
    cornicetta(m, 'z', D, 1, 3.6, 1.7, .4, .3, '#c9a26a')
    lp = lampada('fio_lampada', H, '#3d5238')
    st.ins(lp, 2.3, 2.2)
    st.ins(lp, 3.8, 3.3)
    st.punto('negoziante', 3.8, 0, 4.35, 180)
    st.punto('cliente', 3.6, 0, 2.6, 0)
    st.punto('banco', 3.75, .97, 3.6, 180)
    st.punto('cassa', 4.3, .97, 3.6, 180)
    for i, (x, y, z, r) in enumerate(((2.05, .76, 2.05, 180), (2.3, .76, 2.05, 180), (2.55, .76, 2.05, 180), (2.05, .76, 2.38, 0), (2.3, .76, 2.38, 0),
                                      (2.55, .76, 2.38, 0), (3.55, .97, 3.55, 180), (3.85, .97, 3.55, 180))):
        st.punto('merce_%d' % (i + 1), x, y, z, r)
    st.luce(2.3, 2.3, 2.2, '#ffd8a8', 4.5, 1.1)
    st.luce(3.8, 2.3, 3.3, '#ffd8a8', 4.0, .9)
    st.luce(1.6, 1.8, .6, '#a8c0d0', 3.0, .7)


# ================================================================= CHIESA
CHW, CHD, CH_GR, CH_COL = 9.0, 18.0, 5.8, 7.2     # larghezza, profondita', imposta del tetto, colmo
CREMA, PIETRA, MATT, LEGNO, ORO = '#d8ccae', '#b0a488', '#9a5a44', '#4a2f1c', '#b0903c'
VETRI = ['#7a2a30', '#2a4a7a', '#8a6a1e', '#2a6a48', '#5a2a6a']
PED = .12


def falda(x):
    return CH_GR + (CH_COL - CH_GR) * (1 - abs(x - CHW / 2) / (CHW / 2))


def panca(nome, libro):
    """Panca con inginocchiatoio, larga 2,5: chi siede guarda +z. Seduta a y=0,45, origine al centro della seduta."""
    m = Mod(nome)
    w, t = 1.25, '#6b4426'
    for sx in (-1, 1):
        x0, x1 = sx * w, sx * (w - .06)
        B(m, 'legno', '#4a2f1c', x0, 0, -.27, x1, .66, .19)
        B(m, 'legno', '#4a2f1c', x0, .66, -.27, x1, .92, -.17)
        B(m, 'legno', '#4a2f1c', x0, 0, .19, x1, .24, .55)
        Sf(m, 'legno', '#4a2f1c', (x0 + x1) / 2, .93, -.22, .032, .03, .05, 8, 4)
        B(m, 'legno', '#80603a', x0 + sx * .001, .2, -.2, x0 + sx * .006, .55, .1)
    B(m, 'legno', t, -w + .06, .41, -.19, w - .06, .45, .19)
    B(m, 'legno', '#5a3a22', -w + .06, .3, .13, w - .06, .41, .16)
    for y0, y1 in ((.55, .7), (.76, .9)):
        B(m, 'legno', t, -w + .06, y0, -.235, w - .06, y1, -.205)
    B(m, 'legno', '#80603a', -w + .06, .9, -.27, w - .06, .93, -.17)
    B(m, 'legno', '#5a3a22', -w + .06, .09, .43, w - .06, .13, .53)
    B(m, 'pelle', '#6a2a26', -w + .1, .13, .44, w - .1, .165, .52)
    B(m, 'legno', '#5a3a22', -w + .06, .04, .47, w - .06, .09, .49)
    B(m, 'legno', '#5a3a22', -.04, 0, -.1, .04, .41, .1)
    if libro:
        B(m, 'pelle', '#2a1a14', libro - .07, .45, -.05, libro + .07, .485, .15)
        B(m, 'liscio', '#d8d0b8', libro - .065, .457, .15, libro + .065, .478, .153)
    return m


def candela(nome, accesa):
    m = Mod(nome)
    Cil(m, 'liscio', '#e8dcc0', 0, 0, 0, .11, .018, 8)
    Cil(m, 'liscio', '#d8ccae', 0, 0, .11, .115, .012, 8)
    Cil(m, 'liscio', '#201810', 0, 0, .115, .128, .002, 4)
    if accesa:
        Cil(m, 'liscio', '#ffb030', 0, 0, .128, .142, .004, 6, r1=.011, e=2)
        Cil(m, 'liscio', '#ffd060', 0, 0, .142, .175, .011, 6, r1=.001, e=2)
    return m


def cero(m, x, y, z, h, e=2):
    """Candela da altare con candeliere."""
    Cil(m, 'metallo', ORO, x, z, y, y + .03, .07, 10)
    Cil(m, 'metallo', ORO, x, z, y + .03, y + .18, .016, 8)
    Cil(m, 'metallo', ORO, x, z, y + .18, y + .2, .045, 10)
    Cil(m, 'liscio', '#e8dcc0', x, z, y + .2, y + .2 + h, .022, 8)
    Cil(m, 'liscio', '#ffc040', x, z, y + .2 + h, y + .26 + h, .013, 6, r1=.001, e=e)


def statua_madonna():
    """Madonna della Neve: veste bianca, manto azzurro, corona, Bambino. Base a y=0, fronte +z, alta 1,35."""
    m = Mod('ch_madonna')
    bianco, blu, pelle = '#e4dfd2', '#2e4a7a', '#d8ac88'
    Cil(m, 'pietra', '#c9c2ae', 0, 0, 0, .1, .2, 8)
    Cil(m, 'liscio', bianco, 0, 0, .1, .62, .19, 14, r1=.12)
    Cil(m, 'liscio', bianco, 0, 0, .62, .95, .12, 14, r1=.1)
    Cil(m, 'liscio', ORO, 0, 0, .6, .65, .128, 14)
    for k in range(9):                                                        # manto dietro e ai lati
        a = math.radians(160 + k * 27.5)
        trave(m, 'tessuto', blu, (.2 * math.cos(a), .13, .2 * math.sin(a)), (.1 * math.cos(a), .99, .1 * math.sin(a)), .1, .025)
    Sf(m, 'tessuto', blu, 0, 1.1, -.04, .13, .15, .1, 10, 6)
    Sf(m, 'liscio', pelle, 0, 1.07, .035, .075, .095, .07, 10, 6)
    Sf(m, 'liscio', '#2a1a14', -.026, 1.085, .103, .009, .005, .004, 5, 3)
    Sf(m, 'liscio', '#2a1a14', .026, 1.085, .103, .009, .005, .004, 5, 3)
    Cil(m, 'metallo', ORO, 0, 0, 1.22, 1.26, .08, 12)
    for k in range(6):
        a = k * math.pi / 3
        Cil(m, 'metallo', ORO, .07 * math.cos(a), .07 * math.sin(a), 1.26, 1.33, .014, 5, r1=.002)
    # Bambino sul braccio sinistro
    Cil(m, 'liscio', '#d8c14a', .1, .11, .66, .87, .055, 10, r1=.035)
    Sf(m, 'liscio', pelle, .1, .915, .12, .045, .05, .042, 8, 5)
    Tu(m, 'liscio', bianco, (-.11, .9, .02), (.05, .72, .15), .032, 8)
    Tu(m, 'tessuto', blu, (.12, .92, .0), (.16, .74, .11), .03, 8)
    Sf(m, 'liscio', pelle, .06, .71, .165, .025, .025, .025, 6, 4)
    return m


def crocifisso():
    """Crocifisso grande, fronte +z, base a y=0 (alto 2,2), retro a z=0."""
    m = Mod('ch_crocifisso')
    le, pelle = '#3a2414', '#c49a74'
    B(m, 'legno', le, -.08, 0, 0, .08, 2.2, .07)
    B(m, 'legno', le, -.68, 1.56, 0, -.08, 1.72, .07)
    B(m, 'legno', le, .08, 1.56, 0, .68, 1.72, .07)
    B(m, 'liscio', '#d8ceb0', -.12, 1.9, .07, .12, 2.02, .085)
    Sf(m, 'liscio', pelle, .03, 1.72, .16, .085, .11, .08, 10, 6)              # capo chino
    Sf(m, 'liscio', '#3a2414', .03, 1.78, .14, .095, .085, .085, 10, 6)
    Tu(m, 'liscio', pelle, (0, 1.58, .12), (0, 1.12, .13), .1, 10, r1=.075)
    Tu(m, 'tessuto', '#ded6c2', (0, 1.15, .13), (0, .95, .13), .09, 10, r1=.08)
    for sx in (-1, 1):
        Tu(m, 'liscio', pelle, (sx * .08, 1.54, .11), (sx * .34, 1.55, .1), .038, 8, r1=.03)
        Tu(m, 'liscio', pelle, (sx * .34, 1.55, .1), (sx * .6, 1.64, .09), .03, 8, r1=.02)
        Sf(m, 'liscio', pelle, sx * .62, 1.645, .09, .035, .03, .02, 6, 4)
        Tu(m, 'liscio', pelle, (sx * .045, .98, .13), (sx * .03, .62, .17), .048, 8, r1=.035)
        Tu(m, 'liscio', pelle, (sx * .03, .62, .17), (sx * .012, .26, .11), .035, 8, r1=.022)
    Sf(m, 'liscio', pelle, 0, .23, .11, .045, .055, .035, 8, 4)
    for x, y in ((-.62, 1.645), (.62, 1.645), (0, .24)):
        Sf(m, 'metallo', '#2a2a2a', x, y, .15 if y < 1 else .115, .014, .014, .012, 6, 3)
    return m


def altare():
    """Mensa in pietra 2,4 x 0,9 con tovaglia, ceri, messale, fiori. Fronte +z (fedeli)."""
    m, rng = Mod('ch_altare'), random.Random(61)
    B(m, 'pietra', '#c9c2ae', -1.15, 0, -.45, 1.15, .14, .45)
    for x in (-.95, .95):
        B(m, 'pietra', '#b8b09c', x - .16, .14, -.32, x + .16, .9, .32)
    B(m, 'pietra', '#d8d2c0', -.79, .14, -.22, .79, .9, .2)
    for x in (-.55, 0, .55):                                                   # tre riquadri con croce al centro
        B(m, 'pietra_muro', '#a89c80', x - .21, .26, .2, x + .21, .78, .22)
    B(m, 'metallo', ORO, -.03, .34, .22, .03, .7, .234)
    B(m, 'metallo', ORO, -.13, .54, .22, -.03, .6, .234)
    B(m, 'metallo', ORO, .03, .54, .22, .13, .6, .234)
    B(m, 'pietra', '#d8d2c0', -1.2, .9, -.45, 1.2, .99, .45)
    B(m, 'tessuto', '#e8e4d6', -1.22, .99, -.47, 1.22, 1.0, .47)
    B(m, 'tessuto', '#e8e4d6', -1.22, .74, .456, 1.22, .99, .47)
    for x in (-1.22, 1.206):
        B(m, 'tessuto', '#e8e4d6', x, .5, -.47, x + .014, .99, .456)
    B(m, 'tessuto', ORO, -1.22, .74, .47, 1.22, .765, .473)
    for x, h in ((-1.0, .3), (-.78, .22), (.78, .22), (1.0, .3)):
        cero(m, x, 1.0, -.2, h)
    B(m, 'legno', LEGNO, -.52, 1.0, -.05, -.18, 1.04, .2)
    trave(m, 'liscio', '#efe8d4', (-.5, 1.07, .08), (-.2, 1.07, .08), .24, .025)
    Cil(m, 'metallo', ORO, .28, .05, 1.0, 1.015, .06, 10)
    Cil(m, 'metallo', ORO, .28, .05, 1.015, 1.09, .012, 6)
    Cil(m, 'metallo', ORO, .28, .05, 1.09, 1.17, .025, 10, r1=.055)
    Cil(m, 'tessuto', '#e8e4d6', .28, .05, 1.17, 1.176, .065, 10)
    for x in (-.8, .8):
        vaso(m, x, 0, .66, .13, rng, 'fiori', '#c9c2ae')
    return m


def ambone():
    """Ambone in legno con leggio inclinato, microfono e drappo viola. Fronte +z (fedeli)."""
    m = Mod('ch_ambone')
    B(m, 'pietra', '#b8b09c', -.35, 0, -.28, .35, .1, .28)
    B(m, 'legno', '#5a3a22', -.26, .1, -.18, .26, 1.02, .18)
    B(m, 'legno', '#80603a', -.19, .22, .18, .19, .9, .196)
    B(m, 'metallo', ORO, -.025, .34, .196, .025, .74, .206)
    B(m, 'metallo', ORO, -.11, .57, .196, -.025, .62, .206)
    B(m, 'metallo', ORO, .025, .57, .196, .11, .62, .206)
    trave(m, 'legno', '#4a2f1c', (0, 1.13, .21), (0, 1.04, -.22), .66, .04)
    B(m, 'legno', '#4a2f1c', -.2, 1.02, -.1, .2, 1.07, .1)
    trave(m, 'liscio', '#efe8d4', (0, 1.152, .14), (0, 1.092, -.15), .4, .02)
    B(m, 'tessuto', '#4a2a5a', -.12, .72, .21, .12, 1.1, .228)
    Tu(m, 'metallo', '#2a2a2a', (.24, 1.08, .1), (.14, 1.38, -.05), .006, 5)
    Sf(m, 'gomma', '#1b1b1b', .14, 1.39, -.055, .02, .026, .02, 6, 4)
    return m


def confessionale():
    """Confessionale a tre vani: sacerdote al centro con mezza porta e tenda, inginocchiatoi ai lati. Largo 2,0, profondo 0,9, fronte +z."""
    m = Mod('ch_confessionale')
    sc, le, ch = '#3a2414', '#5a3a22', '#80603a'
    B(m, 'legno', sc, -1.02, 0, -.45, 1.02, .1, .45)
    B(m, 'legno', le, -1.0, .1, -.45, 1.0, 2.2, -.4)
    for x in (-1.0, -.42, .36, .94):
        B(m, 'legno', le, x, .1, -.4, x + .06, 2.2, .42)
    B(m, 'legno', sc, -1.04, 2.2, -.46, 1.04, 2.3, .47)
    trave(m, 'legno', le, (-.45, 2.36, .38), (0, 2.6, .38), .1, .09)
    trave(m, 'legno', le, (0, 2.6, .38), (.45, 2.36, .38), .1, .09)
    B(m, 'legno', ch, -.035, 2.55, .36, .035, 2.86, .4)
    B(m, 'legno', ch, -.12, 2.7, .36, -.035, 2.76, .4)
    B(m, 'legno', ch, .035, 2.7, .36, .12, 2.76, .4)
    # mezza porta centrale e tenda viola
    B(m, 'legno', le, -.36, .1, .37, .36, 1.05, .41)
    for x in (-.31, .03):
        B(m, 'legno', ch, x, .2, .41, x + .28, .95, .424)
    Sf(m, 'metallo', ORO, .0, .98, .43, .016, .016, .012, 6, 3)
    Tu(m, 'metallo', ORO, (-.36, 2.1, .34), (.36, 2.1, .34), .012, 6)
    for i in range(9):
        x = -.36 + i * .08
        B(m, 'tessuto', '#4a2050', x, 1.08, .31 + (i % 2) * .03, x + .08, 2.09, .335 + (i % 2) * .03)
    for sx in (-1, 1):                                                        # inginocchiatoi con grata
        x0, x1 = (-.94, -.42) if sx < 0 else (.42, .94)
        B(m, 'legno', le, x0, .1, -.4, x1, .24, .2)
        B(m, 'pelle', '#6a2a26', x0 + .04, .24, -.1, x1 - .04, .28, .18)
        gx = -.36 if sx < 0 else .36
        for k in range(6):
            Tu(m, 'metallo', ORO, (gx + sx * .004, 1.05, -.18 + k * .07), (gx + sx * .004, 1.5, -.18 + k * .07), .004, 4)
        for k in range(5):
            Tu(m, 'metallo', ORO, (gx + sx * .004, 1.08 + k * .1, -.2), (gx + sx * .004, 1.08 + k * .1, .2), .004, 4)
        B(m, 'legno', ch, x0 + .02, .92, -.4, x1 - .02, .96, -.24)
    return m


def portacandele():
    """Portacandele votivo a 3 gradini (le candele sono modelli a parte). 1,2 x 0,55, fronte +z. Restituisce anche i 15 appoggi."""
    m = Mod('ch_portacandele')
    fe = '#2a2624'
    posti = []
    for x in (-.55, .55):
        for z in (-.22, .22):
            Tu(m, 'metallo', fe, (x, 0, z), (x, .84, z), .018, 6)
    B(m, 'metallo', fe, -.6, .76, -.27, .6, .8, .27)
    for k in range(3):
        z = .17 - k * .17
        y = .9 + k * .12
        B(m, 'metallo', fe, -.58, y - .02, z - .065, .58, y, z + .065)
        for x in (-.56, .56):
            B(m, 'metallo', fe, x - .012, .8, z - .012, x + .012, y - .02, z + .012)
        for i in range(5):
            x = -.42 + i * .21
            Cil(m, 'metallo', ORO, x, z, y, y + .014, .034, 10)
            posti.append((x, y + .014, z))
    for x in (-.45, -.15, .15, .45):
        Sf(m, 'metallo', ORO, x, .78, .282, .02, .02, .012, 6, 3)
    return m, posti


def cassetta_offerte():
    """Cassetta delle offerte in ferro su colonnina, con fessura, lucchetto e targa. Fronte +z."""
    m = Mod('ch_offerte')
    Cil(m, 'pietra', '#b8b09c', 0, 0, 0, .06, .17, 10)
    Cil(m, 'metallo', '#2a2624', 0, 0, .06, .82, .035, 8)
    B(m, 'metallo', '#3a3430', -.16, .82, -.12, .16, 1.08, .12)
    B(m, 'metallo', '#2a2624', -.175, 1.08, -.135, .175, 1.11, .135)
    B(m, 'liscio', '#08080a', -.07, 1.11, -.012, .07, 1.113, .012)
    B(m, 'metallo', ORO, -.11, .93, .12, .11, 1.02, .127)
    B(m, 'liscio', '#2a2014', -.085, .968, .127, .085, .984, .129)
    B(m, 'metallo', ORO, -.025, .845, .12, .025, .89, .14)
    B(m, 'metallo', ORO, -.02, 1.111, .03, .03, 1.116, .08)
    return m


def acquasantiera():
    m = Mod('ch_acquasantiera')
    Cil(m, 'pietra', '#c9c2ae', 0, 0, 0, .1, .2, 10)
    Cil(m, 'pietra', '#d8d2c0', 0, 0, .1, .82, .07, 10, r1=.055)
    Cil(m, 'pietra', '#d8d2c0', 0, 0, .82, .98, .07, 14, r1=.22)
    Cil(m, 'pietra', '#c9c2ae', 0, 0, .98, 1.02, .235, 14)
    Cil(m, 'vetro', '#3a5a60', 0, 0, 1.02, 1.023, .19, 14)
    return m


def fonte():
    """Fonte battesimale ottagonale con coperchio di rame e croce."""
    m = Mod('ch_fonte')
    Cil(m, 'pietra', '#a89c80', 0, 0, 0, .12, .45, 8)
    Cil(m, 'pietra', '#c9c2ae', 0, 0, .12, .62, .17, 8, r1=.14)
    Cil(m, 'pietra', '#d8d2c0', 0, 0, .62, .9, .2, 8, r1=.42)
    Cil(m, 'pietra', '#c9c2ae', 0, 0, .9, .98, .45, 8)
    Cil(m, 'metallo', '#8a5a38', 0, 0, .98, 1.12, .34, 8, r1=.06)
    Sf(m, 'metallo', ORO, 0, 1.14, 0, .04, .04, .04, 8, 5)
    B(m, 'metallo', ORO, -.012, 1.17, -.012, .012, 1.34, .012)
    B(m, 'metallo', ORO, -.06, 1.26, -.01, -.012, 1.285, .01)
    B(m, 'metallo', ORO, .012, 1.26, -.01, .06, 1.285, .01)
    return m


def registro():
    """Leggio col registro delle messe aperto, penna e lampadina. Fronte +z."""
    m = Mod('ch_registro')
    B(m, 'legno', LEGNO, -.22, 0, -.18, .22, .06, .18)
    B(m, 'legno', '#5a3a22', -.05, .06, -.05, .05, .98, .05)
    trave(m, 'legno', '#6b4426', (0, .98, .19), (0, 1.08, -.17), .56, .04)
    trave(m, 'liscio', '#efe8d4', (-.125, 1.008, .16), (-.125, 1.097, -.16), .23, .016)
    trave(m, 'liscio', '#e8e0c8', (.125, 1.008, .16), (.125, 1.097, -.16), .23, .016)
    for k in range(7):
        z = .11 - k * .037
        for x in (-.125, .125):
            y = 1.018 + (.16 - z) * .278
            trave(m, 'liscio', '#3a3a5a', (x - .08, y, z), (x + .05 + (k % 3) * .01, y, z), .006, .003)
    Tu(m, 'liscio', '#1b1b3a', (.3, 1.02, .1), (.27, 1.08, -.06), .006, 5)
    return m


def angolo_scomparsi():
    """Tavolo con tovaglia scura e lumini; sopra, la bacheca con le foto di chi e' stato chiamato al cielo. Fronte +z, retro a z=0; largo 1,2."""
    m, rng = Mod('ch_scomparsi'), random.Random(67)
    for x in (-.52, .52):
        for z in (.05, .37):
            B(m, 'legno', LEGNO, x - .025, 0, z - .025, x + .025, .78, z + .025)
    B(m, 'legno', '#5a3a22', -.6, .78, .0, .6, .81, .42)
    B(m, 'tessuto', '#2a1c2a', -.6, .81, .0, .6, .818, .42)
    B(m, 'tessuto', '#2a1c2a', -.6, .62, .42, .6, .815, .428)
    B(m, 'legno', '#3a2414', -.62, 1.02, 0, .62, 2.12, .025)
    B(m, 'cartone', '#8a7452', -.57, 1.07, .025, .57, 2.07, .032)
    k = 0
    for j in range(3):
        for i in range(5):
            if (i, j) in ((4, 0), (2, 2)):
                continue
            x, y = -.46 + i * .23 + rng.uniform(-.015, .015), 1.12 + j * .32 + rng.uniform(-.015, .015)
            fondo = rng.choice(['#a89878', '#8a8a80', '#b0a080', '#787068'])
            z = .032
            B(m, 'liscio', '#e4dcc4', x - .085, y, z, x + .085, y + .24, z + .006)
            B(m, 'liscio', fondo, x - .07, y + .045, z + .006, x + .07, y + .225, z + .009)
            Sf(m, 'liscio', '#c0a084', x, y + .155, z + .01, .03, .038, .004, 8, 4)
            Sf(m, 'liscio', rng.choice(['#2a1c14', '#3a2a1c', '#9a9490']), x, y + .182, z + .0105, .033, .022, .004, 8, 4)
            B(m, 'liscio', rng.choice(['#2a2a32', '#4a3228', '#3a4a3a', '#6a2a2a']), x - .048, y + .045, z + .009, x + .048, y + .11, z + .012)
            B(m, 'liscio', '#4a4038', x - .05, y + .018, z + .006, x + .02 + (k % 3) * .012, y + .028, z + .008)
            Sf(m, 'metallo', ORO, x, y + .232, z + .012, .009, .009, .008, 5, 3)
            k += 1
    trave(m, 'tessuto', '#101010', (.42, 1.98, .045), (.6, 2.12, .045), .045, .008)
    for i in range(11):
        x, z = -.5 + i * .1 + rng.uniform(-.015, .015), .1 + (i % 3) * .1 + rng.uniform(-.01, .02)
        Cil(m, 'vetro', '#7a2a24', x, z, .818, .89, .032, 10)
        if i not in (3, 8):
            Cil(m, 'liscio', '#ffb040', x, z, .89, .915, .009, 6, r1=.001, e=2)
    vaso(m, .48, .818, .09, .05, rng, 'fiori', '#c9c2ae')
    return m


def stazione(n):
    """Via crucis: formella in cornice con croce e figure a rilievo, numerata da tacche. Fronte +z, retro a z=0, centro (0,0)."""
    m = Mod('ch_stazione_%d' % n)
    B(m, 'legno', '#3a2414', -.2, -.27, 0, .2, .27, .03)
    B(m, 'pietra', '#c4b89c', -.16, -.23, .03, .16, .23, .04)
    B(m, 'legno', '#3a2414', -.028, .27, 0, .028, .46, .025)
    B(m, 'legno', '#3a2414', -.085, .35, 0, -.028, .4, .025)
    B(m, 'legno', '#3a2414', .028, .35, 0, .085, .4, .025)
    d = (n % 3 - 1) * .04
    trave(m, 'pietra', '#8a7a60', (-.11 + d, -.14, .048), (.09 + d, .17, .048), .03, .016)
    trave(m, 'pietra', '#8a7a60', (-.04 + d, .13, .048), (.13 + d, .02, .048), .03, .016)
    for x, h in ((-.07 - d, .2), (.075, .16 + d)):
        Cil(m, 'pietra', '#a89880', x, .062, -.21, -.21 + h, .038, 8, r1=.02)
        Sf(m, 'pietra', '#a89880', x, -.18 + h, .062, .024, .028, .02, 7, 4)
    for k in range(n % 5 + 1):
        B(m, 'metallo', ORO, -.09 + k * .04, -.262, .03, -.07 + k * .04, -.24, .034)
    return m


def lampadario_ferro():
    """Corona di ferro con otto candele elettriche, appesa da y=alto. Origine a y=0."""
    m = Mod('ch_lampadario')
    fe, y = '#2a2624', 3.9
    for i in range(16):
        a, b = i * math.pi / 8, (i + 1) * math.pi / 8
        Tu(m, 'metallo', fe, (.6 * math.cos(a), y, .6 * math.sin(a)), (.6 * math.cos(b), y, .6 * math.sin(b)), .022, 6)
    for i in range(8):
        a = i * math.pi / 4
        x, z = .6 * math.cos(a), .6 * math.sin(a)
        Cil(m, 'metallo', ORO, x, z, y + .02, y + .045, .045, 8)
        Cil(m, 'liscio', '#e8dcc0', x, z, y + .045, y + .16, .014, 6)
        Cil(m, 'liscio', '#ffd080', x, z, y + .16, y + .22, .016, 6, r1=.001, e=2)
    for i in range(4):
        a = i * math.pi / 2
        Tu(m, 'metallo', fe, (.6 * math.cos(a), y, .6 * math.sin(a)), (0, y + .75, 0), .007, 4)
    Tu(m, 'metallo', fe, (0, y + .75, 0), (0, 5.55, 0), .01, 5)
    return m


def vetrata(m, asse, c, s, h, a0, a1, y0, imposta, rng):
    """Finestra ad arco con vetrata a losanghe colorate e piombi."""
    spalle(m, 'intonaco', '#c9bc9a', asse, c, s, h, .3)
    riempi(m, 'metallo', '#1b1a18', asse, c, s, h, .3)
    ac, r = (a0 + a1) / 2, (a1 - a0) / 2
    w = r - .05
    yy = y0 + .05
    j = 0
    while yy < imposta - .02:
        y1 = min(yy + .32, imposta)
        for i in range(3):
            u0, u1 = ac - w + i * 2 * w / 3 + .012, ac - w + (i + 1) * 2 * w / 3 - .012
            t = VETRI[2] if (i == 1 and j % 2 == 0) else rng.choice(VETRI)
            Qd(m, 'vetro', t, P(asse, c, u0, yy, s * .29), P(asse, c, u1, yy, s * .29), P(asse, c, u1, y1 - .024, s * .29), P(asse, c, u0, y1 - .024, s * .29), P(asse, c, ac, yy, -s), 1)
        yy, j = y1, j + 1
    for i in range(5):
        g0, g1 = math.pi * i / 5 + .04, math.pi * (i + 1) / 5 - .04
        q = lambda g, rr: P(asse, c, ac + rr * math.cos(g), imposta + rr * math.sin(g), s * .29)
        Qd(m, 'vetro', VETRI[i], q(g0, .08), q(g0, w), q(g1, w), q(g1, .08), P(asse, c, ac, imposta, -s), 1)
    # davanzale e cornice
    iv.bx(m, 'pietra', '#b8b09c', asse, c, a0 - .08, y0 - .09, -s * .09, a1 + .08, y0 - .001, 0)
    for i in range(9):
        g = math.pi * (i + .5) / 9
        trave(m, 'mattone', MATT if i % 2 else '#b0745a', P(asse, c, ac + (r + .01) * math.cos(g), imposta + (r + .01) * math.sin(g), -s * .02),
              P(asse, c, ac + (r + .14) * math.cos(g), imposta + (r + .14) * math.sin(g), -s * .02), r * math.pi / 9 * .92, .036)


def chiesa():
    W, D, rng = CHW, CHD, random.Random(71)
    st = Stanza('chiesa_interno', W, D, CH_COL, W / 2, 1.8, 3.5)
    m = st.m
    # ---- pavimento: marmo a scacchi e passatoia rossa
    pavimento(m, W, D, .6, '#8a8478', '#b4ad9c', 'pietra')
    for x0, x1, t, y in ((3.9, 5.1, '#8a6a30', .006), (3.98, 5.02, '#6a2226', .009)):
        B(m, 'tessuto', t, x0, y - .004, .65, x1, y, 13.2)
    # ---- gradino del presbiterio
    B(m, 'pietra', '#b8b09c', 0, 0, 13.2, W, PED - .02, D)
    B(m, 'pietra', '#d8d2c0', 0, PED - .02, 13.16, W, PED, D)
    B(m, 'tessuto', '#6a2226', 3.3, PED, 13.6, 5.7, PED + .006, 16.9)
    st.scatola('pedana', (0, 0, 13.16), (W, PED, D))
    # ---- muri
    zf = (4.0, 7.45, 10.95, 14.45)
    finestre = [arco(z - .42, z + .42, 2.65, 4.3) for z in zf]
    porta = arco(3.6, 5.4, 0, 2.6, 16)
    rosone = tondo(W / 2, 5.05, .85, 20)
    nicchia = arco(6.6, 7.7, 1.25, 2.75)
    buchi = {'S': [porta, rosone], 'N': [nicchia], 'W': finestre, 'E': finestre}
    for k, (asse, c, L, s) in lati(W, D).items():
        alto = falda if asse == 'z' else CH_GR
        ex = (W / 2,) if asse == 'z' else ()
        muro(m, 'pietra_muro', PIETRA, asse, c, s, 0, L, 0, 1.3, buchi[k], ex)
        muro(m, 'intonaco', CREMA, asse, c, s, 0, L, 1.3, alto, buchi[k], ex)
        vani = [(3.6, 5.4)] if k == 'S' else [(6.55, 7.75)] if k == 'N' else []
        d0, d1 = (0, L) if asse == 'z' else (.06, L - .06)
        for a0, a1 in iv.tagli(d0, d1, vani):                                             # ricorsi di mattoni: cimasa dello zoccolo
            iv.bx(m, 'mattone', MATT, asse, c, a0, 1.3, 0, a1, 1.4, -s * .045)
        if asse == 'x':
            iv.bx(m, 'mattone', MATT, asse, c, .06, 5.36, 0, L - .06, 5.46, -s * .05)
    for f, z in zip(finestre, zf):
        vetrata(m, 'x', 0, -1, f, z - .42, z + .42, 2.65, 4.3, rng)
        vetrata(m, 'x', W, 1, f, z - .42, z + .42, 2.65, 4.3, rng)
    # lesene sotto le capriate
    capriate = (2.2, 5.7, 9.2, 12.7, 16.2)
    for z in capriate:
        for x, d in ((0, 1), (W, -1)):
            y0 = PED if z > 13.2 else 0
            B(m, 'pietra', '#a89c80', x, y0, z - .24, x + d * .13, y0 + .5, z + .24)
            B(m, 'intonaco', '#e0d4b6', x, y0 + .5, z - .18, x + d * .09, 5.3, z + .18)
            for y in (2.3, 3.3, 4.3):
                B(m, 'mattone', MATT, x + d * .09, y, z - .18, x + d * .096, y + .08, z + .18)
            B(m, 'pietra', '#c4bca6', x, 5.3, z - .22, x + d * .14, 5.5, z + .22)
    # ---- tetto: falde a doghe, colmo, arcarecci e capriate
    for x0, x1 in ((0, W / 2), (W / 2, W)):
        Qd(m, 'legno', '#5a3e26', (x0, falda(x0), 0), (x1, falda(x1), 0), (x1, falda(x1), D), (x0, falda(x0), D), (W / 2, 0, D / 2))
    for x in (.9, 2.3, 3.5, 5.5, 6.7, 8.1):
        trave(m, 'legno', '#3a2616', (x, falda(x) - .07, 0), (x, falda(x) - .07, D), .12, .11)
    B(m, 'legno', '#32200f', W / 2 - .1, CH_COL - .26, 0, W / 2 + .1, CH_COL - .04, D)
    for x, d in ((0, 1), (W, -1)):
        B(m, 'legno', '#3a2616', x, CH_GR - .14, 0, x + d * .1, CH_GR - .001, D)
    for z in capriate:
        B(m, 'legno', '#4a3018', 0, 5.5, z - .11, W, 5.7, z + .11)
        for x0 in (0.0, W):
            trave(m, 'legno', '#4a3018', (x0, CH_GR - .2, z), (W / 2, CH_COL - .34, z), .16, .16)
        B(m, 'legno', '#4a3018', W / 2 - .09, 5.7, z - .09, W / 2 + .09, CH_COL - .26, z + .09)
        for sx in (-1, 1):
            trave(m, 'legno', '#3a2616', (W / 2 + sx * .08, 5.72, z), (W / 2 + sx * 1.7, falda(W / 2 + 1.7) - .26, z), .1, .1)
        B(m, 'metallo', '#2a2624', W / 2 - .1, 5.48, z - .12, W / 2 + .1, 5.9, z + .12)
    # ---- portone (dentro l'arco): due ante a riquadri, architrave, lunetta a raggi
    spalle(m, 'intonaco', '#c9bc9a', 'z', 0, -1, porta, .25)
    riempi(m, 'metallo', '#1b1a18', 'z', 0, -1, porta, .25)
    for x0, x1 in ((3.6, 4.495), (4.505, 5.4)):
        B(m, 'legno', '#4a2c18', x0, 0, -.22, x1, 2.56, -.14)
        for y0, y1 in ((.14, .82), (.94, 1.62), (1.74, 2.44)):
            B(m, 'legno', '#6b4426', x0 + .12, y0, -.14, x1 - .12, y1, -.115)
            B(m, 'legno', '#5a3820', x0 + .19, y0 + .07, -.115, x1 - .19, y1 - .07, -.1)
            for bx_ in (x0 + .08, x1 - .08):
                Sf(m, 'metallo', '#2a2624', bx_, y0 - .02, -.138, .018, .018, .012, 6, 3)
        Sf(m, 'metallo', ORO, 4.5 + (-.1 if x0 < 4 else .1), 1.18, -.11, .035, .035, .03, 8, 5)
    B(m, 'legno', '#3a2414', 3.6, 2.56, -.2, 5.4, 2.7, -.03)
    for i in range(5):
        g0, g1 = math.pi * i / 5 + .03, math.pi * (i + 1) / 5 - .03
        q = lambda g, rr: (4.5 + rr * math.cos(g), 2.7 + rr * .92 * math.sin(g), -.24)
        Qd(m, 'vetro', VETRI[i], q(g0, .18), q(g0, .82), q(g1, .82), q(g1, .18), (4.5, 2.6, 5), 1)
    Sf(m, 'metallo', ORO, 4.5, 2.71, -.2, .12, .12, .03, 12, 5)
    for i in range(13):                                                        # ghiera dell'arco
        g = math.pi * (i + .5) / 13
        trave(m, 'pietra', '#c4bca6' if i % 2 else '#a89c80', (4.5 + .92 * math.cos(g), 2.6 + .92 * math.sin(g), .035),
              (4.5 + 1.14 * math.cos(g), 2.6 + 1.14 * math.sin(g), .035), .2, .07)
    for x in (3.37, 5.41):
        B(m, 'pietra', '#c4bca6', x, 1.401, 0, x + .22, 2.6, .07)
        B(m, 'pietra', '#c4bca6', x, 0, 0, x + .22, 1.299, .07)
    # ---- rosone visto da dentro (gli stessi spicchi dell'esterno)
    spalle(m, 'intonaco', '#c9bc9a', 'z', 0, -1, rosone, .26)
    riempi(m, 'metallo', '#1b1a18', 'z', 0, -1, rosone, .26)
    for i in range(8):
        g0, g1 = math.pi * i / 4 + .05, math.pi * (i + 1) / 4 - .05
        gm = (g0 + g1) / 2
        q = lambda g, rr: (W / 2 + rr * math.cos(g), 5.05 + rr * math.sin(g), -.25)
        t = ['#8a2a30', '#2a4a8a', '#2a6a48', '#8a4a2a'][i % 4]
        Qd(m, 'vetro', t, q(g0, .25), q(g0, .66), q(gm, .77), q(gm, .25), (W / 2, 5, 5), 1)
        Qd(m, 'vetro', t, q(gm, .25), q(gm, .77), q(g1, .66), q(g1, .25), (W / 2, 5, 5), 1)
        Tu(m, 'pietra', '#c4bca6', (W / 2 + .2 * math.cos(g0 - .05), 5.05 + .2 * math.sin(g0 - .05), -.21),
           (W / 2 + .85 * math.cos(g0 - .05), 5.05 + .85 * math.sin(g0 - .05), -.21), .022, 6)
    Tu(m, 'vetro', '#b88a20', (W / 2, 5.05, -.255), (W / 2, 5.05, -.23), .2, 16, e=1)
    for rr, rag, zz in ((.93, .085, .01), (.21, .028, -.21)):
        for i in range(24):
            g0, g1 = math.pi * i / 12, math.pi * (i + 1) / 12
            Tu(m, 'pietra', '#c4bca6', (W / 2 + rr * math.cos(g0), 5.05 + rr * math.sin(g0), zz), (W / 2 + rr * math.cos(g1), 5.05 + rr * math.sin(g1), zz), rag, 7)
    # ---- nicchia della Madonna della Neve (muro nord)
    spalle(m, 'intonaco', '#b8c4cc', 'z', D, 1, nicchia, .42)
    riempi(m, 'intonaco', '#3a5070', 'z', D, 1, nicchia, .42)
    B(m, 'pietra', '#d8d2c0', 6.5, 1.14, D - .16, 7.8, 1.249, D)
    for i in range(11):
        g = math.pi * (i + .5) / 11
        trave(m, 'pietra', '#c4bca6', (7.15 + .57 * math.cos(g), 2.75 + .57 * math.sin(g), D - .03), (7.15 + .72 * math.cos(g), 2.75 + .72 * math.sin(g), D - .03), .15, .056)
    st.ins(statua_madonna(), 7.15, D + .16, 180, y=1.251)
    nc = Mod('ch_nicchia_ceri')
    for x in (-.42, .42):
        cero(nc, x, 0, 0, .14)
    st.ins(nc, 7.15, D - .08, 0, y=1.25)
    # ---- presbiterio: crocifisso, tabernacolo, altare, ambone, sedia del prete
    st.ins(crocifisso(), W / 2, D - .001, 180, y=2.35)
    tb = Mod('ch_tabernacolo')
    B(tb, 'pietra', '#c9c2ae', -.95, 0, 0, .95, 1.0, .42)
    B(tb, 'pietra', '#d8d2c0', -1.02, 1.0, 0, 1.02, 1.08, .46)
    B(tb, 'metallo', ORO, -.3, 1.08, .02, .3, 1.62, .34)
    B(tb, 'metallo', '#c9a850', -.2, 1.15, .34, .2, 1.55, .352)
    B(tb, 'metallo', '#6a4a1a', -.015, 1.22, .352, .015, 1.5, .36)
    B(tb, 'metallo', '#6a4a1a', -.09, 1.39, .352, -.015, 1.42, .36)
    B(tb, 'metallo', '#6a4a1a', .015, 1.39, .352, .09, 1.42, .36)
    trave(tb, 'metallo', ORO, (-.34, 1.63, .18), (0, 1.86, .18), .34, .05)
    trave(tb, 'metallo', ORO, (0, 1.86, .18), (.34, 1.63, .18), .34, .05)
    for x in (-.75, -.52, .52, .75):
        cero(tb, x, 1.08, .22, .24)
    Cil(tb, 'vetro', '#9a2a20', .9, .3, 1.08, 1.2, .045, 10, e=1)
    st.ins(tb, W / 2, D - .06, 180, y=PED, coll='tabernacolo')
    st.ins(altare(), W / 2, 15.35, 180, y=PED + .006, coll='altare')
    st.ins(ambone(), 2.2, 13.85, 180, y=PED, coll='ambone')
    sg = iv.sedia('ch_sedia', '#4a2f1c', '#6a2226', h_sch=1.25, lato=.5)
    st.ins(sg, 1.0, 17.2, 160, y=PED, coll='sedia_prete')
    ch = iv.sedia('ch_sedia_chierico', '#4a2f1c', '#6a2226', h_sch=.92, lato=.4)
    st.ins(ch, 1.8, 17.4, 180, y=PED, coll='sedia_chierico')
    fl = Mod('ch_fiori')
    for x, z in ((0, 0), (.4, .25)):
        Cil(fl, 'pietra', '#c9c2ae', x, z, 0, .55 - z, .13, 8, r1=.11)
        vaso(fl, x, .55 - z, z, .12, rng, 'fiori', '#8a5a38')
    st.ins(fl, .4, 14.3, 0, y=PED, coll='fiori')
    # ---- panche (fila 1 = davanti all'altare)
    zz = [4.9 + i * 1.22 for i in range(6)]
    for i, z in enumerate(reversed(zz)):
        for j, x in enumerate((2.25, 6.75)):
            st.ins(panca('ch_panca_%d_%d' % (i, j), (None, .5, None, -.8, None, .9, -.3, None, None, .2, None, -.6)[i * 2 + j]), x, z, 0, coll='panca')
            for q, dx in enumerate((-.78, 0, .78)):
                st.punto('panca_%d_%d' % (i + 1, j * 3 + q + 1), x + dx, .45, z, 0)
    # ---- ingresso: acquasantiera, registro, fonte, confessionale, scomparsi
    st.ins(acquasantiera(), 5.95, .34, coll='acquasantiera')
    st.ins(registro(), 2.7, .36, 0, coll='registro')
    st.ins(confessionale(), .61, 2.75, 90, coll='confessionale')
    st.ins(fonte(), 7.45, 2.9, coll='fonte')
    st.ins(angolo_scomparsi(), W - .06, .85, 270, coll='scomparsi')
    # bacheca avvisi vicino al portone
    B(m, 'legno', '#3a2414', 1.0, 1.5, 0, 1.9, 2.2, .025)
    B(m, 'cartone', '#8a7452', 1.04, 1.54, .025, 1.86, 2.16, .03)
    for x0, y0, x1, y1 in ((1.1, 1.8, 1.34, 2.1), (1.4, 1.62, 1.62, 1.94), (1.66, 1.86, 1.8, 2.08), (1.12, 1.6, 1.3, 1.74)):
        B(m, 'liscio', '#e4dcc4', x0, y0, .03, x1, y1, .034)
    # ---- portacandele votivo e offerte
    pc, posti = portacandele()
    st.ins(pc, 7.3, 12.72, 180, coll='portacandele')
    for i, (x, y, z) in enumerate(posti):
        st.punto('candela_%d' % (i + 1), 7.3 - x, y, 12.72 - z, 180)
    st.ins(cassetta_offerte(), 6.15, 12.72, 180, coll='offerte')
    # ---- via crucis (1-7 a ovest, 8-14 a est) e lampadari
    zs = (4.0, 4.85, 6.55, 8.35, 10.0, 11.35, 13.55)
    for i, z in enumerate(zs):
        z_ = {4.0: 4.3}.get(z, z)
        st.ins(stazione(i + 1), .001, z_, 90, y=1.9)
        st.ins(stazione(i + 8), W - .001, zs[6 - i] if zs[6 - i] != 4.0 else 4.3, 270, y=1.9)
    lm = lampadario_ferro()
    st.ins(lm, W / 2, 5.7)
    st.ins(lm, W / 2, 9.2)
    st.punto('altare', W / 2, PED, 16.2, 180)
    st.punto('ambone', 2.2, PED, 14.4, 180)
    st.punto('offerte', 6.15, 0, 12.1, 0)
    st.punto('confessionale', 1.55, 0, 2.75, 270)
    st.punto('scomparsi', 7.95, 0, .85, 90)
    st.punto('registro', 2.7, 0, 1.0, 180)
    st.punto('madonna', 7.15, 1.25, D + .16, 180)
    st.punto('acquasantiera', 5.95, 0, .95, 180)
    st.luce(4.5, 3.9, 5.7, '#ffc580', 8.0, 1.2)
    st.luce(4.5, 3.9, 9.2, '#ffc580', 8.0, 1.2)
    st.luce(4.5, 3.0, 14.4, '#ffd8a0', 6.0, 1.1)
    st.luce(7.3, 1.5, 12.4, '#ff9a40', 3.0, 1.0)
    st.luce(8.4, 1.3, .85, '#ff8a30', 2.2, .8)
    st.luce(7.15, 2.6, 17.4, '#cfe0ff', 2.5, .7)
    st.luce(.8, 3.9, 7.45, '#8a9ac8', 4.0, .5)
    st.luce(8.2, 3.9, 10.95, '#c89a70', 4.0, .5)
    st.luce(4.5, 4.6, 1.2, '#b0a0c8', 4.0, .6)


# ================================================================= SETTA (la chiesa nuova)
# alfabeto a tratti sulla griglia 2 x 4: scritte a mano sui manifesti
TRATTI = {
    'A': '00-03-14-23-20 02-22', 'C': '24-04-00-20', 'D': '00-04-14-23-21-10-00', 'E': '24-04-00-20 02-12', 'F': '24-04-00 02-12',
    'G': '24-04-00-20-22-12', 'H': '00-04 20-24 02-22', 'I': '10-14', 'L': '04-00-20', 'M': '00-04-12-24-20', 'N': '00-04-20-24', 'O': '00-04-24-20-00',
    'P': '00-04-24-22-02', 'R': '00-04-24-22-02 12-20', 'S': '24-04-02-22-20-00', 'T': '04-24 14-10', 'U': '04-00-20-24', 'V': '04-10-24', ' ': '',
}


def manifesto(m, lato, W, D, a, y, righe, rng, alto=.16, inchiostro='#1c2230'):
    """Foglio bianco scritto a mano sul muro 'lato', centrato in (a, y): si legge da dentro la stanza."""
    asse, c, _, s = lati(W, D)[lato]
    verso = s if asse == 'z' else -s                       # direzione in cui avanza la scrittura
    passo = alto * .68
    lw = max(len(t) for t in righe) * passo + .16
    hh = len(righe) * alto * 1.45 + .12
    iv.bx(m, 'liscio', '#f6f5ee', asse, c, a - lw / 2, y - hh / 2, -s * .002, a + lw / 2, y + hh / 2, -s * .012)
    for da in (-lw / 2 + .04, lw / 2 - .09):
        iv.bx(m, 'liscio', '#b8b49a', asse, c, a + da, y + hh / 2 - .025, -s * .012, a + da + .05, y + hh / 2 + .02, -s * .015)
    for i, testo in enumerate(righe):
        yb = y + hh / 2 - .06 - (i + 1) * alto * 1.45 + alto * .25
        x = -len(testo) * passo / 2
        for ch in testo:
            for tratto in TRATTI[ch].split():
                pts = [(x + int(q[0]) * alto * .2, yb + int(q[1]) * alto * .25) for q in tratto.split('-')]
                pts = [(u + rng.uniform(-.005, .005), v + rng.uniform(-.005, .005)) for u, v in pts]
                for (u0, v0), (u1, v1) in zip(pts, pts[1:]):
                    ln = math.hypot(u1 - u0, v1 - v0) or 1
                    du, dv = (u1 - u0) / ln * alto * .045, (v1 - v0) / ln * alto * .045
                    q = lambda u, v: P(asse, c, a + verso * u, v, -s * .0145)
                    Qd(m, 'liscio', inchiostro, q(u0 - du + dv, v0 - dv - du), q(u1 + du + dv, v1 + dv - du), q(u1 + du - dv, v1 + dv + du), q(u0 - du - dv, v0 - dv + du), P(asse, c, a, y, -s * 9))
            x += passo


def sedia_plastica(k):
    """Sedia da giardino in plastica: tre modelli spaiati. Fronte +z, seduta a y=0,45."""
    m = Mod('set_sedia_%d' % k)
    t = ['#f2f3f0', '#e4e5dd', '#eceff0'][k]
    for sx in (-1, 1):
        for sz in (-1, 1):
            Tu(m, 'liscio', t, (sx * .22, .006, sz * .21), (sx * .18, .43, sz * .17), .018, 5, r1=.024)
    B(m, 'liscio', t, -.21, .42, -.2, .21, .455, .21)
    for sx in (-1, 1):
        Tu(m, 'liscio', t, (sx * .18, .44, -.18), (sx * .2, .86, -.25), .022, 5, r1=.018)
    if k == 0:                                    # schienale a doghe verticali
        for x in (-.11, 0, .11):
            trave(m, 'liscio', t, (x, .55, -.2), (x, .8, -.242), .055, .014)
        trave(m, 'liscio', t, (-.2, .82, -.245), (.2, .82, -.245), .02, .09)
    elif k == 1:                                  # fasce orizzontali
        for y, z in ((.6, -.208), (.72, -.228), (.83, -.247)):
            trave(m, 'liscio', t, (-.19, y, z), (.19, y, z), .016, .07)
    else:                                         # schienale pieno e braccioli
        trave(m, 'liscio', t, (0, .56, -.202), (0, .84, -.247), .34, .016)
        for sx in (-1, 1):
            B(m, 'liscio', t, sx * .2, .64, -.16, sx * .26, .665, .18)
            Tu(m, 'liscio', t, (sx * .22, .43, .15), (sx * .23, .645, .15), .016, 6)
    return m


def fiamma_cero(m, x, y, z, h, r=.022, tinta='#e8dcc0'):
    Cil(m, 'liscio', tinta, x, z, y, y + h, r, 8)
    Cil(m, 'liscio', '#ffb040', x, z, y + h, y + h + .04, r * .5, 6, r1=.001, e=2)


def cassa_audio(nome, alto):
    """Altoparlante, fronte +z: su treppiede (alto) o posato a terra."""
    m = Mod(nome)
    y0 = 1.55 if alto else 0
    if alto:
        for k in range(3):
            a = k * 2.094 + .5
            Tu(m, 'metallo', '#3a3d40', (.28 * math.cos(a), .012, .28 * math.sin(a)), (0, .5, 0), .014, 6)
        Tu(m, 'metallo', '#3a3d40', (0, .5, 0), (0, 1.55, 0), .02, 8)
    B(m, 'gomma' if alto else 'legno', '#1d1e22' if alto else '#4a2f1c', -.21, y0, -.16, .21, y0 + .6, .15)
    for y, r in ((.19, .14), (.46, .07)):
        Tu(m, 'metallo', '#4a4d52', (0, y0 + y, .15), (0, y0 + y, .162), r, 16)
        Tu(m, 'gomma', '#0c0c0e', (0, y0 + y, .162), (0, y0 + y, .17), r * .5, 12)
    Sf(m, 'liscio', '#40d070', .17, y0 + .05, .154, .008, .008, .006, 5, 3, e=2)
    return m


def giradischi():
    """Mobile col giradischi acceso e i dischi in copertina. Fronte +z."""
    m, rng = Mod('set_giradischi'), random.Random(79)
    for x in (-.52, .52):
        for z in (-.2, .2):
            Tu(m, 'legno', '#3a2414', (x, .006, z), (x * .96, .2, z * .96), .018, 6, r1=.03)
    B(m, 'legno', '#5a3a22', -.58, .2, -.25, .58, .72, .25)
    for k in range(22):
        x = -.5 + k * .045
        B(m, 'cartone', rng.choice(['#8a2a30', '#2a4a7a', '#c8962a', '#2a6a48', '#d8d0b8', '#5a2a6a']), x, .28, .25, x + .032, .62, .258 + (k % 3) * .004)
    B(m, 'liscio', '#2a2a2e', -.28, .72, -.19, .2, .8, .19)
    Cil(m, 'gomma', '#101012', -.07, 0, .8, .812, .165, 24)
    Cil(m, 'stampa_a', '#c8383a', -.07, 0, .812, .815, .055, 14)
    Cil(m, 'metallo', '#c8cdd0', -.07, 0, .815, .828, .006, 6)
    Tu(m, 'metallo', '#c8cdd0', (.14, .84, -.13), (.02, .828, .04), .006, 5)
    Cil(m, 'metallo', '#8d9499', .14, -.13, .8, .845, .022, 8)
    fiamma_cero(m, .42, .72, -.05, .16)
    fiamma_cero(m, -.45, .72, .05, .1)
    return m


def divano(nome, tinta, chiaro):
    """Divano di velluto consumato a due posti, largo 1,9 e profondo 0,9. Fronte +z, seduta a y=0,45."""
    m = Mod(nome)
    for x in (-.86, .86):
        for z in (-.36, .36):
            Cil(m, 'legno', '#2a1a10', x, z, 0, .1, .025, 8, r1=.04)
    B(m, 'tessuto', tinta, -.93, .1, -.44, .93, .34, .42)
    B(m, 'tessuto', tinta, -.93, .34, -.44, .93, .86, -.24)
    Tu(m, 'tessuto', tinta, (-.93, .86, -.34), (.93, .86, -.34), .1, 12)
    for sx in (-1, 1):
        B(m, 'tessuto', tinta, sx * .75, .34, -.24, sx * .93, .6, .42)
        Tu(m, 'tessuto', tinta, (sx * .84, .6, -.24), (sx * .84, .6, .43), .105, 12)
        x = sx * .375
        B(m, 'tessuto', tinta, x - .37, .34, -.24, x + .37, .41, .4)
        Sf(m, 'tessuto', tinta, x, .41, .08, .37, .045, .32, 12, 5)
        Sf(m, 'tessuto', tinta, x, .63, -.22, .35, .2, .085, 12, 6)
    Sf(m, 'tessuto', chiaro, -.55, .425, .1, .14, .008, .16, 10, 4)                  # velluto liso
    trave(m, 'tessuto', '#c8962a', (.6, .46, -.12), (.7, .7, -.17), .28, .1)          # cuscino buttato
    return m


def tenda(m, p0, p1, y0, y1, tinta, scuro, passo=.16, gonfio=.05):
    """Tenda pesante a pieghe tra i punti (x, z) p0 e p1."""
    dx, dz = p1[0] - p0[0], p1[1] - p0[1]
    ln = math.hypot(dx, dz)
    n = max(int(ln / passo), 2)
    nx, nz = -dz / ln, dx / ln
    for i in range(n):
        u0, u1 = i / n, (i + 1) / n
        d = gonfio if i % 2 else -gonfio * .2
        a = (p0[0] + dx * u0 + nx * d, p0[1] + dz * u0 + nz * d)
        b = (p0[0] + dx * u1 + nx * d, p0[1] + dz * u1 + nz * d)
        ym = (y0 + y1) / 2
        trave(m, 'tessuto', tinta if i % 2 else scuro, (a[0], ym, a[1]), (b[0], ym, b[1]), .035, y1 - y0 - (.02 if i % 2 else 0))


def palla_specchi(H):
    m, rng = Mod('set_lampadario_palla'), random.Random(73)
    y, r = H - .75, .26
    Tu(m, 'metallo', '#8d9499', (0, y + r, 0), (0, H - .005, 0), .006, 5)
    Sf(m, 'metallo', '#c8ced4', 0, y, 0, r, r, r, 14, 9)
    for k in range(36):
        a, b = rng.uniform(0, 6.28), rng.uniform(-1.2, 1.2)
        p = lambda rr: (rr * math.cos(b) * math.cos(a), y + rr * math.sin(b), rr * math.cos(b) * math.sin(a))
        trave(m, 'liscio', rng.choice(['#f4f8ff', '#f4f8ff', '#ff9ac0', '#9ac8ff', '#ffd890']), p(r - .004), p(r + .006), .035, .035)
    return m


def festone(m, p0, p1, n, calo=.25):
    """Filo di lampadine colorate tra due punti."""
    cols = ['#ff5a40', '#ffb030', '#ff4a90', '#8a60ff', '#40b0ff']
    pts = [tuple(p0[k] + (p1[k] - p0[k]) * i / n - (calo * 4 * (i / n) * (1 - i / n) if k == 1 else 0) for k in range(3)) for i in range(n + 1)]
    for a, b in zip(pts, pts[1:]):
        Tu(m, 'gomma', '#1b1b1d', a, b, .005, 3)
    for i, q in enumerate(pts[1:-1]):
        Sf(m, 'liscio', cols[i % 5], q[0], q[1] - .04, q[2], .028, .036, .028, 5, 3, e=2)


def microfono(m, x, z, y0=0.0, h=1.45):
    Cil(m, 'metallo', '#2a2d30', x, z, y0, y0 + .025, .15, 12)
    Tu(m, 'metallo', '#3a3d40', (x, y0 + .025, z), (x, y0 + h, z), .009, 6)
    Tu(m, 'metallo', '#3a3d40', (x, y0 + h, z), (x, y0 + h + .1, z + .14), .008, 5)
    Sf(m, 'gomma', '#1b1b1b', x, y0 + h + .11, z + .16, .028, .028, .034, 8, 5)


def rinfresco():
    """Tavolo lungo 2,2 con tovaglia bianca, vino e dolci in abbondanza: merendine, torte, bibite, bicchieri, damigiane, candele. Fronte +z."""
    m, rng = Mod('set_rinfresco'), random.Random(83)
    for x in (-1.0, 1.0):
        for z in (-.25, .25):
            Tu(m, 'metallo', '#9a9ea2', (x, .006, z), (x, .76, z), .018, 6)
    B(m, 'liscio', '#f7f8f6', -1.1, .76, -.34, 1.1, .79, .34)
    B(m, 'tessuto', '#f7f8f6', -1.1, .42, .34, 1.1, .79, .348)
    for x in (-1.108, 1.1):
        B(m, 'tessuto', '#f7f8f6', x, .42, -.34, x + .008, .79, .34)
    for i in range(3):                                                        # merendine in file ordinate
        for j in range(3):
            x, z = -1.0 + i * .14, -.2 + j * .17
            for k in range(2):
                y = .79 + k * .045
                B(m, 'cartone', ['#c8383a', '#e0a020', '#3a6ac0'][i], x - .06, y, z - .04, x + .06, y + .042, z + .04)
                B(m, 'liscio', '#f4f1e6', x - .035, y + .042, z - .025, x + .035, y + .044, z + .025)
    for x, z, col in ((-.5, -.1, '#f2d8c0'), (-.5, .2, '#5a2a1a')):                # torte con ciliegine
        Cil(m, 'metallo', '#c8cdd0', x, z, .79, .8, .14, 16)
        Cil(m, 'liscio', col, x, z, .8, .88, .115, 16)
        for k in range(7):
            Sf(m, 'liscio', '#b01828', x + .08 * math.cos(k * .9), .895, z + .08 * math.sin(k * .9), .017, .017, .017, 5, 3)
    for i in range(5):                                                        # bibite e bottiglie di vino
        x, z = -.28 + i * .11, -.17 + (i % 2) * .08
        col = ['#3a1a10', '#2a4a2a', '#4a1018', '#d86a10', '#2a4a2a'][i]
        Cil(m, 'vetro', col, x, z, .79, 1.02, .042, 8)
        Cil(m, 'vetro', col, x, z, 1.02, 1.1, .042, 8, r1=.014)
        Cil(m, 'liscio', '#d8d8d8', x, z, 1.1, 1.12, .017, 8)
        Cil(m, 'stampa_a', ['#c8383a', '#e8e0c8', '#c8a040'][i % 3], x, z, .86, .94, .044, 8)
    for i in range(7):                                                        # bicchieri pieni a meta'
        x = -.28 + i * .085
        Cil(m, 'liscio', '#eef4f6', x, .2, .79, .875, .022, 8, r1=.032)
        Cil(m, 'liscio', '#6a1020', x, .2, .875, .877, .029, 8)
    for x in (.34, .44):
        for k in range(4):
            Cil(m, 'liscio', '#eef4f6', x, -.19, .79 + k * .022, .808 + k * .022, .03, 8, r1=.035)
    for x in (.66, .95):                                                      # damigiane di vino nel cesto
        Cil(m, 'cartone', '#b08a4a', x, -.04, .79, .93, .13, 10, r1=.14)
        Sf(m, 'vetro', '#2a4a2a', x, .99, -.04, .125, .13, .125, 10, 6)
        Cil(m, 'vetro', '#2a4a2a', x, -.04, 1.09, 1.19, .032, 10)
        Cil(m, 'cartone', '#c09a6a', x, -.04, 1.19, 1.22, .024, 8)
    for x, z, h in ((-.1, .23, .001), (.45, .15, .2), (.56, .24, .12), (1.02, .22, .16)):
        if h > .01:
            fiamma_cero(m, x, .79, z, h)
    return m


def offerte_setta():
    """Urna delle offerte, molto piu' grande di quella della chiesa: piedistallo bianco, vetrina piena di banconote. Fronte +z."""
    m, rng = Mod('set_offerte'), random.Random(89)
    B(m, 'liscio', '#f4f5f2', -.3, 0, -.24, .3, .72, .24)
    B(m, 'liscio', '#f4f5f2', -.45, .72, -.3, .45, .78, .3)
    B(m, 'liscio', '#f9faf8', -.42, .78, -.27, .42, 1.3, .22)
    B(m, 'liscio', '#dfe3e2', -.36, .83, .22, .36, 1.2, .225)
    for k in range(40):
        x, y = rng.uniform(-.34, .21), .842 + (k % 10) * .03 + rng.uniform(0, .008)
        B(m, 'stampa_a', rng.choice(['#8a9a6a', '#b08a8a', '#8a8ab0', '#a8a070']), x, y, .225 + k * .0004, x + .13, y + .06, .2275 + k * .0004)
    for x0, y0, x1, y1 in ((-.38, .81, .38, .84), (-.38, 1.2, .38, 1.23), (-.38, .84, -.35, 1.2), (.35, .84, .38, 1.2)):
        B(m, 'metallo', ORO, x0, y0, .22, x1, y1, .25)
    B(m, 'metallo', ORO, -.44, 1.3, -.29, .44, 1.34, .24)
    B(m, 'liscio', '#08080a', -.2, 1.34, -.04, .2, 1.343, .01)
    return m


def catino():
    """Catino smaltato su sgabello bianco, acqua torbida, spugne, sapone e asciugamani piegati. Fronte +z."""
    m = Mod('set_catino')
    for x in (-.24, .24):
        for z in (-.18, .18):
            B(m, 'liscio', '#eef0ee', x - .025, 0, z - .025, x + .025, .66, z + .025)
    for y in (.22, .66):
        B(m, 'liscio', '#eef0ee', -.3, y, -.24, .3, y + .035, .24)
    for k in range(3):
        B(m, 'tessuto', '#f8f8f4', -.2, .255 + k * .045, -.17, .2, .297 + k * .045, .17)
    Cil(m, 'liscio', '#f4f6f8', -.06, 0, .695, .82, .14, 18, r1=.22)
    Cil(m, 'liscio', '#2a3a6a', -.06, 0, .82, .835, .228, 18)
    Cil(m, 'vetro', '#8a9088', -.06, 0, .835, .838, .2, 18)
    for x, z, col in ((-.12, .03, '#e8d070'), (.0, -.07, '#d8d8c8'), (.22, .14, '#a8c0c8')):
        y = .838 if x < .1 else .695
        Sf(m, 'tessuto', col, x, y + .025, z, .06, .025, .042, 8, 4)
    B(m, 'liscio', '#e8b8c0', .18, .695, -.18, .27, .725, -.12)
    return m


def setta():
    W, D, H, rng = 8.0, 13.0, 4.0, random.Random(97)
    st = Stanza('setta_interno', W, D, H, 4.0, 1.4, 2.4)
    m = st.m
    velluto, scuro = '#6a1a2a', '#4a101c'
    pavimento(m, W, D, .5, '#b8b6b0', '#c8c6c0')
    fin = [rett(z - .7, z + .7, 2.6, 3.3) for z in (3.2, 6.6, 9.8)]                   # finestre alte, schermate
    porta = rett(3.3, 4.7, 0, 2.4)
    for k, (asse, c, L, s) in lati(W, D).items():
        bu = [porta] if k == 'S' else fin if asse == 'x' else []
        muro(m, 'intonaco', '#dcd8d2', asse, c, s, 0, L, 0, H, bu)
        d0, d1 = (0, L) if asse == 'z' else (.02, L - .02)
        for a0, a1 in iv.tagli(d0, d1, [(3.3, 4.7)] if k == 'S' else []):
            iv.bx(m, 'liscio', '#8a8680', asse, c, a0, 0, 0, a1, .09, -s * .015)
        if asse == 'x':
            for h in fin:
                a0, a1 = h['a']
                spalle(m, 'intonaco', '#c8c4be', asse, c, s, h, .2)
                riempi(m, 'vetro', '#2a3440', asse, c, s, h, .2)
                for b0, b1 in ((a0 - .22, a0 + .3), (a1 - .3, a1 + .22)):          # drappi pesanti ai lati
                    pa, pb = P(asse, c, b0, 0, -s * .1), P(asse, c, b1, 0, -s * .1)
                    tenda(m, (pa[0], pa[2]), (pb[0], pb[2]), 2.15, 3.45, velluto, scuro, .1, .025)
                Tu(m, 'metallo', ORO, P(asse, c, a0 - .3, 3.47, -s * .1), P(asse, c, a1 + .3, 3.47, -s * .1), .018, 8)
    iv.porta_int(m, 'z', 0, -1, 3.3, 4.7, 2.4, '#d8dcda', '#9a9ea2', vetro=True, maniglia='#8d9499')
    # soffitto da capannone: travi reticolari; neon freddi solo sopra la parte "pulita"
    m.add('intonaco', '#8a8680', *iv.lastra(0, H, 0, W, H, D, (W / 2, 1, D / 2)))
    for z in (1.6, 4.9, 8.2, 11.5):
        for y in (3.55, 3.93):
            B(m, 'metallo', '#6a7074', 0, y, z - .04, W, y + .07, z + .04)
        for i in range(10):
            x0, x1 = i * W / 10, (i + 1) * W / 10
            trave(m, 'metallo', '#5a6064', (x0 + .03, 3.62 if i % 2 else 3.93, z), (x1 - .03, 3.93 if i % 2 else 3.62, z), .03, .03)
    for z in (8.4, 11.6):
        for x in (2.0, 6.0):
            B(m, 'metallo', '#c8ccce', x - .1, 3.9, z - .65, x + .1, 4.0, z + .65)
            for dx in (-.05, .05):
                Tu(m, 'liscio', '#eef8ff', (x + dx, 3.875, z - .6), (x + dx, 3.875, z + .6), .024, 8, e=3)
    for z0, z1 in ((.3, 3.4), (3.4, 6.4)):
        festone(m, (.05, 3.3, z0), (W - .05, 3.3, z1), 10, .45)
        festone(m, (W - .05, 3.3, z0), (.05, 3.3, z1), 9, .35)
    # pista libera in legno al centro
    for i in range(12):
        for j in range(11):
            x0, z0 = 2.2 + i * .3, 2.6 + j * .3
            m.add('legno', '#7a4a28' if (i + j) % 2 else '#5a3418', *iv.lastra(x0, .006, z0, x0 + .298, .006, z0 + .298, (4, 1, 4)))
    st.ins(palla_specchi(H), 4.0, 4.25)
    # ---- davanti: pedana, telo bianco con anello di luce, leggio, microfoni
    B(m, 'legno', '#c8c4ba', 1.0, 0, 10.3, 7.0, .17, D)
    B(m, 'tessuto', '#f2f3f0', .98, .17, 10.28, 7.02, .2, D)
    st.scatola('pedana', (.98, 0, 10.28), (7.02, .2, D))
    for i in range(28):
        x0 = 1.1 + i * 5.8 / 28
        d = .09 if i % 2 else .15
        B(m, 'tessuto', '#fbfcfa' if i % 2 else '#eef1ef', x0, .2, D - d, x0 + 5.8 / 28, 3.45, D - d + .025)
    Tu(m, 'metallo', '#9a9ea2', (1.0, 3.48, D - .12), (7.0, 3.48, D - .12), .025, 8)
    for i in range(24):
        g0, g1 = math.pi * i / 12, math.pi * (i + 1) / 12
        Tu(m, 'liscio', '#fff6dc', (4 + .62 * math.cos(g0), 2.55 + .62 * math.sin(g0), D - .2), (4 + .62 * math.cos(g1), 2.55 + .62 * math.sin(g1), D - .2), .03, 5, e=2)
    lg = Mod('set_leggio')
    B(lg, 'liscio', '#f7f8f6', -.3, 0, -.2, .3, .05, .2)
    B(lg, 'liscio', '#f7f8f6', -.12, .05, -.07, .12, 1.05, .07)
    trave(lg, 'liscio', '#f7f8f6', (0, 1.14, .2), (0, 1.05, -.2), .62, .04)
    B(lg, 'liscio', '#f7f8f6', -.1, 1.04, -.08, .1, 1.08, .08)
    Tu(lg, 'metallo', '#3a3d40', (.22, 1.11, .05), (.14, 1.42, -.1), .006, 5)
    Sf(lg, 'gomma', '#1b1b1b', .14, 1.43, -.105, .022, .028, .022, 6, 4)
    st.ins(lg, 4.0, 10.75, 0, y=.2, coll='leggio')
    mc = Mod('set_microfono')
    microfono(mc, 0, 0)
    st.ins(mc, 5.5, 10.95, 180, y=.2, coll='microfono')
    cs = cassa_audio('set_altoparlante', True)
    for x, rot in ((1.45, 160), (6.55, 200)):
        st.ins(cs, x, 10.85, rot, y=.2, coll='altoparlante')
    fl = Mod('set_fiori')
    Cil(fl, 'liscio', '#f7f8f6', 0, 0, 0, .7, .14, 12, r1=.11)
    Cil(fl, 'liscio', '#f7f8f6', 0, 0, .7, .92, .06, 12, r1=.12)
    for k in range(9):
        a, d, y = k * 2.4, .04 + .015 * (k % 5), 1.08 + .022 * (k % 6)
        Tu(fl, 'erba', '#5a7a5a', (0, .9, 0), (d * 2 * math.cos(a), y, d * 2 * math.sin(a)), .004, 3)
        Sf(fl, 'liscio', '#fbfbf7', d * 2 * math.cos(a), y, d * 2 * math.sin(a), .055, .038, .055, 6, 3)
    for x in (2.3, 6.2):
        st.ins(fl, x, 12.2, 0, y=.2, coll='fiori')
    ce = Mod('set_ceri_pedana')                                                      # fila di candele sul bordo della pedana
    for i in range(13):
        if i != 6:
            fiamma_cero(ce, -2.4 + i * .4, 0, (i % 2) * .08, .08 + (i % 3) * .05)
    st.ins(ce, 4.0, 10.4, 0, y=.2)
    # ---- 16 sedie spaiate ma allineate al centimetro
    modelli = [sedia_plastica(k) for k in range(3)]
    xs = (1.9, 2.6, 5.4, 6.1)
    for i in range(4):
        z = 9.45 - i * .9                                                             # fila 1 = davanti alla pedana
        for j, x in enumerate(xs):
            st.ins(modelli[rng.choice((0, 0, 0, 1, 2))], x, z, 0)
            st.punto('sedia_%d_%d' % (i + 1, j + 1), x, .455, z, 0)
        for k in (0, 2):
            st.scatola('sedie', (xs[k] - .27, 0, z - .27), (xs[k + 1] + .27, .87, z + .23))
    # ---- festa: divani lungo il muro ovest, candele, giradischi, tavolo, retro chiuso da tende
    d1, d2 = divano('set_divano_a', '#6a1a30', '#8a4a58'), divano('set_divano_b', '#3a2a5a', '#6a5a80')
    for i, (p, z) in enumerate(((d1, 2.9), (d2, 5.1))):
        st.ins(p, .5, z, 90, coll='divano')
        for q, dz in enumerate((-.375, .375)):
            st.punto('divano_%d' % (i * 2 + q + 1), .58, .455, z + dz, 90)
    tc = Mod('set_tavolino_ceri')
    Cil(tc, 'legno', '#3a2414', 0, 0, 0, .03, .11, 12)
    Cil(tc, 'legno', '#3a2414', 0, 0, .03, .45, .025, 8)
    Cil(tc, 'legno', '#5a3a22', 0, 0, .45, .48, .11, 14)
    for x, z, h in ((-.05, .02, .2), (.04, -.04, .13), (.035, .055, .08)):
        fiamma_cero(tc, x, .48, z, h)
    st.ins(tc, .3, 4.0, 0, coll='tavolino')
    st.ins(giradischi(), 1.55, .36, 0, coll='giradischi')
    ct = cassa_audio('set_cassa_terra', False)
    st.ins(ct, .5, .3, 20, coll='cassa_stereo')
    st.ins(ct, 2.55, .24, 0, coll='cassa_stereo')
    st.ins(rinfresco(), W - .42, 4.1, 270, coll='rinfresco')
    st.ins(offerte_setta(), W - .34, 6.6, 270, coll='offerte')
    st.ins(catino(), W - .34, 8.6, 270, coll='catino')
    # retro chiuso nell'angolo sud-est: due tende pesanti fino a terra e una striscia di luce sotto
    tenda(m, (5.75, .02), (5.75, 2.2), .05, 2.95, velluto, scuro)
    tenda(m, (5.75, 2.25), (W - .02, 2.25), .05, 2.95, velluto, scuro)
    Tu(m, 'metallo', ORO, (5.75, 2.98, 0), (5.75, 2.98, 2.3), .022, 8)
    Tu(m, 'metallo', ORO, (5.75, 2.98, 2.25), (W, 2.98, 2.25), .022, 8)
    B(m, 'liscio', '#ff6a30', 5.9, .001, 2.2, 7.85, .012, 2.21, e=2)
    st.scatola('retro', (5.65, 0, 0), (W, 2.95, 2.35))
    # ---- manifesti scritti a mano
    manifesto(m, 'W', W, D, 7.95, 1.75, ('FRONTI PULITE', 'CUORI PULITI'), rng, .16)
    manifesto(m, 'W', W, D, 9.7, 1.75, ('IL CIELO', 'VI ASPETTA'), rng, .13, '#2a4a8a')
    manifesto(m, 'E', W, D, 4.1, 2.0, ('TORNA DOMENICA',), rng, .16)
    manifesto(m, 'E', W, D, 6.6, 1.85, ('DONA LEGGERO',), rng, .13)
    manifesto(m, 'E', W, D, 7.75, 1.7, ('LAVATI', 'E SALI'), rng, .15)
    manifesto(m, 'E', W, D, 9.5, 1.75, ('NIENTE SEGNI', 'NIENTE PESI'), rng, .12, '#8a2a24')
    manifesto(m, 'S', W, D, 1.6, 1.9, ('SEI PRONTO',), rng, .18, '#2a4a8a')
    st.punto('predicatore', 4.0, .2, 11.3, 180)
    st.punto('predicatore_2', 5.5, .2, 11.35, 180)
    st.punto('rinfresco', 6.8, 0, 4.1, 90)
    st.punto('offerte', 6.8, 0, 6.6, 90)
    st.punto('catino', 6.8, 0, 8.6, 90)
    st.punto('giradischi', 1.55, 0, 1.25, 180)
    for i in range(6):
        x, z = 3.0 + (i % 3) * 1.0, 3.5 + (i // 3) * 1.5
        st.punto('pista_%d' % (i + 1), x, 0, z, (45, 0, 315, 135, 180, 225)[i])
    for x in (2.0, 6.0):
        st.luce(x, 3.75, 11.6, '#e4f2ff', 5.0, .8)
        st.luce(x, 3.75, 8.4, '#e4f2ff', 4.5, .5)
    st.luce(4.0, 2.6, 12.4, '#fff2d0', 3.0, .7)
    st.luce(1.2, 1.5, 4.0, '#ff8a30', 3.5, .9)
    st.luce(4.0, 2.9, 3.4, '#ff4a90', 4.5, .8)
    st.luce(5.6, 2.9, 5.2, '#8a60ff', 4.5, .7)
    st.luce(1.6, 2.4, 1.2, '#ffb030', 3.5, .7)
    st.luce(6.9, 1.9, 4.1, '#ff6a40', 3.0, .6)


# ================================================================= scrittura
def meta(sorgente, dst):
    """.meta copiato da un file fratello con guid nuovo (se c'e' gia', resta)."""
    if not dst.exists():
        import re
        dst.write_text(re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, sorgente.read_text()), newline='\n')


def costruisci():
    if not STANZE:
        chiesa(), panificio(), macelleria(), fioraia(), setta()
        candela('candela_accesa', True), candela('candela_spenta', False)
        macello.macello(sys.modules[__name__])
    return STANZE


def main():
    costruisci()
    USCITA.mkdir(parents=True, exist_ok=True)
    nomi = [s.nome for s in STANZE] + ['candela_accesa', 'candela_spenta']
    for nome in nomi:
        nv, nt, nm = iv.scrivi(nome, USCITA)
        for s in STANZE:
            if s.nome == nome and s.quads:
                macello.appendi_quad(USCITA, nome, s.quads)
        print('{}: {} vertici, {} triangoli, {} materiali'.format(nome, nv, nt, nm))
    (USCITA / 'interni.json').write_text(json.dumps(dict(stanze=[s.dati() for s in STANZE]), indent=1), newline='\n')
    usate = set()
    for nome in nomi:
        usate |= {r.split('/')[-1] for r in (USCITA / (nome + '.mtl')).read_text().split() if r.startswith('texture/')}
    for t in sorted(usate):
        for dst in (USCITA / 'texture', UNITY / 'texture'):
            dst.mkdir(exist_ok=True)
            shutil.copy(iv.RADICE / 'obj_v3' / 'texture' / t, dst / t)
        meta(UNITY / 'texture' / 'legno.png.meta', UNITY / 'texture' / (t + '.meta'))
    for nome in nomi:
        for est in ('.obj', '.mtl'):
            shutil.copy(USCITA / (nome + est), UNITY / (nome + est))
            meta(UNITY / ('bar_interno' + est + '.meta'), UNITY / (nome + est + '.meta'))
    shutil.copy(USCITA / 'interni.json', UNITY / 'interni.json')
    j = UNITY / 'interni.json.meta'
    if not j.exists():
        j.write_text('fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n' % uuid.uuid4().hex, newline='\n')
    print('scritto in', USCITA, 'e', UNITY)


if __name__ == '__main__':
    main()
