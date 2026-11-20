#!/usr/bin/env python3
"""Laghetto di Canolo Nuova (foto 06 di paese_canolo_nuova): chiosco-bar, fontana, tettoia, scalinata, pini laricio, scritte stradali.

Uso: python3 laghetto_nuova.py  ->  design/modelli-3d/obj_v5/nuova/*.obj,.mtl,texture/  (+ copia in Assets/Resources/Models/v5/nuova, senza toccare i .meta)

Convenzioni = canolo_v5.scrivi / vegetazione_v5: 1 unita = 1 m, Y su, modello Python con FRONTE verso +z, scritto con rotazione di 180 gradi
(l'importatore OBJ di Unity specchia x: x_unity = x_python, z_unity = -z_python). Quindi in Unity il fronte guarda -z.
Pivot (a quota 0): chiosco_bar = centro della porta; fontana_tettoia, tettoia_legno = centro base; scalinata_steccato = centro del gradino piu' basso
(la salita va verso +z Unity); pini = base del tronco; piazzale_scritte = centro del blocco di testo.
Niente alpha: le chiome dei pini sono ciuffi a geometria (stelle a ombrello a due facce, materiale 'aghi'), le scritte sono quad piatti bianchi.
"""
import math
import random
import shutil
from pathlib import Path

import canolo_v5 as c5
import edifici_v5 as e5
from edifici_v4 import porta, tenda, tetto_a_falde
from genera import _orienta, cross, sub
from geo import Mod, caja, obliquo, piano, prisma, tubo, tutte_le_parti

AQUI = Path(__file__).resolve().parent
RADICE = AQUI.parent
USCITA = RADICE / 'obj_v5' / 'nuova'
UNITY = RADICE.parent.parent / 'Assets' / 'Resources' / 'Models' / 'v5' / 'nuova'
ROT = (math.pi, 1.0, 0.0, 0.0, 0.0)


def asta(p0, p1, r):
    """Trave a sezione quadrata tra due punti, senza tappi (8 triangoli): steccati, travi, inclinate comprese."""
    d = sub(p1, p0)
    ln = math.sqrt(sum(c * c for c in d))
    a = tuple(c / ln for c in d)
    u = cross(a, (0, 1, 0) if abs(a[1]) < 0.9 else (1, 0, 0))
    lu = math.sqrt(sum(c * c for c in u))
    u = tuple(c / lu * r for c in u)
    w = cross(a, u)
    lw = math.sqrt(sum(c * c for c in w))
    w = tuple(c / lw * r for c in w)
    v = []
    for p in (p0, p1):
        for su, sw in ((1, 1), (-1, 1), (-1, -1), (1, -1)):
            v.append(tuple(p[i] + su * u[i] + sw * w[i] for i in range(3)))
    t = []
    for i in range(4):
        j = (i + 1) % 4
        t += [(i, j, 4 + j), (i, 4 + j, 4 + i)]
    return v, _orienta(v, t)


# --------------------------------------------------------------------------- chiosco bar
def chiosco_bar():
    """Un piano 7,6 x 4,2 m, colmo ~3,5 m. Porta in x=0 (pivot), banco di mescita a sinistra con tenda a strisce, magazzino in legno a destra."""
    m = Mod('chiosco_bar')
    X0, X1, D, H = -4.6, 3.0, 4.2, 2.7
    CAV = 0.7                       # profondita' della cavita' del banco
    WIN = (-4.0, -1.0, 1.05, 2.15)  # x0, x1, davanzale, architrave
    muro, sporco = '#d9d4c6', '#c8c1ae'
    # volume pieno dietro il fronte
    m.add('intonaco', muro, *caja(X0, 0, -D, X1, H, -CAV))
    # fronte a pezzi attorno al vano del banco
    for (a, b, y0, y1) in ((X0, WIN[0], 0, H), (WIN[1], X1, 0, H), (WIN[0], WIN[1], 0, WIN[2]), (WIN[0], WIN[1], WIN[3], H)):
        m.add('intonaco', muro, *caja(a, y0, -CAV, b, y1, 0))
    # fondo scuro del vano, ripiani con bottiglie, banco di legno che sporge
    m.add('liscio', '#2b2622', *caja(WIN[0], WIN[2], -CAV + 0.005, WIN[1], WIN[3], -CAV + 0.03))
    rng = random.Random(1994)
    for y in (1.5, 1.9):
        m.add('legno', '#6b4a2f', *caja(WIN[0] + 0.1, y, -CAV + 0.03, WIN[1] - 0.1, y + 0.04, -CAV + 0.3))
        for i in range(9):
            x = WIN[0] + 0.3 + i * 0.3 + rng.uniform(-0.05, 0.05)
            m.add('vetro', rng.choice(['#3f6a3a', '#7a4a22', '#c9b57a', '#9a3a2a']), *prisma(x, -CAV + 0.17, y + 0.04, y + 0.04 + rng.uniform(0.22, 0.34), 0.045, 0.03, 5))
    m.add('legno', '#7a5634', *caja(WIN[0] - 0.08, WIN[2], -CAV + 0.03, WIN[1] + 0.08, WIN[2] + 0.06, 0.32))
    m.add('legno', '#5c3f25', *caja(WIN[0] - 0.08, WIN[2] - 0.12, 0.0, WIN[1] + 0.08, WIN[2], 0.32))
    # cornice del vano
    for (a, y0, b, y1) in ((WIN[0] - 0.08, WIN[2], WIN[0] + 0.02, WIN[3] + 0.08), (WIN[1] - 0.02, WIN[2], WIN[1] + 0.08, WIN[3] + 0.08), (WIN[0] - 0.08, WIN[3] - 0.02, WIN[1] + 0.08, WIN[3] + 0.08)):
        m.add('legno', '#5c3f25', *caja(a, y0, -0.02, b, y1, 0.05))
    # zoccolo sporco e colature sotto la gronda (intonaco "un po' sporco")
    m.add('cemento', '#8f8b80', *caja(X0 - 0.03, 0, -D - 0.03, X1 + 0.03, 0.4, 0.03))
    for (x, w, h) in ((-4.4, 0.35, 1.2), (-0.9, 0.3, 0.9), (0.68, 0.22, 1.4), (2.75, 0.2, 0.8)):
        m.add('intonaco', sporco, *caja(x, H - h, 0.0, x + w, H, 0.012))
    # porta (pivot = centro porta, z = 0, x = 0)
    m.ins(porta('chiosco_porta', 0.95, 2.05, '#5b3a22'), 0, 0, 0)
    # insegna spenta e sbiadita sul fronte a destra della porta
    e5.insegna5(m, 'BAR', 1.85, 1.65, 2.3, 0.0, 1.5, '#cfc6aa', '#6d5a44', '#a8645a', e=0, h=0.32, ganci=False)
    # lampada sopra la porta: staffa, vetro emissivo, cappuccio
    m.add('metallo', '#3a3d40', *caja(-0.06, 2.3, 0.0, 0.06, 2.5, 0.05))
    m.add('metallo', '#3a3d40', *asta((0, 2.4, 0.04), (0, 2.4, 0.3), 0.018))
    m.add('vetro', '#ffd98a', *prisma(0, 0.32, 2.22, 2.46, 0.1, 0.1, 8), e=1)
    m.add('metallo', '#3a3d40', *prisma(0, 0.32, 2.46, 2.54, 0.13, 0.04, 8))
    m.add('metallo', '#3a3d40', *prisma(0, 0.32, 2.2, 2.22, 0.06, 0.06, 8))
    # tetto a falde in coppi rossi, ampio sul fronte
    tetto_a_falde(m, X0 - 0.8, -D - 0.7, X1 + 0.6, 1.0, H - 0.08, H + 0.85, 'x', '#a43c2b', '#86301f')
    # tenda a strisce verde e panna sul banco
    tenda(m, WIN[0] - 0.05, WIN[1] + 0.05, 1.95, 1.0, '#3a6a4a', '#e6e2d2', 10)
    # magazzino in legno a destra, tetto a una falda
    m.add('legno', '#4a3828', *caja(X1, 0, -3.6, X1 + 1.9, 2.15, -0.5))
    m.add('legno', '#3a2c20', *caja(X1 + 0.35, 0, -0.5, X1 + 1.45, 1.9, -0.44))
    m.add('tegole', '#7a4a38', *obliquo(X1 - 0.1, 2.15, -3.7, X1 + 2.1, 2.3, -0.3, 0.0, 0.0))
    m.add('legno', '#6b4a2f', *caja(X1 + 0.5, 0.0, -0.44, X1 + 1.3, 0.04, -0.3))
    # bidone blu e cassette davanti al magazzino
    m.add('gomma', '#2f64b0', *prisma(X1 + 0.35, 0.2, 0, 0.85, 0.26, 0.26, 10))
    m.add('gomma', '#2a5aa0', *prisma(X1 + 0.35, 0.2, 0.85, 0.9, 0.28, 0.28, 10))
    m.add('legno', '#8a6a44', *caja(X1 + 0.9, 0, 0.1, X1 + 1.5, 0.35, 0.5))
    m.add('legno', '#7a5a38', *caja(X1 + 0.95, 0.35, 0.12, X1 + 1.45, 0.65, 0.46))
    return m


# --------------------------------------------------------------------------- fontana con tettoia
def fontana_tettoia():
    """Fontana a muro in pietra con vasca e tettoia a falde, 3,0 x 2,0 m, alta 2,75. Fronte (vasca) verso +z Python."""
    m = Mod('fontana_tettoia')
    p1, p2, p3 = '#8d8a82', '#9a968a', '#7a766c'
    m.add('pietra', p3, *caja(-1.45, 0, -0.95, 1.45, 0.15, 1.05))
    m.add('pietra', p1, *caja(-0.95, 0.15, -0.7, 0.95, 2.1, -0.3))                       # muro di fondo
    m.add('pietra', p2, *caja(-0.4, 0.95, -0.3, 0.4, 1.6, -0.26))                         # nicchia
    for s in (-1, 1):
        m.add('pietra', p1, *caja(min(s * 0.95, s * 1.15), 0.15, -0.7, max(s * 0.95, s * 1.15), 1.05, 0.5))   # spalle basse
        m.add('pietra', p2, *caja(min(s * 0.9, s * 1.2), 1.05, -0.75, max(s * 0.9, s * 1.2), 1.12, 0.55))
        m.add('pietra', p1, *caja(min(s * 0.8, s * 1.05), 0.15, 0.5, max(s * 0.8, s * 1.05), 2.1, 0.75))     # pilastri della tettoia
    # vasca
    m.add('pietra', p2, *caja(-0.8, 0.15, 0.3, 0.8, 0.62, 0.78))
    m.add('acqua', '#4f7f8f', *caja(-0.66, 0.6, 0.3 + 0.12, 0.66, 0.64, 0.78 - 0.12))
    m.add('pietra', p2, *caja(-0.86, 0.62, 0.26, 0.86, 0.7, 0.84))
    # bocca
    m.add('metallo', '#8a7a58', *asta((0, 1.1, -0.26), (0, 1.1, 0.0), 0.035))
    m.add('metallo', '#8a7a58', *asta((0, 1.1, 0.0), (0, 0.92, 0.0), 0.03))
    # tettoia a due falde
    tetto_a_falde(m, -1.55, -1.0, 1.55, 1.0, 2.1, 2.8, 'x', '#7d7769', '#6a655a')
    return m


# --------------------------------------------------------------------------- tettoia in legno con base in muratura
def tettoia_legno():
    """Pergola-cancello 4,4 x 2,4 m: base in muratura sui tre lati, pilastri di legno, tetto a falde in coppi, cancellata di ferro sul fronte."""
    m = Mod('tettoia_legno')
    legno, trave = '#6a4a2e', '#7a5636'
    m.add('pietra', '#8d867a', *caja(-2.2, 0, -1.2, 2.2, 0.9, -0.9))
    for s in (-1, 1):
        m.add('pietra', '#8d867a', *caja(min(s * 1.9, s * 2.2), 0, -1.2, max(s * 1.9, s * 2.2), 0.9, 1.2))
    m.add('pietra', '#a39d8e', *caja(-2.24, 0.9, -1.24, 2.24, 0.96, -0.86))
    for s in (-1, 1):
        m.add('pietra', '#a39d8e', *caja(min(s * 1.86, s * 2.24), 0.9, -1.24, max(s * 1.86, s * 2.24), 0.96, 1.24))
    for x in (-2.0, 2.0):
        for z in (-1.05, 1.05):
            m.add('legno', legno, *caja(x - 0.11, 0.96, z - 0.11, x + 0.11, 2.8, z + 0.11))
    for z in (-1.05, 1.05):
        m.add('legno', trave, *caja(-2.25, 2.7, z - 0.1, 2.25, 2.88, z + 0.1))
    for x in (-2.0, 2.0):
        m.add('legno', trave, *caja(x - 0.1, 2.7, -1.15, x + 0.1, 2.88, 1.15))
    for s in (-1, 1):   # saette sul fronte
        m.add('legno', legno, *asta((s * 2.0, 2.0, 1.05), (s * 1.35, 2.7, 1.05), 0.06))
    for i in range(7):  # travetti
        x = -2.0 + i * 0.667
        m.add('legno', legno, *caja(x - 0.05, 2.88, -1.5, x + 0.05, 2.96, 1.5))
    tetto_a_falde(m, -2.6, -1.6, 2.6, 1.6, 2.96, 3.9, 'x', '#a8452e', '#8a3624')
    # cancellata di ferro tra i pilastri anteriori
    m.add('metallo', '#25282a', *caja(-1.0, 0.1, 1.04, 1.0, 0.18, 1.08))
    m.add('metallo', '#25282a', *caja(-1.0, 1.6, 1.04, 1.0, 1.68, 1.08))
    for i in range(11):
        x = -0.95 + i * 0.19
        m.add('metallo', '#25282a', *caja(x - 0.015, 0.18, 1.04, x + 0.015, 1.6, 1.08))
    return m


# --------------------------------------------------------------------------- scalinata con steccati
def scalinata_steccato():
    """7 gradini larghi 2,4 m (alzata 0,17, pedata 0,34) + pianerottolo, steccati a croce di Sant'Andrea sui due lati.
    Salita verso -z Python (= +z Unity). Pivot: centro del primo gradino."""
    m = Mod('scalinata_steccato')
    N, ALZ, PED, W = 7, 0.17, 0.34, 2.4
    for i in range(N):
        z1, z0 = PED / 2 - i * PED, PED / 2 - (i + 1) * PED
        m.add('selciato', '#b2ada0', *caja(-W / 2, 0, z0, W / 2, (i + 1) * ALZ, z1))
        for s in (-1, 1):
            m.add('pietra', '#8a857a', *caja(min(s * W / 2, s * (W / 2 + 0.2)), 0, z0, max(s * W / 2, s * (W / 2 + 0.2)), (i + 1) * ALZ + 0.04, z1))
    zt = PED / 2 - N * PED
    m.add('terra', '#7a6648', *caja(-W / 2 - 0.2, 0, zt - 1.4, W / 2 + 0.2, N * ALZ, zt))

    def quota(z):
        return min(max((PED / 2 - z) * ALZ / PED, 0.0), N * ALZ) + 0.0

    zs = [0.9, -0.3, -1.5, -2.7, zt - 0.2, zt - 1.4]
    legno, tr = '#7a5a38', '#8a6a44'
    for s in (-1, 1):
        x = s * (W / 2 + 0.45)
        for z in zs:
            m.add('legno', legno, *caja(x - 0.06, quota(z) - 0.15, z - 0.06, x + 0.06, quota(z) + 1.05, z + 0.06))
        for za, zb in zip(zs, zs[1:]):
            ya, yb = quota(za), quota(zb)
            for dy in (0.95, 0.4):
                m.add('legno', tr, *asta((x, ya + dy, za), (x, yb + dy, zb), 0.035))
            m.add('legno', tr, *asta((x, ya + 0.4, za), (x, yb + 0.95, zb), 0.03))
            m.add('legno', tr, *asta((x, ya + 0.95, za), (x, yb + 0.4, zb), 0.03))
    return m


# --------------------------------------------------------------------------- pino laricio
FOGLIA = ['#2b4a2c', '#33552f', '#2a4429', '#3a5a30', '#2f4f2c']


def ciuffo(m, cx, cy, cz, R, droop, rise, punte, rng, tinta, tilt=0.0):
    """Ciuffo di aghi: stella a ombrello a due facce (sopra e sotto), 4*punte triangoli. Punte alternate lunghe/corte per un profilo sfrangiato."""
    ring = []
    for i in range(2 * punte):
        a = 2 * math.pi * i / (2 * punte) + rng.uniform(-0.12, 0.12)
        if i % 2 == 0:
            r, y = R * rng.uniform(0.85, 1.1), -droop * rng.uniform(0.9, 1.2)
        else:
            r, y = R * rng.uniform(0.35, 0.5), -droop * 0.35
        ring.append((r * math.cos(a), y + tilt * r * math.cos(a), r * math.sin(a)))
    v = [(0, rise, 0), (0, -droop * 0.1, 0)] + ring
    t = []
    n = len(ring)
    for i in range(n):
        a, b = 2 + i, 2 + (i + 1) % n
        for tri, up in (((0, a, b), True), ((1, a, b), False)):
            p = [v[k] for k in tri]
            ny = cross(sub(p[1], p[0]), sub(p[2], p[0]))[1]
            t.append(tri if (ny > 0) == up else (tri[0], tri[2], tri[1]))
    v = [(cx + x, cy + y, cz + z) for x, y, z in v]
    m.add('aghi', tinta, v, t)


def fusto(m, H, r0, tinta, rng, lato=6):
    """Tronco dritto con lieve ondulazione: anelli a lati condivisi (3 fasce), senza tappi."""
    anelli = [(0.0, r0, 0, 0), (0.34 * H, r0 * 0.72, rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12)),
              (0.68 * H, r0 * 0.5, rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15)), (H - 0.2, 0.05, 0, 0)]
    v, t = [], []
    for y, r, ox, oz in anelli:
        for i in range(lato):
            a = 2 * math.pi * i / lato
            v.append((ox + r * math.cos(a), y, oz + r * math.sin(a)))
    for k in range(len(anelli) - 1):
        for i in range(lato):
            j = (i + 1) % lato
            a, b, c, d = k * lato + i, k * lato + j, (k + 1) * lato + j, (k + 1) * lato + i
            for tri in ((a, b, c), (a, c, d)):
                p = [v[q] for q in tri]
                n = cross(sub(p[1], p[0]), sub(p[2], p[0]))
                cx = sum(q[0] for q in p) / 3 - sum(q[0] for q in v[k * lato:(k + 1) * lato]) / lato
                cz = sum(q[2] for q in p) / 3 - sum(q[2] for q in v[k * lato:(k + 1) * lato]) / lato
                t.append(tri if n[0] * cx + n[2] * cz >= 0 else (tri[0], tri[2], tri[1]))
    m.add('corteccia', tinta, v, t)


def pino_laricio(nome, H, seed):
    """Fusto dritto (H m), rami solo nel terzo superiore (chioma da 0.68 H a H, raggio max ~2 m: tocca i vicini a 2-3 m)."""
    rng = random.Random(seed)
    m = Mod(nome)
    fusto(m, H, 0.3 * (H / 22.0), '#5a4636', rng)
    y0 = H - 0.33 * H * 0.98   # primo palco di rami
    cima = H - 0.9
    livelli = 7
    for k in range(livelli):
        y = y0 + (cima - y0) * k / (livelli - 1) * 0.92
        f = 1.0 - k / livelli                       # 1 in basso, ~0.15 in cima
        n = 3 if k < livelli - 1 else 2
        a0 = rng.uniform(0, 6.28)
        L, R = 0.55 + 0.45 * f, 0.9 + 0.7 * f
        ciuffo(m, 0, y + 0.5, 0, R * 0.85, 0.6, 0.5, 5, rng, rng.choice(FOGLIA))     # ciuffo centrale: copre il fusto
        for i in range(n):
            a = a0 + i * 2 * math.pi / n + rng.uniform(-0.3, 0.3)
            ciuffo(m, L * math.cos(a), y + 0.25, L * math.sin(a), R, 0.9 * (0.6 + 0.4 * f), 0.5, 4, rng, rng.choice(FOGLIA), tilt=0.12)
    ciuffo(m, 0, cima + 0.1, 0, 0.8, 0.5, 1.5, 5, rng, '#3a5a30')
    return m


def pino_laricio_lod():
    """< 80 triangoli: fusto a 4 lati e tre coni a 6 lati per la chioma (cima del terzo superiore)."""
    m = Mod('pino_laricio_lod')
    H = 22.0
    m.add('corteccia', '#5a4636', *prisma(0, 0, 0, H - 1.0, 0.3, 0.06, 4))
    for i, (y0, y1, r, t) in enumerate([(14.6, 19.0, 2.1, '#2b4a2c'), (16.4, 20.8, 1.6, '#33552f'), (18.4, 22.0, 1.0, '#2f4f2c')]):
        m.add('aghi', t, *prisma(0, 0, y0, y1, r, 0, 6, i * 0.5))
    return m


# --------------------------------------------------------------------------- scritte stradali dipinte
E5_FONT = dict(e5.FONT)
E5_FONT['4'] = '00010 00110 01010 10010 11111 00010 00010'
E5_FONT['Z'] = '11111 00001 00010 00100 01000 10000 11111'
E5_FONT['G'] = '01110 10001 10000 10111 10001 10001 01111'


def riga_scritta(m, testo, cu, cv, wd, hd, tinta='#e8e6df', y=0.02):
    """Lettere dipinte come quad piatti sul suolo (u lungo +x Unity, v lungo +z Unity), centrate su (cu, cv), stirate come sull'asfalto
    (largo wd, alto hd per quadretto del font 5x7: lettere molto allungate in v come nelle foto)."""
    tot = len(testo) * 6 * wd - wd
    x = cu - tot / 2
    for ch in testo:
        if ch != ' ':
            for r, riga in enumerate(E5_FONT[ch].split()):
                c = 0
                while c < 5:
                    if riga[c] != '1':
                        c += 1
                        continue
                    c1 = c
                    while c1 + 1 < 5 and riga[c1 + 1] == '1':
                        c1 += 1
                    u0, u1 = x + c * wd, x + (c1 + 1) * wd
                    v1, v0 = cv + (3.5 - r) * hd, cv + (2.5 - r) * hd
                    # Python: a = u, b = -v (z_unity = -z_python)
                    m.add('liscio', tinta, *piano((u0, y, -v0), (u1, y, -v0), (u1, y, -v1), (u0, y, -v1), (cu, y + 1, cv)))
                    c = c1 + 1
        x += 6 * wd
    return tot


def piazzale_scritte():
    """'BERNARDINO TELESIO' e '4 NOVEMBRE' (foto 06), lettere alte 2,4 m, a y = 0.02 sull'asfalto. Leggibili dall'alto con +x a destra e +z in alto."""
    m = Mod('piazzale_scritte')
    riga_scritta(m, 'BERNARDINO TELESIO', 0, 1.9, 0.12, 0.34)
    riga_scritta(m, '4 NOVEMBRE', 0, -1.9, 0.12, 0.34)
    return m


def scritte_incrocio():
    """Legame con la bottega (foto 01, 03, 04): 'VIALE EUROPA' e 'ALESSANDRO MANZONI', stesso stile e stessa altezza delle scritte del piazzale."""
    m = Mod('scritte_incrocio')
    riga_scritta(m, 'VIALE EUROPA', 0, 1.9, 0.12, 0.34)
    riga_scritta(m, 'ALESSANDRO MANZONI', 0, -1.9, 0.12, 0.34)
    return m


# --------------------------------------------------------------------------- uscita
def main():
    pini = [pino_laricio('pino_laricio_0', 20.0, 101), pino_laricio('pino_laricio_1', 22.5, 202), pino_laricio('pino_laricio_2', 25.0, 303)]
    mods = [chiosco_bar(), fontana_tettoia(), tettoia_legno(), scalinata_steccato()] + pini + [pino_laricio_lod(), piazzale_scritte(), scritte_incrocio()]
    USCITA.mkdir(parents=True, exist_ok=True)
    for f in list(USCITA.glob('*.obj')) + list(USCITA.glob('*.mtl')):
        f.unlink()
    for m in mods:
        c5.scrivi(m.nome, USCITA, ROT)
    tex = USCITA / 'texture'
    tex.mkdir(exist_ok=True)
    usate = set()
    for f in USCITA.glob('*.mtl'):
        usate |= {r.split('/')[-1] for r in f.read_text().split() if r.startswith('texture/')}
    for t in usate:
        shutil.copy(RADICE / 'obj_v3' / 'texture' / t, tex / t)
    for m in mods:
        tri = sum(len(t) for _, _, t in tutte_le_parti(m.nome))
        # dimensioni in metri nel sistema Unity (x_unity = x_python, z_unity = -z_python), dal modello non ruotato
        pts = [p for _, v, _ in tutte_le_parti(m.nome) for p in v]
        xs, ys, zs = zip(*pts)
        print('{:18s} {:5d} tri   {:5.1f} x {:5.1f} x {:5.1f} m (x,y,z)   x [{:.1f}, {:.1f}]  z_unity [{:.1f}, {:.1f}]'.format(
            m.nome, tri, max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs), min(xs), max(xs), -max(zs), -min(zs)))
    if UNITY.parent.exists():   # i .meta li crea l'editor
        UNITY.mkdir(exist_ok=True)
        shutil.copytree(USCITA, UNITY, dirs_exist_ok=True)
    print('texture:', ', '.join(sorted(usate)))


if __name__ == '__main__':
    main()
