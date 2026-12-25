#!/usr/bin/env python3
"""Luoghi notevoli di Canolo Nuova fuori da bottega e bar: chiesa Madonna della Neve, panificio, fontanella, area picnic, prati, alberi.

Dopo la generazione: blender_rifinitura.py (pulizia, normali, controlli, copia in Assets) e blender_render.py (contact sheet); vedi i loro docstring.
Chiesa, piazzale, panificio, fontanella e picnic seguono il pendio (suolo.py) e sono gia' orientati: blender_rifinitura.py va lanciato con
--verso-originale. Chiesa e muratura in chiesa_nuova.py e muratura.py.
Uso: python3 luoghi_nuova.py  ->  design/modelli-3d/obj_v5/nuova/luoghi/{*.obj,*.mtl,luoghi.json}
                                  (texture in nuova/texture/, aggiunte solo se mancano; mtl punta a ../texture/)
                                  + copia in Assets/Resources/Models/v5/nuova/luoghi (le .meta le crea l'editor)
Dati: design/paese_canolo_nuova/paese_export (LEGGIMI.md, dati_osm/r_verde_e_luoghi.geojson, r_edifici_vicini.geojson).
Metri: origine (38.332 N, 16.159556 E), x est, z nord. Il json di posa e' in QUESTO frame (dichiarato nel file).

Convenzioni = laghetto_nuova / viale_europa_nuova: 1 unita = 1 m, Y su, modello Python con FRONTE verso +z, scritto con rotazione di 180 gradi
(importatore OBJ di Unity: x_unity = x_python, z_unity = -z_python) => in Unity il fronte guarda -z.
SAGOME VERE (chiesa, prati): nei modelli i punti sono (x_m - cx, -(z_m - cz)) in Python, quindi in Unity riescono (x_m - cx, z_m - cz): con
yaw 0 e pivot al centro (cx, cz) nel frame metrico la sagoma coincide con quella OSM (se il mondo Unity ha z = nord, come in questo frame).
Pivot a quota 0: chiesa e prati = centro (area) della sagoma; panificio = centro della porta sul fronte; fontanella, area_picnic, alberi = centro base.
"""
import json
import math
import random
import shutil
from pathlib import Path

import bottega_nuova as bn
import canolo_v5 as c5
import suolo
from chiesa_nuova import chiesa_locale
from muratura import colatura, crepa, falda_coppi, giro, poli, scatola, scritta_piatta, telaio
import edifici_v5 as e5
from edifici_v4 import comignolo, tenda
from edifici_v5 import finestra, scritta, insegna5, vaso
from geo import REG, Mod, _orienta, caja, esfera, obliquo, prisma, tetto, tubo, tutte_le_parti, conta_tri
from laghetto_nuova import asta, ciuffo, fusto
from viale_europa_nuova import falda, hexa, ringhiera

AQUI = Path(__file__).resolve().parent
RADICE = AQUI.parent
USCITA = RADICE / 'obj_v5' / 'nuova' / 'luoghi'
TEX = RADICE / 'obj_v5' / 'nuova' / 'texture'
TEX_SRC = (RADICE / 'obj_v4' / 'texture', RADICE / 'obj_v3' / 'texture')
UNITY = RADICE.parent.parent / 'Assets' / 'Resources' / 'Models' / 'v5' / 'nuova' / 'luoghi'
ROT = (math.pi, 1.0, 0.0, 0.0, 0.0)
LAT0, LON0 = 38.332, 16.159556


def metri(lon, lat):
    return ((lon - LON0) * 111320 * math.cos(math.radians(LAT0)), (lat - LAT0) * 110574)


def rng_tinta(rng, base, v=12):
    """Variazione di tinta #rrggbb di -v, 0 o +v su tutti i canali (pietre e coppi non tutti uguali)."""
    d = rng.choice((-v, 0, v))      # solo 3 varianti per base: pochi materiali, un submesh ciascuno
    c = [int(base[i:i + 2], 16) + d for i in (1, 3, 5)]
    return '#%02x%02x%02x' % tuple(min(255, max(0, x)) for x in c)


# --------------------------------------------------------------------------- primitive locali
def muro(m, mat, tinta, asse, a0, a1, y0, y1, c0, c1, buchi=()):
    """Parete piena con buchi rettangolari (ha0, ha1, hy0, hy1) in coordinate a: asse 'x' = corre lungo x (spessore z0..z1), 'z' = lungo z."""
    box = (lambda a, y, c, b, yy, d: caja(a, y, c, b, yy, d)) if asse == 'x' else (lambda a, y, c, b, yy, d: caja(c, y, a, d, yy, b))
    ys = sorted({y0, y1} | {y for b in buchi for y in (b[2], b[3]) if y0 < y < y1})
    for ya, yb in zip(ys, ys[1:]):
        iv = [(a0, a1)]
        for h0, h1, hy0, hy1 in buchi:
            if hy0 <= ya and hy1 >= yb:
                nuovo = []
                for a, b in iv:
                    if h1 <= a or h0 >= b:
                        nuovo.append((a, b))
                        continue
                    if h0 > a:
                        nuovo.append((a, h0))
                    if h1 < b:
                        nuovo.append((h1, b))
                iv = nuovo
        for a, b in iv:
            m.add(mat, tinta, *box(a, ya, c0, b, yb, c1))


def costole(m, tinta, x0, x1, za, ya, zb, yb, passo=0.4, r=0.028):
    """Coppi a rilievo: aste lungo la falda (da (za, ya) a (zb, yb), faccia alta), una ogni 'passo' in x."""
    n = max(2, int((x1 - x0) / passo))
    rng = random.Random(7)
    for i in range(n):
        x = x0 + (i + 0.5) * (x1 - x0) / n
        m.add('tegole', rng_tinta(rng, tinta, 10), *asta((x, ya + r, za), (x, yb + r, zb), r))


# --------------------------------------------------------------------------- chiesa
# sagoma vera (OSM way "Madonna della Neve", place_of_worship), 6 vertici lon/lat
CHIESA_LL = [(16.159298, 38.331739), (16.15907, 38.331907), (16.159134, 38.331961), (16.159166, 38.331937), (16.15921, 38.331957), (16.159395, 38.331821)]


def sagoma_chiesa():
    """Restituisce (centro (cx, cz) metrico del baricentro d'area, angolo r in gradi per Mod.ins, vertici nel frame locale della chiesa)."""
    V = [metri(*p) for p in CHIESA_LL]
    A = cx = cz = 0.0
    for i in range(len(V)):
        x0, z0 = V[i]
        x1, z1 = V[(i + 1) % len(V)]
        k = x0 * z1 - x1 * z0
        A += k
        cx += (x0 + x1) * k
        cz += (z0 + z1) * k
    A /= 2
    cx, cz = cx / (6 * A), cz / (6 * A)
    dx, dz = V[5][0] - V[0][0], V[5][1] - V[0][1]       # la facciata: V0 -> V5
    ln = math.hypot(dx, dz)
    c, s = dx / ln, dz / ln
    loc = []
    for x, z in V:
        xp, zp = x - cx, -(z - cz)
        loc.append((xp * c - zp * s, xp * s + zp * c))
    return (cx, cz), math.degrees(math.atan2(s, c)), loc, abs(A)


def chiesa():
    m = Mod('chiesa_madonna_della_neve')
    _, rot, loc, _ = sagoma_chiesa()
    h = suolo.dislivello(m.nome)
    c, s = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    m.ins(chiesa_locale(loc, lambda x, z: h(x * c + z * s, -x * s + z * c)), 0, 0, 0, rot=rot)
    return m


# --------------------------------------------------------------------------- piazzale della chiesa
# Piazza XXV Aprile (way highway=pedestrian, r_strade_vicine.geojson): anello E, D, C, B, A, F (lon, lat). La chiesa sta DENTRO l'anello: la sagoma del piazzale
# e' l'anello meno l'impronta della chiesa (il bordo E -> V0 -> V5 -> V4 -> F la aggira dal lato della facciata). Sul satellite (immagini canolo/piccole/01) combacia con
# il piazzale a masselli chiari; il lato D-E e' quello su Viale 4 Novembre (paracarri con catena, foto 06), gli altri tre hanno solo il cordolo.
PIAZZALE_ANELLO_LL = [(16.159435, 38.331429), (16.159863, 38.331798), (16.159767, 38.332057), (16.15938, 38.332068), (16.159239, 38.331936)]   # D, C, B, A, F
PIAZZALE_E_LL = (16.159053, 38.331701)


def sagoma_piazzale():
    """Vertici in senso orario (x est, z nord, metri): A.. dal lato nord, poi C, D, E sul viale, poi l'aggiramento della chiesa. """
    D, C, B, A, F = [metri(*p) for p in PIAZZALE_ANELLO_LL]
    E = metri(*PIAZZALE_E_LL)
    V = [metri(*p) for p in CHIESA_LL]
    return [A, B, C, D, E, V[0], V[5], V[4], F]


def _orecchie(P):
    """Triangolazione a orecchie di un poligono semplice (qualsiasi verso): lista di terne di indici."""
    area = sum(P[i][0] * P[(i + 1) % len(P)][1] - P[(i + 1) % len(P)][0] * P[i][1] for i in range(len(P)))
    idx = list(range(len(P)) if area > 0 else range(len(P) - 1, -1, -1))

    def c2(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
    out = []
    while len(idx) > 3:
        for k in range(len(idx)):
            i0, i1, i2 = idx[k - 1], idx[k], idx[(k + 1) % len(idx)]
            a, b, c = P[i0], P[i1], P[i2]
            if c2(a, b, c) <= 1e-9:
                continue
            if any(c2(a, b, P[j]) >= 0 and c2(b, c, P[j]) >= 0 and c2(c, a, P[j]) >= 0 for j in idx if j not in (i0, i1, i2)):
                continue
            out.append((i0, i1, i2))
            idx.pop(k)
            break
        else:
            raise ValueError('poligono non triangolabile')
    out.append(tuple(idx))
    return out


def _taglia(poligono, x0, z0, x1, z1):
    """Ritaglia un poligono al rettangolo (Sutherland-Hodgman)."""
    for asse, lim, verso in ((0, x0, 1), (0, x1, -1), (1, z0, 1), (1, z1, -1)):
        fuori = []
        for i, b in enumerate(poligono):
            a = poligono[i - 1]
            da, db = (a[asse] - lim) * verso, (b[asse] - lim) * verso
            if (da < 0) != (db < 0):
                t = da / (da - db)
                fuori.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
            if db >= 0:
                fuori.append(b)
        poligono = fuori
        if not poligono:
            break
    return poligono


def piazzale_chiesa():
    """Sagrato e Piazza XXV Aprile: selciato che SEGUE il terreno (+5 cm: prima il piano alla quota media finiva sotto il prato), vialetto di lastre
    davanti al portone, fascia di bordo, cordolo su A-B, B-C, C-D, D-E, muretto con varchi sui lati B-C e C-D, panchine di pietra, aiuole, erba tra le
    fughe, 15 paracarri con catena sul lato D-E. Nessun gradino oltre 15 cm. Pivot = media dei vertici della sagoma; yaw 0: i vertici sono gia' nel
    frame metrico. Il terreno viene da suolo.py (posa 'fpm' di canolo_nuova.json)."""
    pts = sagoma_piazzale()
    cx, cz = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
    P = [(x - cx, -(z - cz)) for x, z in pts]                   # frame Python
    m = Mod('piazzale_chiesa')
    H = suolo.dislivello(m.nome)
    _, mondo, _ = suolo.posa(m.nome)
    rng = random.Random(1951)

    def al_modello(X, Z):
        """Punto del mondo di gioco -> (x, z) del modello."""
        o, ax, az = mondo(0, 0), mondo(1, 0), mondo(0, 1)
        dx, dz = X - o[0], Z - o[1]
        return dx * (ax[0] - o[0]) + dz * (ax[1] - o[1]), -(dx * (az[0] - o[0]) + dz * (az[1] - o[1]))

    def su(x, z, d):
        return (x, H(x, z) + d, z)

    def stendi(poligono, mat, tinta, d, passo=2.4):
        """Poligono semplice adagiato sul terreno a quota +d, a celle di 'passo' metri."""
        for t in _orecchie(poligono):
            tri = [poligono[i] for i in t]
            xs, zs = [p[0] for p in tri], [p[1] for p in tri]
            for i in range(int(math.floor(min(xs) / passo)), int(math.ceil(max(xs) / passo))):
                for j in range(int(math.floor(min(zs) / passo)), int(math.ceil(max(zs) / passo))):
                    q = _taglia(tri, i * passo, j * passo, (i + 1) * passo, (j + 1) * passo)
                    if len(q) >= 3:
                        poli(m, mat, tinta, [su(x, z, d) for x, z in q], (0, 1, 0))

    def striscia(a, b, largo, mat, tinta, d, passo=2.0):
        ln = math.dist(a, b)
        ux, uz = (b[0] - a[0]) / ln, (b[1] - a[1]) / ln
        n = max(1, int(ln / passo))
        for k in range(n):
            t0, t1 = k * ln / n, (k + 1) * ln / n
            q = [(a[0] + ux * t - uz * w, a[1] + uz * t + ux * w) for t, w in ((t0, -largo / 2), (t1, -largo / 2), (t1, largo / 2), (t0, largo / 2))]
            poli(m, mat, tinta, [su(x, z, d) for x, z in q], (0, 1, 0))

    def cordone(a, b, largo, alto, mat, tinta, passo=2.0, sotto=0.1):
        """Muretto o cordolo da a a b che segue il terreno (conci di 'passo' metri, cima e fianchi)."""
        ln = math.dist(a, b)
        ux, uz = (b[0] - a[0]) / ln, (b[1] - a[1]) / ln
        ox, oz = -uz * largo / 2, ux * largo / 2
        n = max(1, int(ln / passo))
        for k in range(n):
            p = [(a[0] + ux * ln * t, a[1] + uz * ln * t) for t in (k / n, (k + 1) / n)]
            for sg in (-1, 1):
                q = [su(p[0][0] + ox * sg, p[0][1] + oz * sg, -sotto), su(p[1][0] + ox * sg, p[1][1] + oz * sg, -sotto),
                     su(p[1][0] + ox * sg, p[1][1] + oz * sg, alto), su(p[0][0] + ox * sg, p[0][1] + oz * sg, alto)]
                poli(m, mat, tinta, q, (ox * sg, 0, oz * sg))
            poli(m, mat, tinta, [su(p[0][0] + ox, p[0][1] + oz, alto), su(p[1][0] + ox, p[1][1] + oz, alto),
                                 su(p[1][0] - ox, p[1][1] - oz, alto), su(p[0][0] - ox, p[0][1] - oz, alto)], (0, 1, 0))
        for (x, z), s in ((a, -1), (b, 1)):
            poli(m, mat, tinta, [su(x + ox, z + oz, -sotto), su(x - ox, z - oz, -sotto), su(x - ox, z - oz, alto), su(x + ox, z + oz, alto)], (ux * s, 0, uz * s))

    stendi(P, 'selciato', '#948e81', 0.05)
    gx, gz = sum(p[0] for p in P) / len(P), sum(p[1] for p in P) / len(P)

    def dentro_di(a, b, q):
        """Vettore di modulo q perpendicolare ad a-b, verso il centro."""
        ln = math.dist(a, b)
        nx, nz = -(b[1] - a[1]) / ln, (b[0] - a[0]) / ln
        s = q if (gx - a[0]) * nx + (gz - a[1]) * nz > 0 else -q
        return nx * s, nz * s

    for i in range(4):                                           # A-B, B-C, C-D, D-E: cordolo e fascia di bordo
        a, b = P[i], P[i + 1]
        nx, nz = dentro_di(a, b, 0.11)
        cordone((a[0] + nx, a[1] + nz), (b[0] + nx, b[1] + nz), 0.22, 0.14, 'cemento', '#9d998e')
        nx, nz = dentro_di(a, b, 0.55)
        striscia((a[0] + nx, a[1] + nz), (b[0] + nx, b[1] + nz), 0.6, 'pietra', '#8f8778', 0.066 + 0.004 * i)
    # vialetto di lastre dal portone verso ponente, con i due orli; soglia del portico
    lastre = [al_modello(*p) for p in ((111.2, -29.7), (96.5, -29.7), (96.5, -32.5), (111.2, -32.5))]
    stendi(lastre, 'pietra', '#a19988', 0.078, 1.6)
    for z in (-29.6, -32.6):
        striscia(al_modello(111.2, z), al_modello(96.5, z), 0.18, 'cemento', '#b0a994', 0.086)
    for x in (108.9, 100.0, 96.6):
        striscia(al_modello(x, -29.72), al_modello(x, -32.48), 0.16, 'cemento', '#b0a994', 0.09)
    # muretto basso (45 cm, con copertina) sui lati B-C e C-D, con tre varchi per lato
    for i in (1, 2):
        a, b = P[i], P[i + 1]
        nx, nz = dentro_di(a, b, 0.5)
        ln = math.dist(a, b)
        punto = lambda t: (a[0] + (b[0] - a[0]) * t / ln + nx, a[1] + (b[1] - a[1]) * t / ln + nz)
        # conci da 1,4 m; si salta dove passano i paesani e ogni 7 m si lascia un varco
        t, inizio = 1.0, None
        while inizio is not None or t + 1.4 < ln - 1.0:
            libero = t + 1.4 < ln - 1.0 and (t - 1.0) % 10.2 < 7.0 and _lontano(punto(t + 0.7), [al_modello(*p) for p in PERCORSO_PAESANI], 1.8)
            if libero and inizio is None:
                inizio = t
            elif not libero and inizio is not None:
                cordone(punto(inizio), punto(t), 0.34, 0.42, 'pietra_muro', '#948a74', 1.4)
                cordone(punto(inizio - 0.04), punto(t + 0.04), 0.42, 0.49, 'cemento', '#aca693', 1.4, -0.42)
                inizio = None
            t += 1.4
    # panchine di pietra (seduta a 45 cm), fuori dai percorsi dei paesani
    for X, Z in ((101.0, -22.0), (101.0, -44.0), (93.0, -26.0)):
        x, z = al_modello(X, Z)
        y = H(x, z) + 0.05
        ux, uz = al_modello(X + 1, Z)[0] - x, al_modello(X + 1, Z)[1] - z
        rot = math.atan2(-uz, ux)
        c, s_ = math.cos(rot), math.sin(rot)
        for lx, a_, h0, h1, d, tinta in ((-0.68, 0.11, -0.1, 0.38, 0.19, '#8a8272'), (0.68, 0.11, -0.1, 0.38, 0.19, '#8a8272'), (0.0, 0.95, 0.38, 0.47, 0.25, '#a8a18e')):
            q = [(x + (lx + i_ * a_) * c + j * d * s_, z - (lx + i_ * a_) * s_ + j * d * c) for i_, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
            m.add('pietra_muro', tinta, *hexa([(p, y + h0, q_) for p, q_ in q] + [(p, y + h1, q_) for p, q_ in q]))
    # aiuole: cordolo di pietra (14 cm), terra, cespi secchi e qualche fiore
    for X, Z, w, d in ((107.0, -22.5, 3.0, 1.4), (107.0, -40.0, 3.0, 1.4), (90.0, -36.0, 2.0, 2.0)):
        ang = [al_modello(X + a_ * w / 2, Z + b_ * d / 2) for a_, b_ in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        for i in range(4):
            cordone(ang[i], ang[(i + 1) % 4], 0.18, 0.15 + 0.002 * (i % 2), 'cemento', '#a29c8a', 1.0)
        stendi(ang, 'terra', '#5b4632', 0.1, 1.5)
        for _ in range(int(w * d * 6)):
            x, z = al_modello(X + rng.uniform(-w / 2 + 0.2, w / 2 - 0.2), Z + rng.uniform(-d / 2 + 0.2, d / 2 - 0.2))
            y = H(x, z) + 0.09
            if rng.random() < 0.22:
                m.add('erba', '#55703a', *prisma(x, z, y, y + 0.2, 0.012, 0.008, 3))
                m.add('tessuto', rng.choice(['#8c3b34', '#c9c2a8', '#8c3b34']), *esfera(x, y + 0.22, z, 0.045, 0.035, 0.045, 5, 3))
            else:
                m.add('erba', rng.choice(['#55703a', '#6c7a40', '#7d7648']), *sasso_blob(x, y + 0.07, z, 0.11, 0.1, 0.11, rng, 5, 3, 0.35))
    # erba tra le fughe: ciuffetti piccoli, piu' fitti lungo i bordi e al fondo
    messi = 0
    xs, zs = [p[0] for p in P], [p[1] for p in P]
    while messi < 110:
        x, z = rng.uniform(min(xs), max(xs)), rng.uniform(min(zs), max(zs))
        if not _nel(P, x, z):
            continue
        messi += 1
        col = rng.choice(['#55703a', '#6c7a40', '#69683c'])
        for _ in range(2):
            dx, dz = rng.uniform(-0.09, 0.09), rng.uniform(-0.09, 0.09)
            y = H(x + dx, z + dz)
            m.add('erba', col, *prisma(x + dx, z + dz, y + 0.03, y + rng.uniform(0.08, 0.14), 0.022, 0.001, 3, rng.uniform(0, 3)))
    # paracarri sul lato D-E (viale): ogni 3 m, rientrati di 0.5 m
    a, b = P[3], P[4]
    ln = math.dist(a, b)
    ux, uz = (b[0] - a[0]) / ln, (b[1] - a[1]) / ln
    nx, nz = dentro_di(a, b, 0.5)
    n = int(ln // 3.0)
    col = []
    for k in range(n):
        t = 1.5 + k * (ln - 3.0) / max(1, n - 1)
        x, z = a[0] + ux * t + nx, a[1] + uz * t + nz
        y = H(x, z) + 0.05
        col.append((x, y, z))
        m.add('cemento', '#a9a69d', *prisma(x, z, y - 0.1, y + 0.7, 0.18, 0.17, 10))
        m.add('liscio', '#a8322c', *prisma(x, z, y + 0.38, y + 0.5, 0.185, 0.185, 10))
        m.add('cemento', '#8d8a82', *esfera(x, y + 0.7, z, 0.18, 0.08, 0.18, 8, 3))
    for (x0, y0, z0), (x1, y1, z1) in zip(col, col[1:]):
        prv = (x0, y0 + 0.55, z0)
        for s_ in (1, 2, 3):
            f = s_ / 3
            nxt = (x0 + (x1 - x0) * f, y0 + (y1 - y0) * f + 0.55 - 0.15 * math.sin(math.pi * f), z0 + (z1 - z0) * f)
            m.add('metallo', '#3a3c3e', *tubo(prv, nxt, 0.012, 0.012, 4))
            prv = nxt
    return m, (cx, cz)


# dove passano e stanno i paesani (Assets/src/Core/VillageRoutine.cs, coordinate di gioco): niente ingombri li'
PERCORSO_PAESANI = [(61.15, -8.5), (61.15, -11.65), (64, -11.7), (77, -11.7), (81, -19), (96, -32), (103, -37), (108, -33), (110.4, -31.1)]


def _lontano(p, linea, quanto):
    for (ax, az), (bx, bz) in zip(linea, linea[1:]):
        dx, dz = bx - ax, bz - az
        t = max(0.0, min(1.0, ((p[0] - ax) * dx + (p[1] - az) * dz) / (dx * dx + dz * dz)))
        if math.dist(p, (ax + t * dx, az + t * dz)) < quanto:
            return False
    return True


def _nel(P, x, z):
    d = False
    for i, (bx, bz) in enumerate(P):
        ax, az = P[i - 1]
        if (az > z) != (bz > z) and x < (bx - ax) * (z - az) / (bz - az) + ax:
            d = not d
    return d


# --------------------------------------------------------------------------- panificio
def panificio():
    """«Pane Amore e Fantasia»: forno di paese a due piani (negozio a piano terra, abitazione sopra), 6,4 x 7,0 m, colmo a 8,1 m.
    Pivot = centro della porta sul fronte, a quota 0; fronte verso +z Python (= -z Unity), corpo verso il retro (z Python da 0 a -7)."""
    posato = Mod('panificio_pane_amore_fantasia')
    H = suolo.dislivello(posato.nome)
    soglia = H(0.0, 0.3)                     # soglia: terreno davanti alla porta (il pivot e' al punto piu' basso dell'impronta)
    m = Mod('pan_corpo')
    X0, X1, D, HS, HT = -2.2, 4.2, 7.0, 3.5, 6.6
    T = 0.3
    CR, ZOC = '#e0c98f', '#8a8374'
    # porta (hole x -0.55..0.55), vetrina (x 0.95..3.75, y 0.75..2.55), finestra piccola a sinistra (x -1.7..-0.95, y 1.1..2.2)
    buchi = [(-0.55, 0.55, 0, 2.4), (0.95, 3.75, 0.75, 2.55), (-1.7, -0.95, 1.1, 2.2)]
    for xb in (-1.0, 1.0, 3.0):
        buchi.append((xb - 0.45, xb + 0.45, 4.3, 5.5))
    # 6 mm piu' stretti degli infissi: senno' i fianchi dei telai sono complanari con le spalle del muro
    muro(m, 'intonaco', CR, 'x', X0, X1, 0, HT, -T, 0, [(a + 0.006, b - 0.006, c + (0.006 if c else 0), d - 0.006) for a, b, c, d in buchi])
    muro(m, 'intonaco', CR, 'x', X0 + T, X1 - T, 0, HT, -D, -D + T)
    muro(m, 'intonaco', CR, 'z', -D + T, -T, 0, HT, X0, X0 + T)
    muro(m, 'intonaco', CR, 'z', -D + T, -T, 0, HT, X1 - T, X1)
    # pavimento e interno visibile dalla vetrina: fondo caldo luminoso e banco
    m.add('piastrelle', '#b9a98c', *caja(X0 + T, 0.0, -D + T, X1 - T, 0.05, -T))
    m.add('liscio', '#c9a96c', *caja(0.9, 0.75, -1.9, 3.8, 2.6, -1.85), e=1)           # fondo illuminato (parete del retro)
    m.add('liscio', '#c9a96c', *caja(-1.75, 1.1, -1.9, -0.9, 2.25, -1.85), e=1)
    m.add('legno', '#6a4a2e', *caja(0.95, 0.05, -1.7, 3.75, 0.75, -1.0))                # banco di vendita
    m.add('pietra', '#d9d3c4', *caja(0.9, 0.75, -1.75, 3.8, 0.8, -0.95))
    # sopra il banco: ripiani con pani, baguette e cesti
    rng = random.Random(1994)
    for y in (1.35, 1.9):
        m.add('legno', '#7a5634', *caja(1.0, y, -1.8, 3.7, y + 0.04, -1.2))
        x = 1.15
        while x < 3.55:
            k = rng.random()
            col = rng.choice(['#c58a46', '#b87636', '#d09a58', '#a8682f'])
            if k < 0.55:
                m.add('crosta', col, *esfera(x, y + 0.13, -1.5, 0.15, 0.1, 0.17, 6, 3))
                x += 0.36
            else:
                m.add('crosta', col, *tubo((x, y + 0.05, -1.7), (x + 0.04, y + 0.34, -1.4), 0.045, 0.045, 5))
                x += 0.14
    # davanzale e telaio della vetrina, montanti, cornice
    for (x0, x1, y0, y1) in ((0.95, 3.75, 0.7, 0.8), (0.95, 3.75, 2.5, 2.6), (0.88, 0.95, 0.7, 2.6), (3.75, 3.82, 0.7, 2.6), (2.33, 2.37, 0.8, 2.5)):
        m.add('legno', '#4a3426', *caja(x0, y0, -0.03, x1, y1, 0.05))
    # niente lastra: i vetri in gioco sono opachi e coprivano il pane. Restano i riflessi sugli angoli del telaio.
    for x in (0.97, 2.39):
        m.add('vetro', '#cfe0d8', *asta((x + 0.03, 2.1, -0.02), (x + 0.33, 2.46, -0.02), 0.008))
        m.add('vetro', '#cfe0d8', *asta((x + 0.03, 1.85, -0.02), (x + 0.43, 2.33, -0.02), 0.006))
    # pane in bella vista sul davanzale interno: pagnotte, filoni, un cesto
    for i in range(7):
        x = 1.14 + i * 0.39
        if i % 3 == 2:
            m.add('crosta', '#b87636', *tubo((x - 0.13, 0.86, -0.2), (x + 0.13, 0.86, -0.12), 0.055, 0.055, 7))
        else:
            m.add('crosta', ['#c58a46', '#d09a58', '#a8682f'][i % 3], *esfera(x, 0.88, -0.17, 0.15, 0.09, 0.12, 8, 4))
    m.add('legno', '#8a6438', *prisma(3.45, -0.42, 0.8, 1.02, 0.17, 0.23, 9))
    for i in range(5):
        m.add('crosta', '#c58a46', *tubo((3.4 + 0.03 * i, 0.9, -0.42), (3.3 + 0.08 * i, 1.38, -0.44), 0.035, 0.035, 6))
    m.add('pietra', '#9a9382', *caja(0.8, 0.62, -0.02, 3.9, 0.7, 0.16))
    # porta a vetri con stipiti, soglia
    m.add('legno', '#4a3426', *caja(-0.55, 0, -0.03, 0.55, 2.4, 0.06))
    m.add('vetro', '#cfe0d8', *caja(-0.42, 0.7, 0.06, 0.42, 2.25, 0.075), e=1)
    for (x0, x1) in ((-0.65, -0.55), (0.55, 0.65)):
        m.add('legno', '#3a2a1e', *caja(x0, 0, -0.04, x1, 2.5, 0.1))
    m.add('legno', '#3a2a1e', *caja(-0.65, 2.4, -0.04, 0.65, 2.5, 0.1))
    m.add('metallo', '#c9a227', *caja(0.32, 1.0, 0.075, 0.36, 1.6, 0.12))
    m.add('pietra', '#9a9484', *caja(-0.8, 0, 0.0, 0.8, 0.12, 0.55))
    # finestrella a sinistra con persiana, finestre del piano superiore con persiane verdi
    m.ins(finestra('pan_fs', 0.75, 1.1, persiane='#4b6a50', luce='#f0d9a0', e=1, lamelle=False), -1.325, 1.1, 0)
    for k, xb in enumerate((-1.0, 1.0, 3.0)):
        m.ins(finestra('pan_p%d' % k, 0.9, 1.2, persiane='#4b6a50', luce=e5.SPENTO if k != 1 else '#f0c070', e=0 if k != 1 else 1, lamelle=False, cassetta=(k == 0)), xb, 4.3, 0)
    # zoccolo in pietra e cordolo del marcapiano
    for (x0, x1) in ((X0 - 0.03, -0.65), (0.65, 0.88), (3.82, X1 + 0.03)):
        m.add('pietra', ZOC, *caja(x0, 0, -0.1, x1, 0.55, 0.03))
    m.add('pietra', ZOC, *caja(X0 - 0.03, 0, -D, X0, 0.55, -0.1))
    m.add('pietra', ZOC, *caja(X1, 0, -D, X1 + 0.03, 0.55, -0.1))
    m.add('pietra', '#a39b89', *caja(X0 - 0.05, HS + 0.05, -0.1, X1 + 0.05, HS + 0.18, 0.06))
    # insegna principale a due righe + tendone a strisce + insegna a bandiera
    z = 0.11
    # La tenda sale a 3,08 m contro il muro. Lascia libera la staffa della spiga a sinistra.
    ix0, ix1, iy0, iy1 = X0 + 1.0, X1 - 0.15, 3.24, 3.98
    m.add('legno', '#3a261c', *caja(ix0 - 0.08, iy0 - 0.08, z, ix1 + 0.08, iy1 + 0.08, z + 0.1))
    m.add('intonaco', '#efe6c8', *caja(ix0, iy0, z + 0.1, ix1, iy1, z + 0.115))
    scritta_piatta(m, 'PANE AMORE', (ix0 + ix1) / 2, 3.51, z + 0.12, 0.38, '#a8362d')
    scritta_piatta(m, 'E FANTASIA', (ix0 + ix1) / 2, 3.29, z + 0.12, 0.17, '#4a3420')
    tenda(m, 0.8, 3.95, 2.58, 1.1, '#a8362d', '#efe6d0', 12)
    # bandiera: staffa di ferro e cartello rotondo con una spiga
    m.add('metallo', '#1c1c1e', *asta((X0 + 0.5, 3.9, 0.05), (X0 + 0.5, 3.9, 0.95), 0.025))
    m.add('metallo', '#1c1c1e', *asta((X0 + 0.5, 3.9, 0.95), (X0 + 0.5, 3.35, 0.95), 0.02))
    m.add('insegna', '#efe6c8', *tubo((X0 + 0.5, 3.7, 0.9), (X0 + 0.5, 3.7, 0.96), 0.32, 0.32, 16))
    for i, (dx, dy) in enumerate(((0, -0.18), (-0.08, -0.04), (0.08, -0.04), (-0.08, 0.1), (0.08, 0.1), (0, 0.22))):
        m.add('crosta', '#c58a46', *esfera(X0 + 0.5 + dx, 3.7 + dy, 0.965, 0.045, 0.06, 0.02, 5, 3))
    # tetto a falde con colmo lungo x
    zc, yg = (0.45 - D - 0.3) / 2, HT + 0.02
    for zg, seme in ((0.45, 61), (-D - 0.3, 62)):
        falda_coppi(m, (X0 - 0.3, yg, zg), (X1 + 0.3, yg, zg), (X0 - 0.3, HT + 2.0, zc), (X1 + 0.3, HT + 2.0, zc), ['#a55a44', '#9a4a36', '#ad6650', '#8e4434'], seme=seme)
        m.add('metallo', '#5a5a58', *tubo((X0 - 0.3, yg - 0.09, zg), (X1 + 0.3, yg - 0.09, zg), 0.06, 0.06, 8))
    m.add('tegole', '#7a3a2c', *tubo((X0 - 0.32, HT + 2.05, zc), (X1 + 0.32, HT + 2.05, zc), 0.1, 0.1, 8))
    for xa, xb in ((X0, X0 + T), (X1 - T, X1)):    # frontoni pieni sotto le falde: i muri laterali arrivavano solo a HT e il tetto restava aperto
        m.add('intonaco', CR, *tetto(xa, -D, xb, 0, HT, HT + 1.75, 'x'))
    # camino del forno a legna, alto e in mattoni
    m.add('mattone', '#8a4a38', *caja(X1 - 1.6, HT - 0.4, -4.6, X1 - 0.8, HT + 3.0, -3.8))
    m.add('mattone', '#7a3f30', *caja(X1 - 1.7, HT + 3.0, -4.7, X1 - 0.7, HT + 3.15, -3.7))
    m.add('metallo', '#2a2a2a', *caja(X1 - 1.5, HT + 3.15, -4.5, X1 - 0.9, HT + 3.3, -3.9))
    # retro finito: porta del forno, finestre, grondaie con pluviali, legnaia, contatore
    FR_ = telaio((0, 0, -D), (1, 0, 0), (0, 0, -1))
    scatola(m, 'legno', '#4a3426', FR_, -0.6, 0.45, 0.0, 2.15, 0.0, 0.06)
    for k in range(5):
        scatola(m, 'legno', '#5a4430', FR_, -0.56 + 0.2 * k, -0.56 + 0.2 * k + 0.18, 0.06, 2.08, 0.06, 0.075)
    scatola(m, 'metallo', '#2a2a2a', FR_, 0.25, 0.32, 1.0, 1.1, 0.075, 0.11)
    scatola(m, 'pietra', '#a39b89', FR_, -0.75, 0.6, 2.15, 2.32, 0.0, 0.14)
    for x, y in ((2.6, 1.2), (-1.0, 4.3), (2.6, 4.3)):
        m.ins(finestra('pan_r%d%d' % (int(x * 10) + 20, int(y)), 0.8, 1.15, persiane='#3f5a45', luce=e5.SPENTO, e=0, lamelle=False), x, y, -D - 0.045, rot=180)
    scatola(m, 'metallo', '#8d8f8a', FR_, 1.0, 1.45, 1.1, 1.7, 0.0, 0.13)
    for r in range(4):
        for k in range(9 - r):
            x = 1.75 + k * 0.19 + r * 0.095
            m.add('corteccia', rng.choice(['#6a4a30', '#75563a', '#5c402a']), *tubo((x, 0.1 + r * 0.165, -D - 0.06), (x, 0.1 + r * 0.165, -D - 0.55), 0.09, 0.09, 7))
            m.add('legno', '#c8a473', *tubo((x, 0.1 + r * 0.165, -D - 0.553), (x, 0.1 + r * 0.165, -D - 0.563), 0.068, 0.068, 7))
    for x, z in ((X0 - 0.09, -0.3), (X1 + 0.09, -0.3), (X0 - 0.09, -D + 0.3), (X1 + 0.09, -D + 0.3)):
        m.add('metallo', '#5a5a58', *tubo((x, 0.25, z), (x, HT - 0.1, z), 0.045, 0.045, 7))
        for y in (1.2, 3.6, 5.8):
            m.add('metallo', '#2a2a2a', *caja(x - 0.055, y, z - 0.055, x + 0.055, y + 0.04, z + 0.055))
    # sporco sotto davanzali e marcapiano, una crepa
    FF = telaio((0, 0, 0), (1, 0, 0), (0, 0, 1))
    FL_ = telaio((X0, 0, 0), (0, 0, 1), (-1, 0, 0))
    FD_ = telaio((X1, 0, 0), (0, 0, 1), (1, 0, 0))
    for F_, u0_, u1_, v_, n_ in ((FF, -1.9, 4.0, 4.2, 9), (FR_, -1.9, 4.0, 4.2, 7), (FL_, -6.6, -0.4, HT - 0.1, 6), (FD_, -6.6, -0.4, HT - 0.1, 6),
                                (FL_, -6.6, -0.4, HS, 4), (FD_, -6.6, -0.4, HS, 4)):
        for _ in range(n_):
            colatura(m, F_, rng.uniform(u0_, u1_), v_, rng.uniform(0.3, 0.9), rng.uniform(0.07, 0.16), '#a89870', rng, 0.007)
    crepa(m, FD_, [(-4.0, 0.6), (-3.8, 1.2), (-4.1, 1.8), (-3.9, 2.5)], 0.015, '#4a4030', 0.009)
    # lavagna a cavalletto, cassa di pane e sacco di farina davanti al negozio
    for s in (-1, 1):
        m.add('legno', '#6a4a2e', *asta((4.0 + 0.45 * s * 0.0 + s * 0.28, 0.0, 1.1 + 0.2), (4.0 + s * 0.18, 0.95, 0.85), 0.025))
    m.add('legno', '#2e3a32', *caja(3.62, 0.38, 0.86, 4.38, 0.92, 0.92))
    scritta_piatta(m, 'PANE', 4.0, 0.62, 0.93, 0.12, '#efe6d0')
    m.add('legno', '#7a5634', *caja(-1.85, 0.0, 0.6, -1.05, 0.3, 1.0))
    for i in range(4):
        m.add('crosta', rng.choice(['#c58a46', '#b87636']), *esfera(-1.75 + i * 0.2, 0.36, 0.8, 0.12, 0.09, 0.16, 6, 3))
    posato.ins(m, 0, soglia, 0)
    # fondazione fino al pivot (sul lato a valle) e marciapiede di lastre che segue il terreno davanti al negozio
    for (x0_, z0_, x1_, z1_) in ((X0, -D, X1, -D + 0.05), (X0, -0.05, X1, 0), (X0, -D + 0.05, X0 + 0.05, -0.05), (X1 - 0.05, -D + 0.05, X1, -0.05)):
        posato.add('pietra', ZOC, *caja(x0_, -0.05, z0_, x1_, soglia, z1_))
    for i in range(8):
        x0_, x1_ = X0 + i * 0.8, X0 + (i + 1) * 0.8
        for z0_, z1_ in ((0.03, 0.7), (0.7, 1.45)):
            poli(posato, 'piastrelle', '#9d968a', [(x, H(x, z) + 0.04, z) for x, z in ((x0_, z0_), (x1_, z0_), (x1_, z1_), (x0_, z1_))], (0, 1, 0))
    return posato


# --------------------------------------------------------------------------- fontanella in ghisa
def fontanella():
    """Fontanella di ghisa verde su basamento ottagonale di pietra, con vasca tonda, mascherone di ottone, filo d'acqua e pozza; alta 1,45 m. Beccuccio verso +z Python."""
    m = Mod('fontanella')
    G, G2, OT = '#2b3d33', '#3a5044', '#8a7a4a'
    rng = random.Random(12)
    giro(m, 'pietra_muro', '#8d8a7e', 0, 0, [(-0.35, 0.56), (0.09, 0.56), (0.12, 0.52), (0.12, 0.42), (0.23, 0.42), (0.25, 0.39), (0.25, 0.001)], 8)
    # colonna: collare, fusto scanalato, anelli, testa con cupola e pigna
    giro(m, 'metallo', G2, 0, 0, [(0.25, 0.24), (0.29, 0.245), (0.33, 0.18), (0.38, 0.2), (0.42, 0.16)], 16)
    giro(m, 'metallo', G, 0, 0, [(0.42, 0.14), (0.86, 0.112)], 16)
    for i in range(12):
        a = 2 * math.pi * i / 12
        m.add('metallo', G2, *asta((0.142 * math.cos(a), 0.44, 0.142 * math.sin(a)), (0.114 * math.cos(a), 0.84, 0.114 * math.sin(a)), 0.012))
    giro(m, 'metallo', G2, 0, 0, [(0.86, 0.112), (0.88, 0.17), (0.91, 0.175), (0.94, 0.135), (0.96, 0.15)], 16)
    giro(m, 'metallo', G, 0, 0, [(0.96, 0.15), (1.14, 0.14)], 16)
    giro(m, 'metallo', G2, 0, 0, [(1.14, 0.14), (1.16, 0.19), (1.2, 0.185), (1.25, 0.15), (1.31, 0.09), (1.34, 0.035), (1.36, 0.05), (1.4, 0.055), (1.46, 0.001)], 16)
    # mascherone e cannella
    m.add('metallo', OT, *tubo((0, 1.05, 0.135), (0, 1.05, 0.165), 0.085, 0.07, 14))
    for x in (-0.028, 0.028):
        m.add('metallo', '#3a3120', *esfera(x, 1.077, 0.167, 0.014, 0.011, 0.008, 8, 4))
    m.add('metallo', OT, *esfera(0, 1.055, 0.172, 0.014, 0.022, 0.014, 8, 4))
    m.add('metallo', OT, *tubo((0, 1.025, 0.16), (0, 1.03, 0.29), 0.022, 0.019, 8))
    m.add('metallo', OT, *tubo((0, 1.03, 0.29), (0, 0.975, 0.33), 0.019, 0.017, 8))
    prv = (0, 0.97, 0.333)
    for k in range(1, 8):                       # filo d'acqua in caduta
        t = k / 7
        p = (0, 0.97 - 0.69 * t * t, 0.333 + 0.22 * t)
        m.add('acqua', '#9ab8bc', *tubo(prv, p, 0.011, 0.009, 6))
        prv = p
    m.add('metallo', OT, *tubo((0.135, 1.02, 0), (0.2, 1.02, 0), 0.032, 0.032, 10))
    m.add('metallo', '#3a3a3a', *tubo((0.2, 1.02, 0), (0.225, 1.02, 0), 0.027, 0.027, 10))
    # vasca tonda ai piedi, con griglia, acqua e muschio
    giro(m, 'pietra_muro', '#9a9689', 0, 0.62, [(-0.35, 0.37), (0.17, 0.37), (0.22, 0.4), (0.22, 0.29), (0.07, 0.27), (0.07, 0.001)], 14)
    giro(m, 'acqua', '#4f6f78', 0, 0.62, [(0.13, 0.278), (0.131, 0.001)], 14)
    for i in range(5):
        x = -0.18 + i * 0.09
        m.add('metallo', '#1c1c1c', *caja(x - 0.012, 0.15, 0.4, x + 0.012, 0.165, 0.84))
    for _ in range(14):
        a = rng.uniform(0, 6.28)
        m.add('erba', rng.choice(['#4a6030', '#5a6c38']), *sasso_blob(0.39 * math.cos(a), 0.215, 0.62 + 0.39 * math.sin(a), 0.05, 0.018, 0.05, rng, 5, 3, 0.4))
    # erba attorno al basamento
    for _ in range(26):
        a, r = rng.uniform(0, 6.28), rng.uniform(0.58, 0.68)
        m.add('erba', rng.choice(['#55703a', '#6c7a40']), *prisma(r * math.cos(a), r * math.sin(a), -0.05, rng.uniform(0.07, 0.16), 0.018, 0.001, 3, a))
    return m


# --------------------------------------------------------------------------- area picnic
LEGNO_P = ['#7a5634', '#6e4d2e', '#836038', '#76532f']


def tavolo_picnic():
    """Tavolo da pic-nic in legno con due panche solidali, 2,0 x 1,75 m, piano a 0,76 m. Lunghezza lungo x."""
    m = Mod('tavolo_picnic')
    rng = random.Random(33)
    for k in range(5):      # piano: 5 tavole
        z = -0.4 + k * 0.2
        m.add('legno', rng.choice(LEGNO_P), *caja(-1.0, 0.72, z, 1.0, 0.77, z + 0.18))
    for sz in (-1, 1):      # panche: 2 tavole ciascuna
        for j in range(2):
            z = sz * (0.7 + j * 0.0) + (-0.15 if sz < 0 else -0.15) + j * 0.17 * (1 if sz > 0 else -1)
            za = min(sz * 0.52, sz * 0.82) if j == 0 else min(sz * 0.52, sz * 0.82)
            z0 = (0.52 if sz > 0 else -0.82) + (0.16 if (j == 1) == (sz > 0) else 0.0)
            m.add('legno', rng.choice(LEGNO_P), *caja(-1.0, 0.44, z0, 1.0, 0.48, z0 + 0.14))
    for x in (-0.75, 0.75):  # cavalletti a A: gambe oblique e traversa
        for sz in (-1, 1):
            m.add('legno', '#6a4a2c', *asta((x, 0.0, sz * 0.78), (x, 0.72, sz * 0.18), 0.045))
        m.add('legno', '#6a4a2c', *caja(x - 0.045, 0.4, -0.84, x + 0.045, 0.44, 0.84))
        m.add('legno', '#6a4a2c', *caja(x - 0.045, 0.7, -0.22, x + 0.045, 0.72, 0.22))
        m.add('legno', '#5e4026', *asta((x, 0.46, -0.3), (x, 0.7, 0.0), 0.03))
        m.add('legno', '#5e4026', *asta((x, 0.46, 0.3), (x, 0.7, 0.0), 0.03))
    return m


def barbecue_pietra():
    """Barbecue in pietra: due blocchi laterali (piano di lavoro) e focolare centrale con griglia e cappa a camino; 2,0 x 0,8 m, alto 2,5 m. Fronte +z."""
    m = Mod('barbecue_pietra')
    rng = random.Random(51)

    def pietre(x0, x1, y0, y1, z0, z1, h=0.27):
        y = y0
        riga = 0
        while y < y1 - 1e-6:
            yy = min(y + h, y1)
            x = x0 + (0.0 if riga % 2 == 0 else 0.22)
            if riga % 2:
                m.add('pietra', rng_tinta(rng, '#8d867a'), *caja(x0, y, z0, x, yy, z1))
            while x < x1 - 1e-6:
                l = rng.uniform(0.35, 0.6)
                if x1 - (x + l) < 0.25:
                    l = x1 - x
                m.add('pietra', rng_tinta(rng, rng.choice(['#8d867a', '#7f796d', '#9a9386'])), *caja(x + 0.005, y + 0.004, z0 + rng.uniform(0, 0.02), x + l - 0.005, yy - 0.004, z1))
                x += l
            y = yy
            riga += 1

    pietre(-1.0, -0.4, 0.0, 0.9, -0.4, 0.4)
    pietre(0.4, 1.0, 0.0, 0.9, -0.4, 0.4)
    m.add('pietra', '#a39d90', *caja(-1.06, 0.9, -0.44, -0.34, 0.97, 0.44))       # piani di lavoro in lastra
    m.add('pietra', '#a39d90', *caja(0.34, 0.9, -0.44, 1.06, 0.97, 0.44))
    pietre(-0.4, 0.4, 0.0, 0.28, -0.4, 0.4)       # base del focolare
    m.add('mattone', '#5a3a30', *caja(-0.39, 0.28, -0.39, 0.39, 0.5, -0.1))            # refrattario di fondo
    m.add('liscio', '#1a1613', *caja(-0.33, 0.287, -0.37, 0.33, 0.31, 0.36))         # brace spenta
    for s in (-1, 1):
        m.add('mattone', '#5a3a30', *caja(min(s * 0.392, s * 0.34), 0.287, -0.385, max(s * 0.392, s * 0.34), 0.893, 0.385))
    m.add('pietra', '#8d867a', *caja(-0.4, 0.78, -0.4, 0.4, 0.9, 0.4))               # architrave sopra l'apertura
    for i in range(9):      # griglia di ferro a livello 0.6
        m.add('metallo', '#2a2a2a', *caja(-0.36 + i * 0.09, 0.58, -0.34, -0.34 + i * 0.09, 0.6, 0.38))
    for z in (-0.34, 0.36):
        m.add('metallo', '#2a2a2a', *caja(-0.37, 0.57, z, 0.37, 0.6, z + 0.02))
    m.add('metallo', '#2a2a2a', *asta((-0.36, 0.55, 0.34), (-0.36, 0.28, 0.34), 0.02))   # puntelli
    # cappa e canna fumaria in pietra, rastremata
    m.add('pietra', '#8d867a', *caja(-0.5, 0.905, -0.42, 0.5, 1.3, 0.4))
    for k, (y0, y1, w) in enumerate(((1.3, 1.7, 0.42), (1.7, 2.3, 0.3))):
        pietre(-w, w, y0, y1, -0.4 + (0.1 if k else 0.0), 0.36 - (0.1 if k else 0.0), h=0.3)
    m.add('pietra', '#a39d90', *caja(-0.4, 2.3, -0.32, 0.4, 2.4, 0.28))
    m.add('pietra', '#7f796d', *prisma(0, -0.02, 2.4, 2.55, 0.28, 0.2, 4, math.pi / 4))
    return m


def cestino():
    """Cestino portarifiuti a rete su palo, con sacco nero; 0,6 m di diametro, alto 1,0 m."""
    m = Mod('cestino')
    V = '#2f4a38'
    m.add('metallo', V, *prisma(0, 0, 0.0, 0.06, 0.22, 0.22, 10))
    m.add('metallo', V, *prisma(0, 0, 0.06, 0.55, 0.045, 0.045, 6))
    m.add('metallo', V, *prisma(0, 0, 0.55, 0.58, 0.2, 0.28, 12))
    for i in range(12):     # montanti della rete
        a = 2 * math.pi * i / 12
        m.add('metallo', V, *asta((0.28 * math.cos(a), 0.58, 0.28 * math.sin(a)), (0.3 * math.cos(a), 1.0, 0.3 * math.sin(a)), 0.012))
    for y, r in ((0.78, 0.29), (0.98, 0.3)):
        anello_o = 12
        for i in range(anello_o):
            a, b = 2 * math.pi * i / anello_o, 2 * math.pi * (i + 1) / anello_o
            m.add('metallo', V, *asta((r * math.cos(a), y, r * math.sin(a)), (r * math.cos(b), y, r * math.sin(b)), 0.012))
    m.add('gomma', '#16181a', *esfera(0, 0.82, 0, 0.24, 0.26, 0.24, 7, 4))
    m.add('gomma', '#16181a', *prisma(0.04, 0.02, 0.98, 1.06, 0.14, 0.07, 6))
    return m


def area_picnic():
    """«Pineta Canolo Nuovo» (tourism=picnic_site): due tavoli con panche, barbecue in pietra, cerchio di pietre per il fuoco con ceppi, legnaia,
    cestino e bacheca col tettuccio. Circa 10 x 8 m, pivot al centro, fronte +z. Ogni pezzo sta sul terreno (suolo.py): il prato e' in pendenza."""
    m = Mod('area_picnic')
    H = suolo.dislivello(m.nome)
    rng = random.Random(64)
    t = tavolo_picnic()
    for x, z, rot in ((-2.6, 0.8, 8), (2.7, 0.3, -14)):
        m.ins(t, x, H(x, z) - 0.02, z, rot=rot)
        for dx in (-0.75, 0.75):
            for dz in (-0.78, 0.78):
                c, s_ = math.cos(math.radians(rot)), math.sin(math.radians(rot))
                px, pz = x + dx * c + dz * s_, z - dx * s_ + dz * c
                m.add('pietra', '#8d867a', *sasso_blob(px, H(px, pz), pz, 0.14, 0.07, 0.14, rng, 6, 3, 0.2))
        # tovaglia di giornale, una bottiglia dimenticata
        y = H(x, z) + 0.75
        m.add('vetro', '#3c5a34', *tubo((x + 0.35, y, z), (x + 0.35, y + 0.22, z), 0.04, 0.04, 8))
        m.add('vetro', '#3c5a34', *tubo((x + 0.35, y + 0.22, z), (x + 0.35, y + 0.31, z), 0.03, 0.013, 8))
    y = H(0.3, -3.2)
    m.ins(barbecue_pietra(), 0.3, y, -3.2)
    m.add('pietra', '#7f796d', *caja(-0.72, y - 0.6, -3.62, 1.32, y, -2.78))
    m.ins(cestino(), 4.8, H(4.8, -2.2), -2.2)
    # cerchio del fuoco con cenere e tizzoni, tre ceppi per sedersi
    fx, fz = -0.2, 1.9
    for i in range(11):
        a = 2 * math.pi * i / 11
        x, z = fx + 0.55 * math.cos(a), fz + 0.55 * math.sin(a)
        m.add('pietra', rng_tinta(rng, '#8d867a'), *sasso_blob(x, H(x, z) + 0.06, z, 0.15, 0.11, 0.15, rng, 6, 4, 0.22))
    y = H(fx, fz)
    giro(m, 'terra', '#3c3834', fx, fz, [(y - 0.05, 0.47), (y + 0.035, 0.42), (y + 0.075, 0.001)], 12)
    for i in range(5):
        a = i * 1.3
        m.add('corteccia', '#2a2018', *tubo((fx + 0.28 * math.cos(a), y + 0.1, fz + 0.28 * math.sin(a)), (fx - 0.1 * math.cos(a), y + 0.13, fz - 0.1 * math.sin(a)), 0.04, 0.03, 6))
    for x, z, a in ((-1.45, 2.1, 1.45), (1.05, 2.25, -1.3), (-0.25, 3.0, 0.05)):
        ux, uz = math.cos(a) * 0.55, -math.sin(a) * 0.55
        p0, p1 = (x - ux, H(x - ux, z - uz) + 0.19, z - uz), (x + ux, H(x + ux, z + uz) + 0.19, z + uz)
        m.add('corteccia', '#6a5038', *tubo(p0, p1, 0.2, 0.19, 10))
        for p, q in ((p0, p1), (p1, p0)):
            v = tuple((p[i] - q[i]) / math.dist(p, q) for i in range(3))
            m.add('legno', '#c4a070', *tubo(tuple(p[i] + v[i] * 0.004 for i in range(3)), tuple(p[i] + v[i] * 0.012 for i in range(3)), 0.15, 0.15, 10))
    # legnaia tra due paletti
    for r in range(4):
        for k in range(7 - r // 2):
            x = -4.3 + k * 0.2 + (r % 2) * 0.1
            yy = H(x, -2.8) + 0.1 + r * 0.17
            m.add('corteccia', rng.choice(['#6a4a30', '#75563a', '#5c402a']), *tubo((x, yy, -3.05), (x, yy, -2.5), 0.095, 0.095, 8))
            m.add('legno', '#c8a473', *tubo((x, yy, -2.497), (x, yy, -2.487), 0.072, 0.072, 8))
    for x in (-4.47, -2.9):
        m.add('legno', '#4a3426', *caja(x - 0.05, H(x, -2.8) - 0.3, -2.83, x + 0.05, H(x, -2.8) + 0.85, -2.73))
    # bacheca di legno su due pali con tettuccio (leggibile da +z Python)
    y = H(0, 3.9)
    for x in (-1.2, 1.2):
        m.add('legno', '#4a3426', *caja(x - 0.07, y - 0.5, 3.72, x + 0.07, y + 2.1, 3.86))
    m.add('legno', '#3a2a1e', *caja(-1.5, y + 1.2, 3.86, 1.5, y + 1.95, 3.93))
    m.add('legno', '#d9cfa8', *caja(-1.42, y + 1.27, 3.93, 1.42, y + 1.88, 3.945))
    scritta_piatta(m, 'PINETA', 0, y + 1.6, 3.95, 0.2, '#3a2415')
    scritta_piatta(m, 'CANOLO NUOVO', 0, y + 1.36, 3.95, 0.15, '#3a2415')
    for zg, seme in ((4.12, 71), (3.46, 72)):
        falda_coppi(m, (-1.6, y + 2.08, zg), (1.6, y + 2.08, zg), (-1.6, y + 2.34, 3.79), (1.6, y + 2.34, 3.79), ['#9a4a36', '#a55a44', '#8e4434'], tratto=0.45, seme=seme, spess=0.05)
    # aghi di pino e sassi sparsi
    for _ in range(140):
        x, z = rng.uniform(-5.2, 5.4), rng.uniform(-4.2, 4.2)
        yy = H(x, z)
        if rng.random() < 0.2:
            m.add('pietra', rng_tinta(rng, '#8d867a'), *sasso_blob(x, yy + 0.02, z, 0.08, 0.05, 0.07, rng, 5, 3, 0.3))
        else:
            for _k in range(3):
                dx, dz = rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1)
                m.add('erba', rng.choice(['#55703a', '#6c7a40', '#7d7648']), *prisma(x + dx, z + dz, yy - 0.02, yy + rng.uniform(0.07, 0.17), 0.016, 0.001, 3, rng.uniform(0, 3)))
    return m


# --------------------------------------------------------------------------- prati con bordo
PRATI_LL = [  # landuse=grass, vertici lon/lat dal geojson (chiusura esclusa)
    [(16.15997, 38.332004), (16.159985, 38.331978), (16.15991, 38.331962), (16.159918, 38.332006)],
    [(16.159896, 38.33202), (16.159878, 38.331973), (16.159847, 38.331986), (16.159823, 38.332032)],
    [(16.159971, 38.332069), (16.159988, 38.332023), (16.159941, 38.332029), (16.159937, 38.332074)],
    [(16.159859, 38.332142), (16.159921, 38.332114), (16.159906, 38.332047), (16.159863, 38.332048), (16.159818, 38.332102), (16.159813, 38.332137)],
]


def prati():
    """I 4 prati (landuse=grass) con cordolo basso di pietra e tappeto d'erba leggermente bombato; arbusti sui due piu' grandi.
    Un solo modello con i 4 prati nelle loro posizioni relative; pivot = centro dei vertici. Tutti coi vertici veri, yaw 0."""
    pts = [[metri(*p) for p in poly] for poly in PRATI_LL]
    allp = [p for poly in pts for p in poly]
    cx, cz = sum(p[0] for p in allp) / len(allp), sum(p[1] for p in allp) / len(allp)
    m = Mod('prato_bordo')
    rng = random.Random(8)
    for k, poly in enumerate(pts):
        P = [(x - cx, -(z - cz)) for x, z in poly]           # frame Python
        # baricentro e ordine antiorario in Unity: il fan funziona per poligoni a stella
        gx, gz = sum(p[0] for p in P) / len(P), sum(p[1] for p in P) / len(P)
        n = len(P)
        # tappeto: fan dal baricentro (alzato di 4 cm), erba
        v = [(gx, 0.14, gz)] + [(x, 0.1, z) for x, z in P]
        m.add('erba', rng_tinta(rng, '#5a8a38', 8), v, [_su((0, 1 + i, 1 + (i + 1) % n), v) for i in range(n)])
        # cordolo: per ogni lato, un blocco di pietra largo 0.16, alto 0.18, rientrato di 8 cm verso l'interno
        for i in range(n):
            a, b = P[i], P[(i + 1) % n]
            dx, dz = b[0] - a[0], b[1] - a[1]
            ln = math.hypot(dx, dz)
            ux, uz = dx / ln, dz / ln
            nx, nz = -uz, ux
            if (gx - a[0]) * nx + (gz - a[1]) * nz < 0:
                nx, nz = -nx, -nz
            w = 0.16
            q = [(a[0], 0, a[1]), (b[0], 0, b[1]), (b[0] + nx * w, 0, b[1] + nz * w), (a[0] + nx * w, 0, a[1] + nz * w)]
            top = [(x, 0.18, z) for x, _, z in q]
            m.add('pietra', rng_tinta(rng, '#8d867a', 10), *hexa(q + top))
        if k in (0, 3):      # arbusti a macchie
            for j in range(3 if k == 3 else 2):
                a = rng.uniform(0, 6.28)
                rr = rng.uniform(0.0, 0.8)
                m.add('erba', rng_tinta(rng, '#3f6e2c', 8), *esfera(gx + rr * math.cos(a), 0.35, gz + rr * math.sin(a), 0.45, 0.32, 0.45, 6, 3))
    return m, (cx, cz)


def _su(t, v):
    """Triangolo con la normale verso +y (tappeto d'erba)."""
    a, b, c = (v[k] for k in t)
    ny = (b[2] - a[2]) * (c[0] - a[0]) - (b[0] - a[0]) * (c[2] - a[2])
    return t if ny > 0 else (t[0], t[2], t[1])


# --------------------------------------------------------------------------- alberi
def sasso_blob(cx, cy, cz, rx, ry, rz, rng, seg=7, anelli=4, k=0.14):
    v, t = esfera(cx, cy, cz, rx, ry, rz, seg, anelli)
    out = []
    for x, y, z in v:
        s = 1 + rng.uniform(-k, k)
        out.append((cx + (x - cx) * s, cy + (y - cy) * s, cz + (z - cz) * s))
    return out, t


def pino_giovane():
    """Pino laricio giovane, 8 m: fusto dritto sottile, chioma conica a palchi regolari di ciuffi d'aghi (verde piu' chiaro dei vecchi)."""
    rng = random.Random(404)
    m = Mod('pino_giovane')
    H = 8.0
    fusto(m, H, 0.16, '#6a5240', rng, 6)
    verdi = ['#3a6a35', '#40723a', '#356030', '#467a3c']
    livelli = 9
    for k in range(livelli):
        f = k / (livelli - 1)
        y = 1.6 + (H - 2.2) * f
        R = 1.5 * (1 - f) ** 0.85 + 0.35
        ciuffo(m, 0, y + 0.1, 0, R * 0.8, 0.45, 0.3, 5, rng, rng.choice(verdi))
        n = 3 if k < livelli - 2 else 2
        a0 = rng.uniform(0, 6.28)
        for i in range(n):
            a = a0 + i * 2 * math.pi / n + rng.uniform(-0.25, 0.25)
            ciuffo(m, 0.5 * R * math.cos(a), y, 0.5 * R * math.sin(a), R * 0.85, 0.6 * (1 - 0.5 * f), 0.35, 4, rng, rng.choice(verdi), tilt=0.12)
    ciuffo(m, 0, H - 0.2, 0, 0.35, 0.3, 1.0, 4, rng, '#4a8040')
    return m


def castagno():
    """Castagno maturo, 9 m: tronco robusto un po' storto con 3 rami principali, chioma ampia di masse fogliari irregolari in due tinte."""
    rng = random.Random(77)
    m = Mod('castagno')
    cor = '#5e4a38'
    # tronco ritorto a tre anelli sovrapposti, base svasata
    m.add('corteccia', cor, *prisma(0, 0, 0, 0.5, 0.55, 0.42, 7))
    for p0, p1, r0, r1 in [((0, 0.4, 0), (0.1, 1.5, 0.05), 0.42, 0.34), ((0.1, 1.5, 0.05), (-0.05, 2.6, 0.0), 0.34, 0.28)]:
        m.add('corteccia', cor, *tubo(p0, p1, r0, r1, 7))
    rami = [((-0.05, 2.5, 0), (-1.5, 4.2, 0.5), 0.2), ((-0.05, 2.5, 0), (1.5, 4.3, -0.4), 0.2), ((-0.05, 2.7, 0), (0.1, 5.2, 0.3), 0.18),
            ((-1.5, 4.2, 0.5), (-2.3, 5.2, 0.9), 0.09), ((1.5, 4.3, -0.4), (2.4, 5.4, -0.2), 0.09)]
    for p0, p1, r0 in rami:
        m.add('corteccia', cor, *tubo(p0, p1, r0, r0 * 0.5, 5))
    foglie = ['#4a7a2a', '#3f6e2c', '#56842f', '#6a8f35', '#3a6528']
    cluster = [(0, 6.2, 0, 2.2, 1.6, 2.1), (-2.2, 5.5, 0.8, 1.8, 1.3, 1.7), (2.3, 5.6, -0.6, 1.8, 1.3, 1.7), (0.3, 7.6, 0.2, 1.5, 1.1, 1.5),
               (-1.2, 4.7, -1.5, 1.4, 1.0, 1.4), (1.2, 4.8, 1.6, 1.4, 1.0, 1.4), (-2.9, 6.3, -0.4, 1.2, 1.0, 1.2), (3.0, 6.5, 0.4, 1.2, 1.0, 1.2),
               (0, 4.3, 0.1, 1.5, 0.9, 1.5)]
    for (x, y, z, rx, ry, rz) in cluster:
        m.add('erba', rng.choice(foglie), *sasso_blob(x, y, z, rx, ry, rz, rng, 8, 4, 0.16))
    # cupolini di foglie piu' chiare sopra
    for (x, y, z) in ((-0.9, 7.4, 0.5), (1.1, 7.3, -0.6), (0, 8.0, 0)):
        m.add('erba', '#7a9a3c', *sasso_blob(x, y, z, 0.8, 0.5, 0.8, rng, 6, 3, 0.15))
    return m


def ulivo():
    """Ulivo vecchio, 5 m: tronco nodoso a tre fusti attorcigliati, chioma bassa e larga di grappoli grigio-verdi."""
    rng = random.Random(23)
    m = Mod('ulivo')
    cor = '#6b6455'
    m.add('corteccia', cor, *prisma(0, 0, 0, 0.5, 0.5, 0.4, 7))
    stems = [(0.0, 0.0, 0.0), (2.2, 1.0, 0.35), (4.4, -0.8, 0.3)]   # fase iniziale, torsione, raggio base

    def ramo(fase, tors, r0, alt, drift):
        pts = []
        N = 6
        for i in range(N + 1):
            f = i / N
            a = fase + tors * f * 2.2
            rad = 0.3 * math.sin(math.pi * f * 0.9) + 0.28 * f
            pts.append((rad * math.cos(a) + drift[0] * f * f, 0.4 + alt * f, rad * math.sin(a) + drift[1] * f * f))
        for i in range(N):
            m.add('corteccia', cor, *tubo(pts[i], pts[i + 1], r0 * (1 - 0.7 * i / N), r0 * (1 - 0.7 * (i + 1) / N), 4))
        return pts[-1]
    tops = [ramo(0.0, 1.0, 0.26, 1.9, (-0.5, 0.3)), ramo(2.1, -1.0, 0.24, 2.2, (0.7, 0.2)), ramo(4.2, 0.8, 0.22, 1.8, (0.1, -0.8))]
    for (x, y, z) in tops:      # rametti che portano alla chioma
        m.add('corteccia', cor, *tubo((x, y, z), (x * 1.5, y + 0.7, z * 1.5), 0.1, 0.05, 4))
    foglie = ['#7d8a5a', '#6f7e50', '#8a9866', '#778556']
    for (x, y, z, rx, ry, rz) in ((0, 3.4, 0, 1.4, 0.7, 1.4), (-1.3, 3.0, 0.4, 1.1, 0.6, 1.0), (1.2, 3.2, -0.2, 1.2, 0.6, 1.1), (0.2, 3.7, 1.1, 1.0, 0.55, 1.0),
                                (0.0, 3.0, -1.2, 1.0, 0.55, 1.0), (-0.4, 4.0, -0.3, 0.9, 0.5, 0.9), (1.9, 2.9, 0.7, 0.8, 0.45, 0.8), (-1.9, 2.8, -0.6, 0.8, 0.45, 0.8)):
        m.add('erba', rng.choice(foglie), *sasso_blob(x, y, z, rx, ry, rz, rng, 6, 3, 0.18))
    return m


# --------------------------------------------------------------------------- uscita
def bbox(nome):
    """Ingombro in Unity (x, y, -z python) dal modello Python."""
    pts = [p for _, v, _ in tutte_le_parti(nome) for p in v]
    xs, ys, zs = zip(*pts)
    return (min(xs), max(xs)), (min(ys), max(ys)), (-max(zs), -min(zs))


def main():
    USCITA.mkdir(parents=True, exist_ok=True)
    for f in list(USCITA.glob('*.obj')) + list(USCITA.glob('*.mtl')):
        f.unlink()
    (cch, rot_ch, _, area_ch) = sagoma_chiesa()
    pr, cpr = prati()
    piaz, cpz = piazzale_chiesa()
    mods = [chiesa(), piaz, panificio(), fontanella(), area_picnic(), pr, pino_giovane(), castagno(), ulivo()]
    for m in mods:
        giro = math.radians(sagoma_chiesa()[1]) if m.nome == 'chiesa_madonna_della_neve' else 0.0
        c5.scrivi(m.nome, USCITA, ROT, dec=3, uv_giro=giro)
    # mtl: le texture stanno in ../texture (nuova/texture)
    usate = set()
    for f in USCITA.glob('*.mtl'):
        t = f.read_text().replace('map_Kd texture/', 'map_Kd ../texture/')
        f.write_text(t)
        usate |= {r.split('/')[-1] for r in t.split() if r.startswith('../texture/')}
    TEX.mkdir(parents=True, exist_ok=True)
    nuove, esistenti_diverse = [], []
    for t in sorted(usate):
        src = next((d / t for d in TEX_SRC if (d / t).exists()), None)
        if src is None:
            raise SystemExit('texture mancante: ' + t)
        dst = TEX / t
        if not dst.exists():
            shutil.copy(src, dst)
            nuove.append(t)
        elif dst.read_bytes() != src.read_bytes():
            esistenti_diverse.append(t)
    # posa (frame metrico del LEGGIMI: x est, z nord)
    bak = metri(16.160012, 38.332416)
    D_PAN = 7.0
    alberi = [('castagno', (27.07, -26.10), 20), ('pino_giovane', (49.51, -41.69), 110), ('ulivo', (55.45, -38.26), 250), ('castagno', (59.99, -31.29), 300)]
    pose = [
        dict(oggetto='chiesa_madonna_della_neve', file='chiesa_madonna_della_neve.obj', centro=[round(cch[0], 2), round(cch[1], 2)], yaw_deg=0,
             nota='sagoma vera OSM (place_of_worship): vertici gia\' nel frame; il pivot e\' il baricentro d\'area. Facciata in pietra listata verso SE (0.73,-0.68) con rosone e portico ad archi; campanile arretrato a sinistra, dietro la navata (come nella foto).'),
        dict(oggetto='panificio_pane_amore_fantasia', file='panificio_pane_amore_fantasia.obj', centro=[round(bak[0], 2), round(bak[1] + D_PAN / 2, 2)], yaw_deg=180,
             fronte=[0, 1], nota='nessuna sagoma OSM sotto il punto shop=bakery (%.2f, %.2f): modulo pianoterra completo 6.4 x 7.0 m. Pivot = centro porta; con yaw 180 il fronte guarda +z (nord, verso Via San Francesco di Paola a ~12 m) e il corpo si estende 7 m a sud: il pivot e\' 3.5 m a nord del punto OSM cosi\' il corpo e\' centrato sul punto.' % bak),
        dict(oggetto='fontanella', file='fontanella.obj', centro=[round(v, 2) for v in metri(16.162024, 38.329591)], yaw_deg=0, nota='drinking_water #1'),
        dict(oggetto='fontanella', file='fontanella.obj', centro=[round(v, 2) for v in metri(16.161955, 38.329558)], yaw_deg=0, nota='drinking_water #2'),
        dict(oggetto='area_picnic', file='area_picnic.obj', centro=[round(v, 2) for v in metri(16.156728, 38.333611)], yaw_deg=0, nota='«Pineta Canolo Nuovo» (tourism=picnic_site), ai margini della pineta del Laghetto.'),
        dict(oggetto='prato_bordo', file='prato_bordo.obj', centro=[round(cpr[0], 2), round(cpr[1], 2)], yaw_deg=0, nota='i 4 prati landuse=grass, vertici veri; pivot = media dei vertici.'),
    ]
    pose.insert(1, dict(oggetto='piazzale_chiesa', file='piazzale_chiesa.obj', centro=[round(cpz[0], 2), round(cpz[1], 2)], yaw_deg=0,
                        nota="piazzale pavimentato di Piazza XXV Aprile meno l'impronta della chiesa (sagoma da OSM + satellite). Pivot = media dei vertici; vertici gia' nel frame, yaw 0. "
                             "Superficie a +0.05 m, gonna fino a -0.8 m, cordolo a +0.17: posare alla quota media del terreno sotto la sagoma. 15 paracarri con catena lungo il lato su Viale 4 Novembre."))
    for nome, (x, z), yaw in alberi:
        pose.append(dict(oggetto=nome, file=nome + '.obj', centro=[x, z], yaw_deg=yaw, nota='alberi singoli natural=tree mappati vicino alla piazza (proposta di specie)'))
    doc = dict(frame='metrico del LEGGIMI: origine lat 38.332 N, lon 16.159556 E; x = est, z = nord (m). Yaw in gradi: rotazione attorno a Y alla Unity (senso orario dall\'alto) del modello come '
                     'importato (fronte verso -z Unity), assumendo il mondo con z = nord e x = est. Per un mondo specchiato in z vedi il campo fronte/nota.',
               modelli_fronte='-z Unity',
               pose=pose)
    (USCITA / 'luoghi.json').write_text(json.dumps(doc, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')   # UTF-8 (prima: cp1252 della locale)
    for m in mods:
        bb = bbox(m.nome)
        print('{:30s} {:6d} tri   Unity x [{:7.2f},{:7.2f}] y [{:6.2f},{:6.2f}] z [{:7.2f},{:7.2f}]'.format(m.nome, conta_tri(m.nome), *[v for r in bb for v in r]))
    print('centro chiesa', cch, 'rot', rot_ch, 'area', area_ch, 'prati', cpr)
    print('texture aggiunte:', nuove, ' gia presenti con contenuto diverso (NON toccate):', esistenti_diverse)
    if UNITY.parent.exists():
        UNITY.mkdir(parents=True, exist_ok=True)
        shutil.copytree(USCITA, UNITY, dirs_exist_ok=True)


if __name__ == '__main__':
    import sys
    if '--controlla' in sys.argv:
        from controlla_mesh import controlla
        for fn in (chiesa, panificio, fontanella, area_picnic, pino_giovane, castagno, ulivo):
            n = fn().nome
            nt, c = controlla(n)
            print('== {}: {} triangoli, {} coppie sovrapposte'.format(n, nt, len(c)))
            for (a, b), ar in c[:8]:
                print('   {:7.4f} m2  {}  <->  {}'.format(ar, a, b))
    else:
        main()
