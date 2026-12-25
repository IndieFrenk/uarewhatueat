#!/usr/bin/env python3
"""Luoghi notevoli di Canolo Nuova fuori da bottega e bar: chiesa Madonna della Neve, panificio, fontanella, area picnic, prati, alberi.

Dopo la generazione: blender_rifinitura.py (pulizia, normali, controlli, copia in Assets) e blender_render.py (contact sheet); vedi i loro docstring.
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


PF, MF = '#9d968a', '#a86a4e'      # chiesa vera (foto 06): fasce orizzontali di pietra grigia (0.35 m) e mattone (0.12 m)


def parete(m, asse, a0, a1, y0, y1, c0, c1, buchi=()):
    """Come muro ma a fasce alternate pietra/mattone dal basso (la facciata e i fianchi della chiesa vera)."""
    y, k = y0, 0
    while y < y1 - 1e-6:
        yb = min(y1, y + (0.35 if k % 2 == 0 else 0.12))
        muro(m, 'cemento' if k % 2 == 0 else 'mattone', PF if k % 2 == 0 else MF, asse, a0, a1, y, yb, c0, c1, buchi)
        y, k = yb, k + 1


def arco(m, mat, tinta, cx, cy, r0, r1, z0, z1, n=6):
    """Arco a tutto sesto (semicerchio, da +x a -x passando per l'alto) di conci: anello tra r0 e r1, spesso z0..z1 (z1 > z0, fronte +z)."""
    for i in range(n):
        a, b = math.pi * i / n, math.pi * (i + 1) / n
        pts = [(cx + r0 * math.cos(a), cy + r0 * math.sin(a)), (cx + r0 * math.cos(b), cy + r0 * math.sin(b)),
               (cx + r1 * math.cos(b), cy + r1 * math.sin(b)), (cx + r1 * math.cos(a), cy + r1 * math.sin(a))]
        v = [(x, y, z0) for x, y in pts] + [(x, y, z1) for x, y in pts]
        m.add(mat, tinta, *hexa(v))


def lunetta(m, mat, tinta, cx, cy, r, z, n=8, e=0):
    """Semidisco piatto (faccia +z) a quota z, per il vetro delle finestre ad arco."""
    v = [(cx, cy, z)] + [(cx + r * math.cos(math.pi * i / n), cy + r * math.sin(math.pi * i / n), z) for i in range(n + 1)]
    m.add(mat, tinta, v, [(0, i + 1, i + 2) for i in range(n)], e=e)


def anello(m, mat, tinta, cx, cy, z, R, r, n=16):
    """Anello (cerchio di aste quadre, 8 triangoli ciascuna) nel piano xy a quota z: cornice di rosoni e orologi."""
    for i in range(n):
        a, b = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
        m.add(mat, tinta, *asta((cx + R * math.cos(a), cy + R * math.sin(a), z), (cx + R * math.cos(b), cy + R * math.sin(b), z), r))


def costole(m, tinta, x0, x1, za, ya, zb, yb, passo=0.4, r=0.028):
    """Coppi a rilievo: aste lungo la falda (da (za, ya) a (zb, yb), faccia alta), una ogni 'passo' in x."""
    n = max(2, int((x1 - x0) / passo))
    rng = random.Random(7)
    for i in range(n):
        x = x0 + (i + 0.5) * (x1 - x0) / n
        m.add('tegole', rng_tinta(rng, tinta, 10), *asta((x, ya + r, za), (x, yb + r, zb), r))


def scritta_piatta(m, testo, cx, y0, z, h, tinta):
    """Come edifici_v5.scritta ma a quad piatti (2 triangoli per tratto, faccia +z): lettere leggibili da +z a z, 12 volte piu' leggere."""
    from geo import piano
    px = h / 7
    x = cx - (len(testo) * 6 * px - px) / 2
    for ch in testo:
        if ch != ' ':
            for r, riga in enumerate(e5.FONT[ch].split()):
                c = 0
                while c < 5:
                    if riga[c] != '1':
                        c += 1
                        continue
                    c1 = c
                    while c1 + 1 < 5 and riga[c1 + 1] == '1':
                        c1 += 1
                    ya, yb = y0 + (6 - r) * px, y0 + (7 - r) * px
                    m.add('liscio', tinta, *piano((x + c * px, ya, z), (x + (c1 + 1) * px, ya, z), (x + (c1 + 1) * px, yb, z), (x + c * px, yb, z), (x, ya, z + 1)))
                    c = c1 + 1
        x += 6 * px


# --------------------------------------------------------------------------- finestra ad arco (chiesa)
def finestra_arco(w, h, vetro='#1d2730', e=0, pietra='#a39b8a'):
    """Apertura ad arco a tutto sesto, muro in z=0, fronte +z: vetro scuro (spiovente di 0.5 cm fuori dal muro), cornice in pietra, davanzale,
    stipiti, concio in chiave. Altezza totale h (compreso l'arco di raggio w/2)."""
    nome = 'ch_fin_%d_%d_%s' % (int(w * 100), int(h * 100), vetro[1:])
    if nome in REG:
        return REG[nome]
    m = Mod(nome)
    r = w / 2
    ys = h - r
    m.add('vetro', vetro, *caja(-r, 0, 0.004, r, ys, 0.012), e=e)
    lunetta(m, 'vetro', vetro, 0, ys, r, 0.012, 8, e)
    m.add('pietra', pietra, *caja(-r - 0.16, -0.08, -0.02, r + 0.16, 0.0, 0.2))            # davanzale
    for s in (-1, 1):
        m.add('pietra', pietra, *caja(min(s * r, s * (r + 0.14)), 0.0, -0.02, max(s * r, s * (r + 0.14)), ys, 0.08))
    arco(m, 'pietra', pietra, 0, ys, r, r + 0.14, -0.02, 0.1, 6)
    m.add('pietra', '#b3ab9a', *caja(-0.07, ys + r + 0.04, -0.02, 0.07, ys + r + 0.2, 0.12))   # chiave
    m.add('pietra', pietra, *caja(-0.018, 0.0, 0.0, 0.018, ys, 0.045))                          # montante centrale
    m.add('pietra', pietra, *caja(-r, ys * 0.45, 0.0, r, ys * 0.45 + 0.035, 0.045))
    return m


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


def chiesa_locale():
    """Chiesa nel frame locale (assi lungo la sagoma): facciata a z = +12.93 verso +z locale, navata larga 12.4 su x in [-5.95, 6.46],
    presbiterio piu' stretto e basso a z in [-14.3, -10.4]. Campanile a pianta quadrata incassato nell'angolo destro della facciata."""
    _, _, loc, _ = sagoma_chiesa()
    XL, XR, ZF, ZB, ZN, X2 = loc[0][0], loc[5][0], loc[0][1], loc[1][1], loc[3][1], loc[2][0]
    assert abs(XL + 5.95) < 0.1 and abs(XR - 6.46) < 0.1 and abs(ZF - 12.93) < 0.1 and abs(ZB + 14.3) < 0.1, loc
    T, HN, HP, XC = 0.55, 6.3, 5.0, (XL + XR) / 2
    m = Mod('ch_locale')
    I, IS, Z = '#bdb5a2', '#a39b89', '#8a8374'          # intonaco, intonaco ombra (colature), pietra scura
    PI = '#a79f8d'
    rng = random.Random(1952)
    # --- muri
    parete(m, 'x', XL, XR, 0, HN, ZF - T, ZF, [(XC - 1.0, XC + 1.0, 0, 3.1)])             # facciata con il varco della porta
    parete(m, 'z', ZN, ZF - T, 0, HN, XL, XL + T)                                           # fianco sinistro (navata)
    parete(m, 'z', ZB, ZN, 0, HP, XL, XL + T)                                               # fianco sinistro (presbiterio)
    parete(m, 'z', loc[4][1], ZF - T, 0, HN, XR - T, XR)                                     # fianco destro (navata)
    parete(m, 'x', XL + T, X2, 0, HP, ZB, ZB + T)                                            # fondo del presbiterio
    parete(m, 'z', ZB + T, ZN, 0, HP, X2 - T, X2)                                            # presbiterio, lato destro
    # lato obliquo tra il presbiterio e la navata (spigolo vero della sagoma): V3 -> V4 -> V5
    (xa, za), (xb, zb) = loc[3], loc[4]
    dx, dz = xb - xa, zb - za
    ln = math.hypot(dx, dz)
    nx, nz = -dz / ln * T, dx / ln * T       # verso l'interno (z locale crescente)
    if nz < 0:
        nx, nz = -nx, -nz
    m.add('cemento', PF, *hexa([(xa, 0, za), (xb, 0, zb), (xb + nx, 0, zb + nz), (xa + nx, 0, za + nz),
                               (xa, HN, za), (xb, HN, zb), (xb + nx, HN, zb + nz), (xa + nx, HN, za + nz)]))
    # frontoni in intonaco (facciata e retro navata sopra il presbiterio)
    ri = 0.5      # pendenza (rapporto) del tetto
    apice = HN + (XR - XL) / 2 * ri - 0.2
    for z0, z1 in ((ZF - T, ZF), (ZN - 0.25, ZN + 0.25)):
        v = [(XL, HN - 0.02, z0), (XR, HN - 0.02, z0), (XC, apice, z0), (XL, HN - 0.02, z1), (XR, HN - 0.02, z1), (XC, apice, z1)]
        m.add('cemento', PF, v, _orienta(v, [(0, 2, 1), (3, 4, 5), (0, 1, 4), (0, 4, 3), (1, 2, 5), (1, 5, 4), (2, 0, 3), (2, 3, 5)]))
    # --- zoccolo in pietra e cornice marcapiano
    zocc = [(XL - 0.05, ZF + 0.05, 'x'), (XL - 0.05, ZB - 0.05, 'zl'), (XR + 0.05, ZF + 0.05, 'zr')]
    m.add('pietra', Z, *caja(XL - 0.05, 0, ZF, XR + 0.05, 1.0, ZF + 0.05))
    m.add('pietra', Z, *caja(XL - 0.05, 0, ZN, XL, 1.0, ZF))
    m.add('pietra', Z, *caja(XL - 0.05, 0, ZB - 0.05, XL, 0.9, ZN))
    m.add('pietra', Z, *caja(XL - 0.05, 0, ZB - 0.05, X2 + 0.05, 0.9, ZB))
    m.add('pietra', Z, *caja(X2, 0, ZB, X2 + 0.05, 0.9, ZN))
    m.add('pietra', Z, *caja(XR, 0, loc[4][1], XR + 0.05, 1.0, ZF))
    m.add('pietra', '#7c766a', *caja(XL - 0.08, 1.0, ZF - 0.02, XR + 0.08, 1.07, ZF + 0.08))      # fascia sopra lo zoccolo, facciata
    # --- portale: scalini, stipiti e arco in pietra, porta di legno arretrata, lunetta
    xp = XC
    # pronao ad arco 5 x 3 m davanti al portale (foto 06): pavimento con gradino, 4 pilastri, arco ribassato sul fronte, trave sui lati, falda in coppi
    PW, PD, HS = 5.0, 3.0, 2.2
    px0, px1, zf1 = xp - PW / 2, xp + PW / 2, ZF + PD
    m.add('pietra', '#9a9382', *caja(px0 - 0.1, 0, ZF, px1 + 0.1, 0.17, zf1 + 0.2))
    m.add('pietra', '#9a9382', *caja(px0 - 0.4, 0, zf1 + 0.2, px1 + 0.4, 0.09, zf1 + 0.7))
    for x in (px0, px1):
        m.add('pietra', PI, *caja(x - 0.25, 0.17, zf1 - 0.5, x + 0.25, HS, zf1))          # pilastri frontali
        m.add('pietra', PI, *caja(x - 0.25, 0.17, ZF, x + 0.25, HS + 0.6, ZF + 0.5))       # lesene contro la facciata
        m.add('pietra', PI, *caja(x - 0.2, HS, ZF + 0.5, x + 0.2, HS + 0.6, zf1 - 0.5))    # trave laterale
        m.add('pietra', PI, *caja(x - 0.25, HS, zf1 - 0.5, x + 0.25, HS + 0.6, zf1))
    arco(m, 'pietra', PI, xp, HS, PW / 2 - 0.25, PW / 2 + 0.05, zf1 - 0.5, zf1, 8)
    m.add('pietra', '#b3ab9a', *caja(px0 - 0.25, HS + 2.55, zf1 - 0.5, px1 + 0.25, HS + 2.7, zf1 + 0.05))   # architrave sopra la chiave
    m.add('tegole', '#8c4c3a', *falda(px0 - 0.3, px1 + 0.3, ZF, zf1 + 0.4, 5.5, 5.0, 0.12))
    for k in range(10):
        x = px0 - 0.15 + k * (PW + 0.3) / 9
        m.add('tegole', '#8c4c3a', *asta((x, 5.5 + 0.03, ZF), (x, 5.0 + 0.03, zf1 + 0.4), 0.03))
    m.ins(bn.ed4.porta('ch_porta', 1.8, 3.0, '#33221a', soglia=False), xp, 0, ZF - 0.38)
    m.add('liscio', '#1b1612', *caja(xp - 0.9, 0.2, ZF - 0.8, xp + 0.9, 3.0, ZF - 0.6))
    for s in (-1, 1):
        m.add('pietra', PI, *caja(min(s * 1.0, s * 1.35) + xp, 0, ZF - 0.02, max(s * 1.0, s * 1.35) + xp, 3.1, ZF + 0.2))
    m.add('pietra', PI, *caja(xp - 1.35, 3.1, ZF - 0.02, xp + 1.35, 3.3, ZF + 0.24))
    m.add('pietra', '#b3ab9a', *caja(xp - 1.5, 3.3, ZF - 0.02, xp + 1.5, 3.42, ZF + 0.28))      # cornice
    lunetta(m, 'vetro', '#1d2730', xp, 3.42, 1.0, ZF + 0.012, 10)
    arco(m, 'pietra', PI, xp, 3.42, 1.0, 1.3, ZF - 0.02, ZF + 0.14, 8)
    m.add('pietra', '#b3ab9a', *caja(xp - 0.09, 4.8, ZF - 0.02, xp + 0.09, 4.98, ZF + 0.16))     # chiave dell'arco
    # --- rosone: anello di pietra, raggi, vetro appena acceso (ambra spenta)
    yr = 6.9
    m.add('vetro', '#6a3a1e', *tubo((xp, yr, ZF + 0.005), (xp, yr, ZF + 0.03), 0.82, 0.82, 16), e=1)
    anello(m, 'pietra', PI, xp, yr, ZF + 0.07, 0.95, 0.07, 16)
    anello(m, 'pietra', PI, xp, yr, ZF + 0.07, 0.38, 0.05, 10)
    for i in range(8):
        g = i * math.pi / 4
        m.add('pietra', PI, *asta((xp + 0.38 * math.cos(g), yr + 0.38 * math.sin(g), ZF + 0.07), (xp + 0.95 * math.cos(g), yr + 0.95 * math.sin(g), ZF + 0.07), 0.035))
    # --- finestre alla facciata e nicchia con la Madonna
    nx0 = XC + 3.9      # nicchia con la Madonna, a destra del pronao (a sinistra c'e' il campanile)
    m.add('pietra', PI, *caja(nx0 - 0.5, 2.2, ZF - 0.02, nx0 + 0.5, 2.3, ZF + 0.18))
    m.add('liscio', '#2a241e', *caja(nx0 - 0.4, 2.3, ZF + 0.004, nx0 + 0.4, 3.5, ZF + 0.014))
    lunetta(m, 'liscio', '#2a241e', nx0, 3.5, 0.4, ZF + 0.014, 8)
    arco(m, 'pietra', PI, nx0, 3.5, 0.4, 0.52, ZF - 0.02, ZF + 0.12, 6)
    for s in (-1, 1):
        m.add('pietra', PI, *caja(min(s * 0.4, s * 0.52) + nx0, 2.3, ZF - 0.02, max(s * 0.4, s * 0.52) + nx0, 3.5, ZF + 0.12))
    m.add('pietra', '#d8d3c4', *prisma(nx0, ZF + 0.1, 2.3, 3.05, 0.2, 0.09, 8))                # statua: veste
    m.add('pietra', '#d8d3c4', *esfera(nx0, 3.2, ZF + 0.1, 0.075, 0.09, 0.075, 6, 4))           # testa
    m.add('pietra', '#c4bfb0', *caja(nx0 - 0.22, 3.0, ZF + 0.02, nx0 + 0.22, 3.04, ZF + 0.16))   # mantello
    # --- fianchi: finestre ad arco e contrafforti
    fin = finestra_arco(0.95, 2.4)
    for zc in (8.3, 4.1, -0.1, -4.3):
        m.ins(fin, XR, 2.0, zc, rot=90)
    for zc in (8.3, 4.1, -0.1, -4.3, -8.0):
        m.ins(fin, XL, 2.0, zc, rot=-90)
    m.ins(finestra_arco(0.9, 2.0), XL, 1.7, -12.0, rot=-90)
    m.ins(finestra_arco(0.9, 2.0), X2, 1.7, -12.4, rot=90)
    m.ins(finestra_arco(0.6, 0.6, vetro='#1d2730'), 0.5 * (XL + X2), 3.2, ZB, rot=180)         # oculo sul fondo
    for zc in (6.2, 2.0, -2.2, -6.4):
        for x0, s in ((XR, 1), (XL, -1)):
            xa, xb = (x0, x0 + 0.5) if s > 0 else (x0 - 0.5, x0)
            m.add('pietra', '#99917f', *caja(xa, 0, zc - 0.28, xb, 4.4, zc + 0.28))
            m.add('pietra', '#99917f', *obliquo(xa, 4.4, zc - 0.28, xb, 5.4, zc + 0.28, -0.5 * s, 0))
    # --- tetti: navata (frontoni a z), presbiterio piu' basso. Sub-modelli con colmo lungo x, ruotati di 90 gradi (sub x -> -z, sub z -> +x)
    sp = 0.2
    nav = Mod('ch_tetto_nave')
    ye = HN + 0.02
    half = (XR - XL) / 2 + 0.5
    yr_n = ye + half * ri
    zm_n = XC
    bn.tetto_v(nav, -(ZF + 0.6), -(ZN - 0.45), XL - 0.5, XR + 0.5, ye, yr_n, '#8c4c3a', '#6d392c', sp=sp, fascia='#4a3a30', grondaia='#5a5a58')
    costole(nav, '#9a5640', -(ZF + 0.6), -(ZN - 0.45), XL - 0.5, ye, zm_n, yr_n)
    costole(nav, '#9a5640', -(ZF + 0.6), -(ZN - 0.45), XR + 0.5, ye, zm_n, yr_n)
    m.ins(nav, 0, 0, 0, rot=90)
    pres = Mod('ch_tetto_pres')
    xlp, xrp = XL - 0.45, X2 + 0.45
    hp = (xrp - xlp) / 2
    yr_p = HP + 0.02 + hp * ri
    bn.tetto_v(pres, -(ZN + 0.9), -(ZB - 0.5), xlp, xrp, HP + 0.02, yr_p, '#85473a', '#673428', sp=sp, fascia='#4a3a30', grondaia='#5a5a58')
    costole(pres, '#955240', -(ZN + 0.9), -(ZB - 0.5), xlp, HP + 0.02, (xlp + xrp) / 2, yr_p)
    costole(pres, '#955240', -(ZN + 0.9), -(ZB - 0.5), xrp, HP + 0.02, (xlp + xrp) / 2, yr_p)
    m.ins(pres, 0, 0, 0, rot=90)
    # frontoncino sul fondo del presbiterio
    v = [(XL, HP, ZB), (X2, HP, ZB), ((XL + X2) / 2, yr_p - 0.35, ZB), (XL, HP, ZB + T), (X2, HP, ZB + T), ((XL + X2) / 2, yr_p - 0.35, ZB + T)]
    m.add('cemento', PF, v, _orienta(v, [(0, 2, 1), (3, 4, 5), (0, 1, 4), (0, 4, 3), (1, 2, 5), (1, 5, 4), (2, 0, 3), (2, 3, 5)]))
    # croce di ferro sul colmo della facciata e comignolo del presbiterio
    cx_, cz_ = xp, ZF + 0.2
    m.add('metallo', '#2a2a2a', *caja(cx_ - 0.04, yr_n - 0.2, cz_ - 0.04, cx_ + 0.04, yr_n + 1.5, cz_ + 0.04))
    m.add('metallo', '#2a2a2a', *caja(cx_ - 0.4, yr_n + 0.95, cz_ - 0.04, cx_ + 0.4, yr_n + 1.05, cz_ + 0.04))
    comignolo(m, X2 - 1.2, yr_p - 0.9, ZB + 1.3, 1.3)
    # --- campanile snello nell'angolo SINISTRO della facciata (guardandola), 14.8 m in tutto, cella aperta su 4 lati con la campana
    tx0, tx1, tz0, tz1 = XL - 0.06, XL + 3.1, 9.7, ZF + 0.17
    tcx, tcz = (tx0 + tx1) / 2, (tz0 + tz1) / 2
    HF, HC = 7.4, 10.4                                  # cima del fusto, cima della cella
    m.add('pietra', Z, *caja(tx0 - 0.05, 0, tz0 - 0.05, tx1 + 0.05, 1.3, tz1 + 0.05))
    m.add('intonaco', '#b3ab98', *caja(tx0, 1.3, tz0, tx1, HF, tz1))
    m.add('pietra', PI, *caja(tx0 - 0.08, 4.6, tz0 - 0.08, tx1 + 0.08, 4.78, tz1 + 0.08))
    m.add('pietra', PI, *caja(tx0 - 0.15, HF, tz0 - 0.15, tx1 + 0.15, HF + 0.25, tz1 + 0.15))
    for (zq, rotq, xq) in ((tz1, 0, tcx), (tz0, 180, tcx)):
        m.add('liscio', '#14110e', *caja(xq - 0.08, 5.3, zq + (0.0 if rotq == 0 else -0.012), xq + 0.08, 6.1, zq + (0.012 if rotq == 0 else 0.0)))
    m.add('liscio', '#14110e', *caja(tx0 - 0.012, 5.3, tcz - 0.08, tx0, 6.1, tcz + 0.08))
    m.ins(finestra_arco(0.8, 2.0), tcx, 2.2, tz1)
    m.ins(finestra_arco(0.8, 2.0), tx0, 2.2, tcz, rot=-90)
    # orologio fermo sulla facciata del campanile (le 3 e 33: un tocco)
    cy_ = 6.1
    m.add('liscio', '#d9d5c6', *tubo((tcx, cy_, tz1 + 0.005), (tcx, cy_, tz1 + 0.03), 0.5, 0.5, 20))
    anello(m, 'metallo', '#2a2a2a', tcx, cy_, tz1 + 0.04, 0.52, 0.035, 20)
    for i in range(12):
        g = i * math.pi / 6
        m.add('liscio', '#2a2a2a', *caja(tcx + 0.42 * math.cos(g) - 0.02, cy_ + 0.42 * math.sin(g) - 0.02, tz1 + 0.03, tcx + 0.42 * math.cos(g) + 0.02, cy_ + 0.42 * math.sin(g) + 0.02, tz1 + 0.05))
    for ang, ln in ((math.radians(90 - 3 * 30 - 33 * 0.5 + 0), 0.24), (math.radians(90 - 33 * 6), 0.4)):
        m.add('metallo', '#1c1c1c', *asta((tcx, cy_, tz1 + 0.05), (tcx + ln * math.cos(ang), cy_ + ln * math.sin(ang), tz1 + 0.05), 0.02))
    # cella campanaria APERTA: quattro pilastrini d'angolo, architravi, dentro si vede la campana
    for (px_, pz_) in ((tx0, tz0), (tx1 - 0.35, tz0), (tx0, tz1 - 0.35), (tx1 - 0.35, tz1 - 0.35)):
        m.add('intonaco', '#b3ab98', *caja(px_, HF + 0.25, pz_, px_ + 0.35, HC, pz_ + 0.35))
    for z0_, z1_ in ((tz1 - 0.35, tz1), (tz0, tz0 + 0.35)):
        m.add('intonaco', '#b3ab98', *caja(tx0 + 0.35, HC - 0.4, z0_, tx1 - 0.35, HC, z1_))
    for x0_, x1_ in ((tx0, tx0 + 0.35), (tx1 - 0.35, tx1)):
        m.add('intonaco', '#b3ab98', *caja(x0_, HC - 0.4, tz0 + 0.35, x1_, HC, tz1 - 0.35))
    m.add('metallo', '#7a6a3a', *tubo((tcx - 0.3, HF + 1.2, tcz), (tcx + 0.3, HF + 1.2, tcz), 0.28, 0.28, 8))      # campana
    m.add('metallo', '#4a4a44', *caja(tcx - 0.34, HF + 1.5, tcz - 0.04, tcx + 0.34, HF + 1.56, tcz + 0.04))
    m.add('pietra', PI, *caja(tx0 - 0.2, HC, tz0 - 0.2, tx1 + 0.2, HC + 0.25, tz1 + 0.2))
    hx, hz = (tx1 - tx0) / 2 + 0.25, (tz1 - tz0) / 2 + 0.25
    m.add('tegole', '#7d4535', *prisma(tcx, tcz, HC + 0.25, HC + 2.6, 1.0, 0, 4, math.pi / 4, ex=hx * math.sqrt(2), ez=hz * math.sqrt(2)))
    m.add('metallo', '#7a6a3a', *esfera(tcx, HC + 2.7, tcz, 0.14, 0.14, 0.14, 8, 4))
    m.add('metallo', '#2a2a2a', *caja(tcx - 0.04, HC + 2.8, tcz - 0.04, tcx + 0.04, HC + 4.0, tcz + 0.04))
    m.add('metallo', '#2a2a2a', *caja(tcx - 0.3, HC + 3.5, tcz - 0.04, tcx + 0.3, HC + 3.6, tcz + 0.04))
    return m


def chiesa():
    m = Mod('chiesa_madonna_della_neve')
    _, rot, _, _ = sagoma_chiesa()
    m.ins(chiesa_locale(), 0, 0, 0, rot=rot)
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


def piazzale_chiesa():
    """Piazzale pavimentato a masselli chiari (selciato #b9b6ae), 5 cm sopra il suolo, con gonna fino a -0.8 m (quota del terreno non nota: copre i dislivelli), cordolo
    di cemento sui lati A-B, B-C, C-D, D-E, 15 paracarri (cilindro r 0.18 h 0.7, fascia rossa, cappello a cupola) ogni 3 m sul lato D-E con catena che cala di 15 cm.
    Pivot = media dei vertici della sagoma, quota 0 = bordo del piazzale; yaw 0: i vertici sono gia' nel frame metrico (Unity x = x_m - cx, z = z_m - cz)."""
    pts = sagoma_piazzale()
    cx, cz = sum(p[0] for p in pts) / len(pts), sum(p[1] for p in pts) / len(pts)
    P = [(x - cx, -(z - cz)) for x, z in pts]                   # frame Python
    m = Mod('piazzale_chiesa')
    YT, YG = 0.05, -0.8
    v = [(x, YT, z) for x, z in P]
    m.add('selciato', '#b9b6ae', v, [_su(t, v) for t in _orecchie(P)])
    # lati esterni: gonna verticale e cordolo; ordine dei vertici in Python (z invertita): il piazzale sta a sinistra/destra a seconda del verso, il centro dice il lato
    gx, gz = sum(p[0] for p in P) / len(P), sum(p[1] for p in P) / len(P)
    for i in range(4):                                           # A-B, B-C, C-D, D-E
        a, b = P[i], P[i + 1]
        dx, dz = b[0] - a[0], b[1] - a[1]
        ln = math.hypot(dx, dz)
        nx, nz = -dz / ln, dx / ln
        if (gx - a[0]) * nx + (gz - a[1]) * nz < 0:
            nx, nz = -nx, -nz                                    # verso l'interno
        w = 0.22
        q = [(a[0], YG, a[1]), (b[0], YG, b[1]), (b[0] + nx * w, YG, b[1] + nz * w), (a[0] + nx * w, YG, a[1] + nz * w)]
        m.add('cemento', '#a9a69d', *hexa(q + [(x, 0.17, z) for x, _, z in q]))
    # paracarri sul lato D-E (viale): ogni 3 m, rientrati di 0.5 m
    a, b = P[3], P[4]
    dx, dz = b[0] - a[0], b[1] - a[1]
    ln = math.hypot(dx, dz)
    ux, uz = dx / ln, dz / ln
    nx, nz = -uz, ux
    if (gx - a[0]) * nx + (gz - a[1]) * nz < 0:
        nx, nz = -nx, -nz
    n = int(ln // 3.0)
    col = []
    for k in range(n):
        t = 1.5 + k * (ln - 3.0) / max(1, n - 1)
        x, z = a[0] + ux * t + nx * 0.5, a[1] + uz * t + nz * 0.5
        col.append((x, z))
        m.add('cemento', '#a9a69d', *prisma(x, z, YT, YT + 0.7, 0.18, 0.17, 10))
        m.add('liscio', '#a8322c', *prisma(x, z, YT + 0.38, YT + 0.5, 0.185, 0.185, 10))
        m.add('cemento', '#8d8a82', *esfera(x, YT + 0.7, z, 0.18, 0.08, 0.18, 8, 3))
    for (x0, z0), (x1, z1) in zip(col, col[1:]):
        prv = (x0, YT + 0.55, z0)
        for s in (1, 2, 3):
            f = s / 3
            nxt = (x0 + (x1 - x0) * f, YT + 0.55 - 0.15 * math.sin(math.pi * f), z0 + (z1 - z0) * f)
            m.add('metallo', '#3a3c3e', *tubo(prv, nxt, 0.012, 0.012, 4))
            prv = nxt
    return m, (cx, cz)


# --------------------------------------------------------------------------- panificio
def panificio():
    """«Pane Amore e Fantasia»: forno di paese a due piani (negozio a piano terra, abitazione sopra), 6,4 x 7,0 m, colmo a 8,1 m.
    Pivot = centro della porta sul fronte, a quota 0; fronte verso +z Python (= -z Unity), corpo verso il retro (z Python da 0 a -7)."""
    m = Mod('panificio_pane_amore_fantasia')
    X0, X1, D, HS, HT = -2.2, 4.2, 7.0, 3.5, 6.6
    T = 0.3
    CR, ZOC = '#e0c98f', '#8a8374'
    # porta (hole x -0.55..0.55), vetrina (x 0.95..3.75, y 0.75..2.55), finestra piccola a sinistra (x -1.7..-0.95, y 1.1..2.2)
    buchi = [(-0.55, 0.55, 0, 2.4), (0.95, 3.75, 0.75, 2.55), (-1.7, -0.95, 1.1, 2.2)]
    for xb in (-1.0, 1.0, 3.0):
        buchi.append((xb - 0.45, xb + 0.45, 4.3, 5.5))
    muro(m, 'intonaco', CR, 'x', X0, X1, 0, HT, -T, 0, buchi)
    muro(m, 'intonaco', CR, 'x', X0 + T, X1 - T, 0, HT, -D, -D + T)
    muro(m, 'intonaco', CR, 'z', -D + T, -T, 0, HT, X0, X0 + T)
    muro(m, 'intonaco', CR, 'z', -D + T, -T, 0, HT, X1 - T, X1)
    # pavimento e interno visibile dalla vetrina: fondo caldo luminoso e banco
    m.add('piastrelle', '#b9a98c', *caja(X0 + T, 0.0, -D + T, X1 - T, 0.05, -T))
    m.add('liscio', '#f2dca0', *caja(0.9, 0.75, -1.9, 3.8, 2.6, -1.85), e=1)           # fondo illuminato (parete del retro)
    m.add('liscio', '#f2dca0', *caja(-1.75, 1.1, -1.9, -0.9, 2.25, -1.85), e=1)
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
    m.add('vetro', '#cfe0d8', *caja(0.95, 0.8, -0.04, 2.33, 2.5, -0.03), e=0)
    m.add('vetro', '#cfe0d8', *caja(2.37, 0.8, -0.04, 3.75, 2.5, -0.03), e=0)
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
    m.add('insegna', '#efe6c8', *caja(ix0, iy0, z + 0.1, ix1, iy1, z + 0.115))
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
    tt = bn.tetto_v(m, X0 - 0.3, X1 + 0.3, 0.45, -D - 0.3, HT + 0.02, HT + 2.0, '#9a4a36', '#7a3a2c', sp=0.2, fascia='#4a3a30', grondaia='#5a5a58')
    for xa, xb in ((X0, X0 + T), (X1 - T, X1)):    # frontoni pieni sotto le falde: i muri laterali arrivavano solo a HT e il tetto restava aperto
        m.add('intonaco', CR, *tetto(xa, -D, xb, 0, HT, HT + 1.75, 'x'))
    costole(m, '#a55a44', X0 - 0.3, X1 + 0.3, 0.45, HT + 0.02, tt, HT + 2.0)
    costole(m, '#a55a44', X0 - 0.3, X1 + 0.3, -D - 0.3, HT + 0.02, tt, HT + 2.0)
    # camino del forno a legna, alto e in mattoni
    m.add('mattone', '#8a4a38', *caja(X1 - 1.6, HT - 0.4, -4.6, X1 - 0.8, HT + 3.0, -3.8))
    m.add('mattone', '#7a3f30', *caja(X1 - 1.7, HT + 3.0, -4.7, X1 - 0.7, HT + 3.15, -3.7))
    m.add('metallo', '#2a2a2a', *caja(X1 - 1.5, HT + 3.15, -4.5, X1 - 0.9, HT + 3.3, -3.9))
    # lavagna a cavalletto, cassa di pane e sacco di farina davanti al negozio
    for s in (-1, 1):
        m.add('legno', '#6a4a2e', *asta((4.0 + 0.45 * s * 0.0 + s * 0.28, 0.0, 1.1 + 0.2), (4.0 + s * 0.18, 0.95, 0.85), 0.025))
    m.add('legno', '#2e3a32', *caja(3.62, 0.38, 0.86, 4.38, 0.92, 0.92))
    scritta_piatta(m, 'PANE', 4.0, 0.62, 0.93, 0.12, '#efe6d0')
    m.add('legno', '#7a5634', *caja(-1.85, 0.0, 0.6, -1.05, 0.3, 1.0))
    for i in range(4):
        m.add('crosta', rng.choice(['#c58a46', '#b87636']), *esfera(-1.75 + i * 0.2, 0.36, 0.8, 0.12, 0.09, 0.16, 6, 3))
    return m


# --------------------------------------------------------------------------- fontanella in ghisa
def fontanella():
    """Fontanella a colonna in ghisa verde scuro su basamento di pietra, con vaschetta di scolo; alta 1,35 m, 0,9 x 1,0 m. Beccuccio verso +z Python."""
    m = Mod('fontanella')
    G, G2 = '#27352e', '#314239'
    m.add('pietra', '#8d8a7e', *caja(-0.4, 0, -0.4, 0.4, 0.16, 0.4))
    m.add('pietra', '#9a9689', *caja(-0.3, 0.16, -0.3, 0.3, 0.26, 0.3))
    # vaschetta di scolo davanti: bordo di pietra, acqua, griglia
    for (x0, z0, x1, z1) in ((-0.38, 0.4, 0.38, 0.5), (-0.38, 0.9, 0.38, 1.0), (-0.38, 0.5, -0.28, 0.9), (0.28, 0.5, 0.38, 0.9)):
        m.add('pietra', '#8d8a7e', *caja(x0, 0, z0, x1, 0.16, z1))
    m.add('acqua', '#4f6f78', *caja(-0.28, 0.02, 0.5, 0.28, 0.07, 0.9))
    for i in range(5):
        m.add('metallo', '#1c1c1c', *caja(-0.27 + i * 0.12, 0.07, 0.5, -0.23 + i * 0.12, 0.1, 0.9))
    # colonna: collare, fusto ottagonale rastremato con anelli, rigonfio, testa con cupola e ananas
    m.add('metallo', G2, *prisma(0, 0, 0.26, 0.4, 0.22, 0.17, 8))
    m.add('metallo', G, *prisma(0, 0, 0.4, 0.46, 0.19, 0.19, 8))
    m.add('metallo', G, *prisma(0, 0, 0.46, 0.85, 0.15, 0.115, 8))
    m.add('metallo', G2, *prisma(0, 0, 0.85, 0.91, 0.17, 0.17, 8))
    m.add('metallo', G, *prisma(0, 0, 0.91, 1.02, 0.17, 0.13, 8))
    m.add('metallo', G2, *prisma(0, 0, 1.02, 1.08, 0.15, 0.15, 8))
    m.add('metallo', G, *esfera(0, 1.1, 0, 0.14, 0.12, 0.14, 8, 4))
    m.add('metallo', '#7a6a3a', *prisma(0, 0, 1.2, 1.3, 0.04, 0.02, 6))
    m.add('metallo', '#7a6a3a', *esfera(0, 1.33, 0, 0.05, 0.06, 0.05, 6, 3))
    # beccuccio curvo di ottone e pulsante
    m.add('metallo', '#8a7a4a', *tubo((0, 1.05, 0.1), (0, 1.07, 0.26), 0.03, 0.026, 6))
    m.add('metallo', '#8a7a4a', *tubo((0, 1.07, 0.26), (0, 0.98, 0.31), 0.026, 0.024, 6))
    m.add('metallo', '#7a6a3a', *tubo((0.13, 1.0, 0.0), (0.2, 1.0, 0.0), 0.035, 0.035, 8))
    m.add('metallo', '#3a3a3a', *tubo((0.2, 1.0, 0.0), (0.22, 1.0, 0.0), 0.03, 0.03, 8))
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
    m.add('mattone', '#5a3a30', *caja(-0.4, 0.28, -0.4, 0.4, 0.5, -0.1))            # refrattario di fondo
    m.add('liscio', '#1a1613', *caja(-0.38, 0.28, -0.38, 0.38, 0.31, 0.38))         # brace spenta
    for s in (-1, 1):
        m.add('mattone', '#5a3a30', *caja(min(s * 0.4, s * 0.34), 0.28, -0.4, max(s * 0.4, s * 0.34), 0.9, 0.4))
    m.add('pietra', '#8d867a', *caja(-0.4, 0.78, -0.4, 0.4, 0.9, 0.4))               # architrave sopra l'apertura
    for i in range(9):      # griglia di ferro a livello 0.6
        m.add('metallo', '#2a2a2a', *caja(-0.36 + i * 0.09, 0.58, -0.34, -0.34 + i * 0.09, 0.6, 0.38))
    for z in (-0.34, 0.36):
        m.add('metallo', '#2a2a2a', *caja(-0.37, 0.57, z, 0.37, 0.6, z + 0.02))
    m.add('metallo', '#2a2a2a', *asta((-0.36, 0.55, 0.34), (-0.36, 0.28, 0.34), 0.02))   # puntelli
    # cappa e canna fumaria in pietra, rastremata
    m.add('pietra', '#8d867a', *caja(-0.5, 0.9, -0.42, 0.5, 1.3, 0.4))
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
    """«Pineta Canolo Nuovo» (tourism=picnic_site): due tavoli con panche, barbecue in pietra, cestino e cartello. Circa 9 x 8 m, pivot al centro, fronte +z."""
    m = Mod('area_picnic')
    t = tavolo_picnic()
    m.ins(t, -2.6, 0, 0.8, rot=8)
    m.ins(t, 2.7, 0, 0.3, rot=-14)
    m.ins(barbecue_pietra(), 0.3, 0, -3.2)
    m.ins(cestino(), 4.8, 0, -2.2)
    # cartello di legno su due pali (leggibile da +z Python)
    for x in (-1.2, 1.2):
        m.add('legno', '#4a3426', *caja(x - 0.07, 0, 3.25, x + 0.07, 1.9, 3.39))
    m.add('legno', '#3a2a1e', *caja(-1.5, 1.25, 3.2, 1.5, 1.95, 3.3))
    m.add('legno', '#d9cfa8', *caja(-1.42, 1.32, 3.3, 1.42, 1.88, 3.315))
    scritta_piatta(m, 'PINETA', 0, 1.6, 3.32, 0.2, '#3a2415')
    scritta_piatta(m, 'CANOLO NUOVO', 0, 1.36, 3.32, 0.15, '#3a2415')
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
        c5.scrivi(m.nome, USCITA, ROT, dec=3)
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
             nota='sagoma vera OSM (place_of_worship): vertici gia\' nel frame; il pivot e\' il baricentro d\'area. Facciata a fasce pietra/mattone verso SE (0.73,-0.68) con pronao ad arco, campanile snello (14.8 m) all\'angolo SINISTRO della facciata guardandola (lato SO).'),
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
