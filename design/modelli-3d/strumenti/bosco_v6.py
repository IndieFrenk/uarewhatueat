#!/usr/bin/env python3
"""v6: il bosco di Canolo (pini larici, faggi, abeti, querce, felci, erba, rovi...) per Understory.cs.

Uso: python bosco_v6.py  ->  Assets/Resources/Bosco/atlante.png + modelli.bytes   (richiede Pillow solo per scriverli)

Formato proprio invece di .obj: una mesh per variante e LOD, un solo materiale (atlante + colore per vertice), quindi un draw call
per variante; niente importer, niente Read/Write. Coordinate Unity (y in alto, metri, base a y=0). alfa del colore = peso del vento.

modelli.bytes: "BSC1", int n; per mesh: byte len + nome, int nv, int ni, nv*(3f pos, 3f normale, 2f uv, 4B rgba), ni*uint16.
Nomi: <variante>_<lod>, lod 0 o 1; <specie>_imp = sagoma a due cartelli incrociati per la distanza.
"""
import math
import random
import struct
from pathlib import Path

RADICE = Path(__file__).resolve().parents[3]
USCITA = RADICE / 'Assets' / 'Resources' / 'Bosco'

# tessere dell'atlante 4x4 (indice da sinistra a destra, dall'alto)
AGHI, ABETE, FAGGIO, QUERCIA, FELCE, ERBA, ROVO, CORTECCIA, ANELLI, ROCCIA, LETTIERA, BIANCO = range(12)
IMP = {'pino': 12, 'faggio': 13, 'abete': 14, 'quercia': 15}
VARIANTI = {'pino': 4, 'faggio': 3, 'abete': 3, 'quercia': 3}


# ---------------------------------------------------------------- vettori

def add(a, b): return (a[0] + b[0], a[1] + b[1], a[2] + b[2])
def sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])
def mul(a, k): return (a[0] * k, a[1] * k, a[2] * k)
def cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def norm(a):
    d = math.sqrt(a[0] * a[0] + a[1] * a[1] + a[2] * a[2])
    return (a[0] / d, a[1] / d, a[2] / d) if d > 1e-9 else (0.0, 1.0, 0.0)


def lerp(a, b, t): return add(a, mul(sub(b, a), t))


def rgb(h, k=1.0):
    return tuple(max(0, min(255, int(int(h[i:i + 2], 16) * k))) for i in (1, 3, 5))


def dirz(angolo, su=0.0):
    return norm((math.cos(angolo), su, math.sin(angolo)))


class M:
    """Mesh indicizzata con colore e peso del vento per vertice."""

    def __init__(self):
        self.v, self.i = [], []

    def vert(self, p, n, tile, u, v, col, vento=0.0):
        e = 0.008   # rientro anti-sbavatura tra tessere
        u = tile % 4 * 0.25 + (e + u * (1 - 2 * e)) * 0.25
        v = (3 - tile // 4) * 0.25 + (e + v * (1 - 2 * e)) * 0.25
        self.v.append((p, norm(n), (u, v), (col[0], col[1], col[2], int(max(0, min(1, vento)) * 255))))
        return len(self.v) - 1

    def quad(self, a, b, c, d):
        self.i += [a, b, c, a, c, d]

    @property
    def tri(self):
        return len(self.i) // 3

    def tubo(self, punti, raggi, lati, col, tile=CORTECCIA, vento=(0.0, 0.0), tappo=False):
        anelli = []
        for k, p in enumerate(punti):
            t = norm(sub(punti[min(k + 1, len(punti) - 1)], punti[max(k - 1, 0)]))
            a = norm(cross(t, (0, 0, 1) if abs(t[2]) < 0.9 else (1, 0, 0)))
            b = cross(t, a)
            w = vento[0] + (vento[1] - vento[0]) * k / max(1, len(punti) - 1)
            anello = []
            for s in range(lati):
                ang = s * 2 * math.pi / lati
                n = add(mul(a, math.cos(ang)), mul(b, math.sin(ang)))
                anello.append((add(p, mul(n, raggi[k])), n, w))
            anelli.append(anello)
        for k in range(len(punti) - 1):
            for s in range(lati):
                q = []
                for (anello, v) in ((anelli[k], 0.0), (anelli[k + 1], 1.0)):
                    for s2, u in ((s, s / lati), (s + 1, (s + 1) / lati)):
                        p, n, w = anello[s2 % lati]
                        q.append(self.vert(p, n, tile, u, v, col, w))
                self.quad(q[0], q[1], q[3], q[2])
        if tappo:   # testa tagliata (ceppi, tronchi caduti): anelli del legno
            for k, segno in ((0, -1), (len(punti) - 1, 1)):
                t = mul(norm(sub(punti[1], punti[0]) if k == 0 else sub(punti[-1], punti[-2])), segno)
                c = self.vert(punti[k], t, ANELLI, .5, .5, (216, 180, 130))
                giro = [self.vert(p, t, ANELLI, .5 + .5 * math.cos(s * 2 * math.pi / lati), .5 + .5 * math.sin(s * 2 * math.pi / lati), (216, 180, 130))
                        for s, (p, _, _) in enumerate(anelli[k])]
                for s in range(lati):
                    self.i += [c, giro[s], giro[(s + 1) % lati]]

    def carta(self, centro, asse_u, asse_v, tile, col, normale=None, vento=0.6):
        """Cartello centrato: asse_u e asse_v sono i semilati."""
        n = normale or norm(cross(asse_u, asse_v))
        q = [self.vert(add(add(centro, mul(asse_u, a)), mul(asse_v, b)), n, tile, (a + 1) / 2, (b + 1) / 2, col, vento)
             for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        self.quad(*q)

    def striscia(self, punti, larghi, lato, tile, col, piega=0.0, vento=(0.0, 1.0), normale=(0, 1, 0)):
        """Nastro lungo una curva (fronde, fili d'erba): piega > 0 = sezione a V (tre vertici per riga)."""
        righe = []
        n = len(punti) - 1
        for k, p in enumerate(punti):
            t = k / n
            w = vento[0] + (vento[1] - vento[0]) * t
            h = larghi[k]
            if piega:
                righe.append([self.vert(add(add(p, mul(lato, s * h)), (0, abs(s) * h * piega, 0)), add(normale, mul(lato, -s * .5)), tile, (s + 1) / 2, t, col, w)
                              for s in (-1, 0, 1)])
            else:
                righe.append([self.vert(add(p, mul(lato, s * h)), normale, tile, (s + 1) / 2, t, col, w) for s in (-1, 1)])
        for a, b in zip(righe, righe[1:]):
            for j in range(len(a) - 1):
                self.quad(a[j], a[j + 1], b[j + 1], b[j])


# ---------------------------------------------------------------- alberi
# Ogni variante e' uno "scheletro" (tronco, rami, ciuffi di chioma); LOD0 e LOD1 nascono dallo stesso scheletro, cosi' la sagoma non salta.

def lungo(tronco, y):
    """Punto del tronco alla quota y."""
    for a, b in zip(tronco, tronco[1:]):
        if y <= b[1]:
            return lerp(a, b, (y - a[1]) / max(1e-6, b[1] - a[1]))
    return tronco[-1]


def scheletro(specie, v):
    r = random.Random(100 * list(VARIANTI).index(specie) + v + 7)
    piega = (r.uniform(-1, 1), r.uniform(-1, 1))
    rami, ciuffi, secchi = [], [], []   # rami: (p0, p1, r0); ciuffi: (centro, raggio, direzione)

    def tronco(h, storto, seg=8):
        return [(piega[0] * storto * (k / seg) ** 2 + r.uniform(-.05, .05) * (k > 0), h * k / seg - (.25 if k == 0 else 0),
                 piega[1] * storto * (k / seg) ** 2 + r.uniform(-.05, .05) * (k > 0)) for k in range(seg + 1)]

    if specie == 'pino':   # laricio: fusto alto e nudo, chioma a palchi in cima, piatta nei vecchi
        h, rag = [13.5, 16.0, 11.0, 8.0][v], [.30, .40, .25, .15][v]
        tr = tronco(h, [.5, 1.1, 1.6, .3][v])
        base = [.55, .60, .50, .28][v]
        for k in range([22, 26, 20, 20][v]):
            t = k / [22, 26, 20, 20][v]
            y = h * (base + (1 - base) * t)
            a = k * 2.39996 + r.uniform(-.3, .3)
            lung = ([3.0, 3.8, 2.6, 2.0][v]) * (1 - .72 * t) * r.uniform(.75, 1.15)
            p0 = lungo(tr, y)
            p1 = add(p0, mul(dirz(a, r.uniform(-.1, .35)), lung))
            rami.append((p0, p1, rag * .28 * (1 - .5 * t)))
            ciuffi.append((p1, .62 + .25 * (1 - t), dirz(a)))
            ciuffi.append((add(lerp(p0, p1, .62), (0, .2, 0)), .55, dirz(a + .8)))
        ciuffi.append((add(tr[-1], (0, .15, 0)), .8, (1, 0, 0)))
        for k in range([4, 8, 6, 1][v]):   # rami secchi sul fusto nudo
            y = h * r.uniform(.2, base)
            p0 = lungo(tr, y)
            secchi.append((p0, add(p0, mul(dirz(r.uniform(0, 6.3), r.uniform(-.2, .3)), r.uniform(.4, 1.3))), .045))
    elif specie == 'faggio':   # fusto liscio, chioma densa e tonda
        h, rag = [11.0, 13.5, 7.0][v], [.28, .38, .13][v]
        tr = tronco(h * .8, [.4, .9, .5][v])
        cima = tr[-1]
        cy, rx, ry = h * .68, [3.2, 4.1, 1.8][v], [3.6, 4.4, 2.6][v]
        n = [46, 58, 30][v]
        for k in range(n):   # spirale sulla superficie (e un po' dentro) di un ellissoide
            q = 1 - 2 * (k + .5) / n
            a = k * 2.39996
            s = math.sqrt(1 - q * q) * r.uniform(.6, 1.05)
            c = (cima[0] * .6 + math.cos(a) * s * rx, cy + q * ry * r.uniform(.85, 1.1), cima[2] * .6 + math.sin(a) * s * rx)
            ciuffi.append((c, [.95, 1.1, .7][v] * r.uniform(.8, 1.15), dirz(a)))
            if k % 4 == 0:
                rami.append((lungo(tr, max(h * .3, c[1] - ry * .5)), c, rag * .3))
    elif specie == 'abete':   # conico, rami fino a terra
        h, rag = [12.0, 15.0, 6.5][v], [.27, .34, .13][v]
        tr = tronco(h, [.15, .45, .2][v])
        palchi = [13, 16, 8][v]
        for k in range(palchi):
            t = k / palchi
            y = h * ([.14, .24, .08][v] + ([.82, .72, .88][v]) * t)
            lung = [2.7, 3.0, 1.9][v] * (1 - .8 * t)
            for j in range(5):
                a = j * 2 * math.pi / 5 + k * 1.3 + r.uniform(-.25, .25)
                p0 = lungo(tr, y)
                p1 = add(p0, mul(dirz(a, r.uniform(-.38, -.12)), lung * r.uniform(.8, 1.15)))
                rami.append((p0, p1, .05 * (1 - .5 * t)))
                ciuffi.append((lerp(p0, p1, .58), lung * .52 + .15, dirz(a, -.25)))
        for k in range(9):   # cimale: senza, resta uno spillo nudo
            y = h * (.84 + .018 * k)
            ciuffi.append((lungo(tr, min(y, h - .26)), .85 - .07 * k, dirz(k * 2.4, -.2)))
        ciuffi.append((add(tr[-1], (0, -.1, 0)), .3, (1, 0, 0)))
        for k in range([3, 9, 0][v]):
            p0 = lungo(tr, h * r.uniform(.05, .22))
            secchi.append((p0, add(p0, mul(dirz(r.uniform(0, 6.3), -.3), r.uniform(.5, 1.2))), .035))
    else:   # quercia / castagno: tronco tozzo che si biforca, chioma larga a masse
        h, rag = [9.0, 11.0, 6.0][v], [.42, .55, .17][v]
        tr = tronco(h * .42, [.3, .6, .8][v], 4)
        forca = tr[-1]
        for k in range([4, 5, 3][v]):
            a = k * 2 * math.pi / [4, 5, 3][v] + r.uniform(-.4, .4)
            p1 = add(forca, mul(dirz(a, r.uniform(.5, 1.2)), h * r.uniform(.33, .46)))
            gom = add(lerp(forca, p1, .55), (r.uniform(-.4, .4), r.uniform(0, .5), r.uniform(-.4, .4)))
            rami.append((forca, gom, rag * .55))
            rami.append((gom, p1, rag * .3))
            for _ in range([13, 14, 9][v]):
                d = norm((r.uniform(-1, 1), r.uniform(-.55, .9), r.uniform(-1, 1)))
                c = add(p1, (d[0] * h * .22, d[1] * h * .17, d[2] * h * .22))
                ciuffi.append((c, h * .095 * r.uniform(.8, 1.2), dirz(math.atan2(d[2], d[0]))))
        for k in range([3, 6, 1][v]):
            secchi.append((forca, add(forca, mul(dirz(r.uniform(0, 6.3), r.uniform(.1, .8)), r.uniform(1.0, 2.2))), .08))
    return dict(tr=tr, rag=rag, rami=rami, ciuffi=ciuffi, secchi=secchi, r=r)


FOGLIE = {'pino': (AGHI, ['#4f6b45', '#5d7748', '#43603f']), 'abete': (ABETE, ['#3d5c43', '#355039', '#48684a']),
          'faggio': (FAGGIO, ['#6d8a3c', '#7d9540', '#5c7c36']), 'quercia': (QUERCIA, ['#62763a', '#75823c', '#566a34'])}
SCORZA = {'pino': '#9a8476', 'abete': '#7c6a5e', 'faggio': '#aeaaa0', 'quercia': '#877566'}


def albero(specie, v, lod):
    s = scheletro(specie, v)
    r = random.Random(900 + v)
    m = M()
    tile, tinte = FOGLIE[specie]
    scorza = rgb(SCORZA[specie])
    tr, rag = s['tr'], s['rag']
    if lod:
        tr = [tr[0], tr[len(tr) // 2], tr[-1]]
    n = len(tr) - 1
    punta = rag * (.12 if specie in ('pino', 'abete') else .5)
    raggi = [rag * (1.45 if k == 0 else 1) + (punta - rag) * k / n for k in range(n + 1)]
    m.tubo(tr, raggi, 5 if lod else 9, scorza, vento=(0, .12))
    if not lod:
        for k in range(5):   # contrafforti delle radici
            a = k * 1.2566 + v
            m.tubo([(0, .45, 0), mul(dirz(a), rag * 2.3)], [rag * .5, .03], 4, scorza)
        for p0, p1, rr in s['rami']:
            m.tubo([p0, add(lerp(p0, p1, .5), (0, -.12, 0)), p1], [rr, rr * .65, rr * .2], 4, scorza, vento=(.05, .3))
        for p0, p1, rr in s['secchi']:
            m.tubo([p0, lerp(p0, p1, .6), add(p1, (0, r.uniform(-.25, .1), 0))], [rr, rr * .6, rr * .15], 3, rgb('#a59a8c'))
    else:
        for p0, p1, rr in s['rami'][::3]:
            m.tubo([p0, p1], [rr, rr * .3], 3, scorza, vento=(.05, .3))
    centro = (tr[-1][0] * .5, sum(c[0][1] for c in s['ciuffi']) / len(s['ciuffi']), tr[-1][2] * .5)
    for k, (c, rc, d) in enumerate(s['ciuffi']):
        if lod and k % 2:
            continue
        col = rgb(r.choice(tinte), r.uniform(.9, 1.12) * (1.08 if c[1] > centro[1] else .85))
        nn = norm(add(sub(c, centro), (0, rc * 2.0, 0)))   # normali "a sfera": chioma morbida, non a coriandoli
        lato = norm(cross(d, (0, 1, 0)))
        grande = 1.45 if lod else 1.0
        if specie == 'abete':   # palchi piatti e spioventi
            av = mul(d, rc * grande)
            m.carta(add(c, (0, .05, 0)), mul(lato, rc * .72 * grande), av, tile, col, nn, .5)
            if not lod:
                m.carta(add(c, (0, -.12, 0)), mul(norm(add(lato, (0, .6, 0))), rc * .45), mul(av, .9), tile, col, nn, .55)
                m.carta(add(c, (0, -.12, 0)), mul(norm(add(lato, (0, -.6, 0))), rc * .45), mul(av, .9), tile, col, nn, .55)
            else:
                m.carta(c, mul(d, rc * grande), (0, rc * .42, 0), tile, col, nn, .5)
            continue
        rr = rc * grande
        giro = r.uniform(0, 3.14)
        a, b = dirz(giro), dirz(giro + 1.5708)
        piatto = .62 if specie == 'pino' else .95
        m.carta(c, mul(a, rr), mul(norm((b[0] * .25, 1, b[2] * .25)), rr * piatto), tile, col, nn, .6)
        m.carta(add(c, (0, rr * .08, 0)), mul(norm((a[0], r.uniform(-.3, .3), a[2])), rr), mul(norm((b[0], r.uniform(-.3, .3), b[2])), rr), tile, col, nn, .7)
        if not lod:
            m.carta(c, mul(b, rr), mul(norm((a[0] * .25, 1, a[2] * .25)), rr * piatto), tile, col, nn, .6)
            off = (r.uniform(-.5, .5) * rc, r.uniform(-.3, .4) * rc, r.uniform(-.5, .5) * rc)
            m.carta(add(c, off), mul(dirz(giro + .8, r.uniform(-.5, .5)), rr * .6), mul(dirz(giro + 2.4, r.uniform(-.5, .9)), rr * .6), tile, col, nn, .8)
    return m


def muschio(m, p, asse, raggio, r, n):
    lato = norm(cross(asse, (0, 1, 0)))
    for _ in range(n):
        c = add(add(p, mul(asse, r.uniform(-1.2, 1.2))), (0, raggio * .99, 0))
        m.carta(c, mul(asse, r.uniform(.1, .28)), mul(lato, raggio * .7), ROCCIA, rgb('#7d9a3a', r.uniform(.8, 1.1)), (0, 1, 0), 0)


def legname(nome, v, lod):
    """Tronchi caduti, ceppi, fusto secco in piedi."""
    r = random.Random(40 + v)
    m = M()
    lati = 5 if lod else 10
    if nome == 'caduto':
        rag, l = [.26, .4][v], [2.6, 3.6][v]
        pts = [(-l, rag * .7, 0), (-l * .3, rag * .85, r.uniform(-.15, .15)), (l * .4, rag * .8, r.uniform(-.2, .2)), (l, rag * .55, .1)]
        m.tubo(pts, [rag, rag * .93, rag * .82, rag * .7], lati, rgb(['#837062', '#8d8a7c'][v]), tappo=True)
        if not lod:
            for _ in range(5):
                p0 = lungo_x(pts, r.uniform(-l * .8, l * .8))
                m.tubo([p0, add(p0, (r.uniform(-.4, .4), r.uniform(.25, .8), r.uniform(-.6, .6)))], [.07, .015], 4, rgb('#8a7d70'))
            muschio(m, (0, rag * .82, 0), (1, 0, 0), rag, r, 12)
    elif nome == 'ceppo':
        rag, h = [.3, .46][v], [.55, .4][v]
        m.tubo([(0, -.2, 0), (0, h * .35, 0), (0, h, 0)], [rag * 1.35, rag * 1.02, rag * .95], lati, rgb('#8a7565'), tappo=True)
        if not lod:
            for k in range(6):
                m.tubo([(0, h * .4, 0), mul(dirz(k * 1.05 + v), rag * 2.4)], [rag * .42, .03], 4, rgb('#8a7565'))
            for k in range(3):
                c = add(mul(dirz(k * 2.1), rag * .7), (0, h + .012, 0))
                m.carta(c, (.13, 0, 0), (0, 0, .11), ROCCIA, rgb('#7d9a3a'), (0, 1, 0), 0)
    else:   # secco: fusto morto spezzato
        m.tubo([(0, -.25, 0), (.1, 2.5, 0), (.05, 5.0, .15), (.3, 6.8, .2)], [.3, .22, .16, .07], lati, rgb('#a39a8e'), vento=(0, .08))
        for k in range(3 if lod else 8):
            y = r.uniform(1.8, 6.0)
            p0 = (.08, y, .08)
            p1 = add(p0, mul(dirz(r.uniform(0, 6.3), r.uniform(-.1, .6)), r.uniform(.6, 1.6)))
            m.tubo([p0, p1], [.06, .012], 3, rgb('#a39a8e'), vento=(0, .15))
    return m


def lungo_x(pts, x):
    for a, b in zip(pts, pts[1:]):
        if x <= b[0]:
            return lerp(a, b, (x - a[0]) / (b[0] - a[0]))
    return pts[-1]


# ---------------------------------------------------------------- sottobosco

def felce(v, lod):
    r = random.Random(11 + v)
    m = M()
    n, lung, alza = [(13, 1.0, .55), (10, .85, .95), (11, .7, .3)][v]
    tinte = [['#5f8f35', '#6e9c3a', '#4f7f30'], ['#77a83e', '#86b044', '#6a9a38'], ['#8a8a3a', '#a0803a', '#687f30']][v]
    seg = 2 if lod else 6
    for k in range(n if not lod else 6):
        a = k * 2.39996 + r.uniform(-.2, .2)
        d = dirz(a)
        lato = cross((0, 1, 0), d)
        giov = k % 3 == 0   # le fronde centrali stanno piu' dritte
        l = lung * r.uniform(.75, 1.15) * (.8 if giov else 1)
        al = alza * (1.5 if giov else 1) * r.uniform(.85, 1.15)
        pts, larg = [], []
        for j in range(seg + 1):
            t = j / seg
            pts.append(add(mul(d, l * t * (1 - .12 * t)), (0, al * l * (1.9 * t - 1.35 * t * t), 0)))
            larg.append(l * .2 * (1 if lod else 1.0))
        col = rgb(r.choice(tinte), r.uniform(.9, 1.1))
        m.striscia(pts, larg, lato, FELCE, col, piega=0 if lod else .35, vento=(0, .75))
    if v == 1 and not lod:   # pastorali: le fronde nuove arrotolate
        for k in range(4):
            a = k * 1.7
            pts = [(0, 0, 0), add(mul(dirz(a), .04), (0, .3, 0)), add(mul(dirz(a), .1), (0, .42, 0)), add(mul(dirz(a), .16), (0, .38, 0)), add(mul(dirz(a), .12), (0, .33, 0))]
            m.tubo(pts, [.012, .01, .009, .012, .006], 3, rgb('#8fae4a'), BIANCO, vento=(0, .3))
    return m


def erba(v, lod):
    r = random.Random(23 + v)
    m = M()
    n, h = [(14, .48), (10, .75)][v]
    tinte = [['#7d9a45', '#8ca650', '#6d8a3c'], ['#a0a055', '#8f9a4a', '#b3a866']][v]
    if lod:
        for k in range(3):
            a = dirz(k * 1.047)
            m.carta((0, h * .45, 0), mul(a, .34), (0, h * .5, 0), ERBA, rgb(tinte[k]), (0, 1, 0), .45)
        return m
    for k in range(n):
        a = k * 2.39996
        d = dirz(a)
        base = mul(d, .06 + .2 * r.random())
        base = (base[0], -.02, base[2])
        hh = h * r.uniform(.7, 1.15)
        pts = [base, add(base, add(mul(d, hh * .14), (0, hh * .62, 0))), add(base, add(mul(d, hh * .46), (0, hh * .92, 0)))]
        m.striscia(pts, [.11, .12, .1], cross((0, 1, 0), d), ERBA, rgb(r.choice(tinte), r.uniform(.9, 1.1)), vento=(0, .8), normale=norm((d[0] * .4, 1, d[2] * .4)))
    return m


def foglie_sparse(m, r, centro, raggi, n, tile, tinte, lato, vento):
    for _ in range(n):
        d = norm((r.uniform(-1, 1), r.uniform(-.4, 1), r.uniform(-1, 1)))
        k = r.uniform(.45, 1)
        c = add(centro, (d[0] * raggi[0] * k, d[1] * raggi[1] * k, d[2] * raggi[2] * k))
        g = r.uniform(0, 6.3)
        s = lato * r.uniform(.75, 1.2)
        col = rgb(r.choice(tinte), .85 + .3 * max(0, d[1]))
        m.carta(c, mul(dirz(g, r.uniform(-.5, .5)), s), mul(dirz(g + 1.57, r.uniform(-.2, .9)), s), tile, col, norm(add(d, (0, 1, 0))), vento)


def rovo(v, lod):
    r = random.Random(31 + v)
    m = M()
    for k in range(3 if lod else 7):
        d = dirz(k * 2.39996 + v)
        l, h = r.uniform(.7, 1.3), r.uniform(.4, .85)
        pts = [(0, 0, 0), add(mul(d, l * .45), (0, h, 0)), add(mul(d, l), (0, h * .55, 0)), add(mul(d, l * 1.25), (0, .06, 0))]
        if not lod:
            m.tubo(pts, [.022, .018, .012, .006], 3, rgb('#7a5548'), vento=(0, .35))
            for p in (pts[1], pts[2], lerp(pts[1], pts[2], .5), lerp(pts[2], pts[3], .5), lerp(pts[0], pts[1], .7)):
                foglie_sparse(m, r, p, (.18, .12, .18), 2, ROVO, ['#55703a', '#61783c', '#6e5f38'], .17, .5)
    foglie_sparse(m, r, (0, .28, 0), (.55, .3, .55), 8 if lod else 14, ROVO, ['#4c6634', '#5a703a'], .34 if lod else .24, .35)
    return m


def cespuglio(v, lod):
    r = random.Random(41 + v)
    m = M()
    tinte = [['#557a34', '#63863a', '#4a6c30'], ['#76883a', '#8a8c3e', '#68782f']][v]
    h = [.75, 1.15][v]
    if not lod:
        for k in range(6):
            m.tubo([(0, -.05, 0), add(mul(dirz(k * 1.05), h * .4), (0, h * r.uniform(.6, 1.0), 0))], [.035, .008], 3, rgb('#80705f'), vento=(0, .3))
    foglie_sparse(m, r, (0, h * .65, 0), (h * .7, h * .55, h * .7), 9 if lod else 60, FAGGIO if v == 0 else QUERCIA, tinte, h * (.42 if lod else .2), .45)
    return m


def sasso(v, lod):
    r = random.Random(53 + v)
    m = M()
    for (cx, cz, rx, ry, rz) in [[(0, 0, .42, .28, .36), (.4, .22, .2, .15, .2)], [(0, 0, .7, .4, .55), (-.6, .3, .26, .2, .24), (.45, -.45, .2, .12, .18)]][v]:
        seg, an = (5, 3) if lod else (9, 6)
        griglia = []
        rumore = {}
        for j in range(an + 1):
            fi = -.5 + j / an * (math.pi / 2 + .5)
            riga = []
            for i in range(seg + 1):
                te = i % seg * 2 * math.pi / seg
                k = rumore.setdefault((i % seg, j if j < an else -1), 1 + r.uniform(-.22, .22))
                d = (math.cos(fi) * math.cos(te), math.sin(fi), math.cos(fi) * math.sin(te))
                p = (cx + d[0] * rx * k, d[1] * ry * k + ry * .25, cz + d[2] * rz * k)
                sopra = d[1] + r.uniform(-.2, .2)
                col = rgb('#6f8c36') if sopra > .55 else rgb('#8b8a80', r.uniform(.85, 1.05))
                riga.append(m.vert(p, d, ROCCIA, i / seg, j / an, col))
            griglia.append(riga)
        for a, b in zip(griglia, griglia[1:]):
            for i in range(seg):
                m.quad(a[i], a[i + 1], b[i + 1], b[i])
    return m


def funghi():
    r = random.Random(61)
    m = M()
    for k in range(6):
        d = dirz(k * 2.39996)
        base = mul(d, .05 + .03 * k)
        h = r.uniform(.07, .15)
        cap = rgb(r.choice(['#a5683a', '#c08a50', '#8f5530']))
        testa = add(base, (r.uniform(-.02, .02), h, r.uniform(-.02, .02)))
        m.tubo([base, testa], [.018, .014], 5, rgb('#e8dcc0'), BIANCO)
        m.tubo([add(testa, (0, -.006, 0)), add(testa, (0, .012, 0)), add(testa, (0, .042, 0))], [h * .55, h * .5, .004], 9, cap, BIANCO)
    return m


def lettiera(v):
    r = random.Random(71 + v)
    m = M()
    for k in range(4):
        c = (r.uniform(-.55, .55), .025 + .008 * k, r.uniform(-.55, .55))
        g = r.uniform(0, 6.3)
        s = r.uniform(.45, .75)
        m.carta(c, mul(dirz(g), s), mul(dirz(g + 1.5708), s), LETTIERA, rgb([['#8c6a40', '#9a7646', '#7a5c38', '#84683c'], ['#6e5a3a', '#8a7440', '#5e5034', '#786438']][v][k]), (0, 1, 0), 0)
    for k in range(5):
        p = (r.uniform(-.7, .7), .03, r.uniform(-.7, .7))
        m.tubo([p, add(p, mul(dirz(r.uniform(0, 6.3), r.uniform(-.02, .12)), r.uniform(.2, .6)))], [.012, .006], 3, rgb('#8d7b68'))
    return m


def modelli():
    out = {}
    for sp, n in VARIANTI.items():
        for v in range(n):
            for lod in (0, 1):
                out['{}{}_{}'.format(sp, v, lod)] = albero(sp, v, lod)
    for nome, n in (('caduto', 2), ('ceppo', 2), ('secco', 1)):
        for v in range(n):
            for lod in (0, 1):
                out['{}{}_{}'.format(nome, v, lod)] = legname(nome, v, lod)
    for nome, fn, n in (('felce', felce, 3), ('erba', erba, 2), ('rovo', rovo, 2), ('cespuglio', cespuglio, 2), ('sasso', sasso, 2)):
        for v in range(n):
            for lod in (0, 1):
                out['{}{}_{}'.format(nome, v, lod)] = fn(v, lod)
    out['funghi0_0'] = funghi()
    for v in range(2):
        out['lettiera{}_0'.format(v)] = lettiera(v)
    return out


# ---------------------------------------------------------------- atlante e sagome

def atlante():
    """Tessere chiare (la tinta la da' il colore dei vertici) disegnate a 2x e ridotte."""
    from PIL import Image, ImageDraw
    r = random.Random(1990)
    S = 512
    tessere = {}

    def nuova(fondo=(0, 0, 0, 0)):
        im = Image.new('RGBA', (S, S), fondo)
        return im, ImageDraw.Draw(im)

    def g(a, b=255, a_=255):
        v = r.randint(a, b)
        return (v, v, int(v * .94), a_)

    def foglia(d, cx, cy, ang, l, w, col, lobi=0):
        ca, sa = math.cos(ang), math.sin(ang)
        pts = []
        for k in range(24):
            t = k / 24 * 2 * math.pi
            u = math.cos(t)
            x = u * l / 2
            y = math.sin(t) * w / 2 * (1 - .35 * u * u if u > 0 else 1) * (1 + lobi * math.cos(t * 7))
            pts.append((cx + x * ca - y * sa, cy + x * sa + y * ca))
        d.polygon(pts, fill=col)
        d.line([(cx - ca * l / 2, cy - sa * l / 2), (cx + ca * l / 2, cy + sa * l / 2)], fill=tuple(int(c * .7) for c in col[:3]) + (255,), width=3)

    im, d = nuova()   # aghi del pino: pennacchi radiali
    for _ in range(46):
        a, q = r.uniform(0, 6.3), r.random() ** .5 * 170
        cx, cy = S / 2 + math.cos(a) * q, S / 2 + math.sin(a) * q
        base = r.randint(150, 250)
        for _ in range(34):
            b, l = r.uniform(0, 6.3), r.uniform(45, 85)
            c = max(0, min(255, base + r.randint(-35, 30)))
            d.line([(cx, cy), (cx + math.cos(b) * l, cy + math.sin(b) * l)], fill=(c, c, int(c * .92), 255), width=4)
    tessere[AGHI] = im

    im, d = nuova()   # palco d'abete: asse (lungo v) con rametti pettinati
    d.line([(S / 2, S - 8), (S / 2, 20)], fill=(170, 140, 110, 255), width=11)
    for k in range(17):
        y = S - 40 - k * 27
        for s in (-1, 1):
            l = (S * .47) * (1 - k / 20) * r.uniform(.8, 1.05)
            x1, y1 = S / 2 + s * l, y - l * .38
            d.line([(S / 2, y), (x1, y1)], fill=(180, 160, 120, 255), width=5)
            for j in range(int(l / 7)):
                t = j / max(1, int(l / 7))
                px, py = S / 2 + (x1 - S / 2) * t, y + (y1 - y) * t
                for q in (-1, 1):
                    d.line([(px, py), (px + s * 15, py + q * 21 - 6)], fill=g(165), width=5)
    tessere[ABETE] = im

    for tile, lun, lar, lobi, n in ((FAGGIO, 92, 56, 0, 75), (QUERCIA, 108, 68, .16, 58)):
        im, d = nuova()
        for _ in range(5):
            d.line([(S / 2, S / 2), (S / 2 + r.uniform(-190, 190), S / 2 + r.uniform(-190, 190))], fill=(150, 125, 100, 255), width=6)
        for k in range(n):
            a, q = r.uniform(0, 6.3), r.random() ** .55 * 195
            foglia(d, S / 2 + math.cos(a) * q, S / 2 + math.sin(a) * q, a + r.uniform(-1, 1), lun * r.uniform(.8, 1.1), lar * r.uniform(.8, 1.1), g(int(150 + 80 * k / n)), lobi)
        tessere[tile] = im

    im, d = nuova()   # fronda di felce: rachide e pinne seghettate
    for k in range(19):
        t = k / 19
        y = S - 30 - t * (S - 60)
        l = S * .47 * math.sin(math.pi * (.16 + .84 * t)) ** .8
        for s in (-1, 1):
            x1, y1 = S / 2 + s * l, y - l * .22 - 6
            nx, ny = -(y1 - y), (x1 - S / 2)
            q = math.hypot(nx, ny) or 1
            nx, ny = nx / q, ny / q
            su, giu = [(S / 2, y)], []
            for j in range(1, 9):
                tt = j / 9
                px, py = S / 2 + (x1 - S / 2) * tt, y + (y1 - y) * tt
                w = 15 * (1 - tt) + 3 + (3 if j % 2 else -2)
                su.append((px + nx * w, py + ny * w))
                giu.append((px - nx * w, py - ny * w))
            d.polygon(su + [(x1, y1)] + giu[::-1], fill=g(175, 245))
            d.line([(S / 2, y), (x1, y1)], fill=(150, 160, 120, 255), width=3)
    d.line([(S / 2, S), (S / 2, 24)], fill=(160, 140, 100, 255), width=9)
    tessere[FELCE] = im

    im, d = nuova()   # ciuffo di fili d'erba, base in basso
    for k in range(17):
        x0 = S / 2 + r.uniform(-90, 90)
        x1, h, w = r.uniform(25, S - 25), r.uniform(.55, .98) * S, r.uniform(13, 24)
        mx = (x0 + x1) / 2 + r.uniform(-30, 30) - (x1 - x0) * .2
        sx, dx = [], []
        for j in range(9):
            t = j / 8
            x = (1 - t) ** 2 * x0 + 2 * t * (1 - t) * mx + t * t * x1
            y = S - h * (1.35 * t - .35 * t * t)
            ww = w * (1 - t) ** .6 / 2
            sx.append((x - ww, y))
            dx.append((x + ww, y))
        d.polygon(sx + dx[::-1], fill=g(150))
    tessere[ERBA] = im

    im, d = nuova()   # rovo: foglie seghettate in gruppi di tre su tralci
    for _ in range(9):
        x, y = r.uniform(110, S - 110), r.uniform(110, S - 110)
        d.line([(S / 2, S / 2), (x, y)], fill=(160, 115, 100, 255), width=7)
        a0 = math.atan2(y - S / 2, x - S / 2)
        for a in (a0 - 1.2, a0, a0 + 1.2):
            foglia(d, x + math.cos(a) * 40, y + math.sin(a) * 40, a, 92, 60, g(160), .09)
    tessere[ROVO] = im

    im, d = nuova((200, 196, 186, 255))   # corteccia: scaglie verticali
    for _ in range(520):
        x, y, l = r.uniform(0, S), r.uniform(-40, S), r.uniform(30, 120)
        w = r.uniform(4, 15)
        d.line([(x, y), (x + r.uniform(-9, 9), y + l)], fill=g(105, 255), width=int(w))
    tessere[CORTECCIA] = im

    im, d = nuova((225, 222, 210, 255))   # anelli del legno
    for k in range(17, 0, -1):
        q = k * 15
        d.ellipse([S / 2 - q, S / 2 - q * .97, S / 2 + q * .98, S / 2 + q], outline=g(130, 185), width=4, fill=g(215, 245) if k % 2 else g(195, 225))
    for _ in range(9):
        a = r.uniform(0, 6.3)
        d.line([(S / 2, S / 2), (S / 2 + math.cos(a) * 250, S / 2 + math.sin(a) * 250)], fill=(130, 110, 80, 255), width=3)
    tessere[ANELLI] = im

    im, d = nuova((205, 205, 198, 255))   # roccia / muschio: grana
    for _ in range(4200):
        x, y, q = r.uniform(0, S), r.uniform(0, S), r.uniform(2, 11)
        d.ellipse([x - q, y - q, x + q, y + q], fill=g(140, 255))
    tessere[ROCCIA] = im

    im, d = nuova()   # lettiera: foglie morte sparse, piu' rade ai bordi
    for _ in range(150):
        a, q = r.uniform(0, 6.3), r.random() ** .6 * 215
        foglia(d, S / 2 + math.cos(a) * q, S / 2 + math.sin(a) * q, r.uniform(0, 6.3), r.uniform(38, 72), r.uniform(20, 40), g(140))
    tessere[LETTIERA] = im
    tessere[BIANCO] = nuova((245, 245, 240, 255))[0]

    A = Image.new('RGBA', (1024, 1024), (160, 160, 140, 0))
    for t, im in tessere.items():
        im = im.resize((256, 256), Image.LANCZOS)
        # il colore sotto i pixel trasparenti resta chiaro: niente bordi neri nei mip
        fondo = Image.new('RGBA', (256, 256), (185, 185, 165, 0))
        fondo.paste(im, (0, 0), im.split()[3].point(lambda a: 255 if a > 20 else 0))
        A.paste(fondo, (t % 4 * 256, t // 4 * 256))
    return A


def sagoma(m, A):
    """Rasterizza il LOD0 di lato (ortografico, z-buffer) nella tessera impostor. Restituisce (immagine, semilarghezza, altezza)."""
    from PIL import Image
    tex = A.load()
    mezzo = max(math.hypot(p[0], p[2]) for p, _, _, _ in m.v) * .92
    alto = max(p[1] for p, _, _, _ in m.v)
    S = 384
    img = Image.new('RGBA', (S, S))
    px = img.load()
    zb = [-1e9] * (S * S)
    P = [(((p[0] / mezzo) * .5 + .5) * (S - 1), (1 - max(0, p[1]) / alto) * (S - 1), p[2]) for p, _, _, _ in m.v]
    L = norm((.3, .8, .5))
    for k in range(m.tri):
        ids = m.i[3 * k:3 * k + 3]
        a, b, c = (P[i] for i in ids)
        den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
        if abs(den) < 1e-6:
            continue
        (_, n, ua, ca), (_, _, ub, cb), (_, _, uc, cc) = (m.v[i] for i in ids)
        luce = (.72 + .34 * max(0, n[0] * L[0] + n[1] * L[1] + n[2] * L[2])) / 255
        col = [(ca[j] + cb[j] + cc[j]) / 3 * luce for j in range(3)]
        for y in range(max(0, int(min(a[1], b[1], c[1]))), min(S, int(max(a[1], b[1], c[1])) + 2)):
            for x in range(max(0, int(min(a[0], b[0], c[0]))), min(S, int(max(a[0], b[0], c[0])) + 2)):
                w0 = ((b[1] - c[1]) * (x - c[0]) + (c[0] - b[0]) * (y - c[1])) / den
                w1 = ((c[1] - a[1]) * (x - c[0]) + (a[0] - c[0]) * (y - c[1])) / den
                w2 = 1 - w0 - w1
                if w0 < -.001 or w1 < -.001 or w2 < -.001:
                    continue
                z = w0 * a[2] + w1 * b[2] + w2 * c[2]
                if z <= zb[y * S + x]:
                    continue
                t = tex[min(1023, max(0, int((w0 * ua[0] + w1 * ub[0] + w2 * uc[0]) * 1023))), min(1023, max(0, int((1 - w0 * ua[1] - w1 * ub[1] - w2 * uc[1]) * 1023)))]
                if t[3] > 100:
                    zb[y * S + x] = z
                    px[x, y] = tuple(min(255, int(col[j] * t[j])) for j in range(3)) + (255,)
    pieni = [p for p in img.getdata() if p[3]]
    media = tuple(sum(p[j] for p in pieni) // len(pieni) for j in range(3)) + (0,)
    fondo = Image.new('RGBA', (S, S), media)
    fondo.paste(img, (0, 0), img)
    return fondo.resize((256, 256), Image.LANCZOS), mezzo, alto


def impostori(tutti, A):
    for sp, tile in IMP.items():
        im, mezzo, alto = sagoma(tutti[sp + '0_0'], A)
        A.paste(im, (tile % 4 * 256, tile // 4 * 256))
        m = M()
        for a in ((1, 0, 0), (0, 0, 1)):
            q = [m.vert((a[0] * mezzo * s, alto * t, a[2] * mezzo * s), (a[0] * s * .7, .8, a[2] * s * .7), tile, (s + 1) / 2, t, (255, 255, 255), .15 * t)
                 for s, t in ((-1, 0), (1, 0), (1, 1), (-1, 1))]
            m.quad(*q)
        tutti[sp + '_imp'] = m


def scrivi(tutti, percorso):
    out = [b'BSC1', struct.pack('<i', len(tutti))]
    for nome, m in tutti.items():
        assert len(m.v) < 65536 and m.i and max(m.i) < len(m.v), nome
        out.append(struct.pack('<B', len(nome)) + nome.encode())
        out.append(struct.pack('<ii', len(m.v), len(m.i)))
        out += [struct.pack('<8f4B', *p, *n, *uv, *c) for p, n, uv, c in m.v]
        out.append(struct.pack('<%dH' % len(m.i), *m.i))
    percorso.write_bytes(b''.join(out))


def main():
    USCITA.mkdir(parents=True, exist_ok=True)
    tutti = modelli()
    A = atlante()
    impostori(tutti, A)
    A.save(USCITA / 'atlante.png', optimize=True)
    scrivi(tutti, USCITA / 'modelli.bytes')
    for nome, m in tutti.items():
        print('{:14s} {:5d} tri {:5d} v'.format(nome, m.tri, len(m.v)))
    print(len(tutti), 'mesh,', (USCITA / 'modelli.bytes').stat().st_size // 1024, 'KB')


if __name__ == '__main__':
    main()
