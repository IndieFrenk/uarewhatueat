#!/usr/bin/env python3
"""Esterno della bottega di Canolo Nuova (Alimentari da Anna, Viale Europa 28), delle due case accanto e dell'arredo davanti.

Uso: python3 bottega_nuova.py
  -> design/modelli-3d/obj_v5/nuova/{bottega_esterno,bottega_arredo,casa_ocra,casa_grigia}.{obj,mtl} + texture/
  -> copia in Assets/Resources/Models/v5/nuova/ (le .meta le genera Unity all'import).

Coordinate: si costruisce DIRETTAMENTE nelle coordinate locali Unity del negozio (WorldBuilder: x 0..6, z 0..11.5, la porta sul lato z=0,
l'esterno verso -z, varco della porta a x 2.5..3.57). Al momento di scrivere il file si specchia x (x_obj = -x_unity, i triangoli vengono
rigirati): l'importatore OBJ di Unity rispecchia x e il modello si posa con identita' esattamente dove e' stato costruito.
Le case accanto hanno il pivot al centro della base del fronte (fronte sul piano z=0, profondita' verso +z, x in [-w/2, w/2]).
Riusa geo.py (Mod, caja, ...), edifici_v4/v5 (finestra, porta, comignolo, vaso, scritta) e controlla_mesh.py.
"""
import math
import random
import shutil
from pathlib import Path

import edifici_v4 as ed4
import edifici_v5 as ed5
from geo import MATERIALI, MI, Mod, _orienta, caja, cross, esfera, obliquo, piano, prisma, sub, tubo, tutte_le_parti, conta_tri

AQUI = Path(__file__).resolve().parent
RADICE = AQUI.parent
USCITA = RADICE / 'obj_v5' / 'nuova'
RES = RADICE.parent.parent / 'Assets' / 'Resources' / 'Models' / 'v5' / 'nuova'

# nuovo materiale: intonaco ammuffito (la texture muffa.png viene generata qui)
if 'muffa' not in MI:
    MATERIALI.append(('muffa', 'muffa', 2.4, 0.04, 0.6))
    MI['muffa'] = len(MATERIALI) - 1

# glifi in piu' per le insegne (cifre, G, punto)
ed5.FONT.update({
    'G': '01110 10001 10000 10111 10001 10001 01111', '.': '00000 00000 00000 00000 00000 01100 01100',
    '0': '01110 10001 10011 10101 11001 10001 01110', '1': '00100 01100 00100 00100 00100 00100 01110',
    '2': '01110 10001 00001 00010 00100 01000 11111', '3': '11110 00001 00001 01110 00001 00001 11110',
    '4': '00010 00110 01010 10010 11111 00010 00010', '5': '11111 10000 11110 00001 00001 10001 01110',
    '6': '01110 10000 10000 11110 10001 10001 01110', '7': '11111 00001 00010 00100 01000 01000 01000',
    '8': '01110 10001 10001 01110 10001 10001 01110', '9': '01110 10001 10001 01111 00001 00001 01110',
})

ROSSO = '#b3382d'      # facciata rosso mattone (vernice, non mattone a vista)
BIANCO = '#e6dfd0'
MARRONE = '#3a261c'    # telai, grondaie, fascia
LEGNO_INS = '#9a6a35'  # tavola delle insegne
INK = '#3b2415'
VERDE = '#2f5a3e'      # persiane verdi
FERRO = '#1c1c1e'
COPPI = '#b4573a'
COPPI_SC = '#8a4535'
LEGNO_P = '#5a3a22'      # legno scuro della pensilina e delle mensole


# ----------------------------------------------------------------------------------------------- primitive locali
def fin(w, h, **k):
    """Infisso (da edifici_v5.finestra, vetro in vista) con nome univoco per parametri; fronte +z, va istanziato con rot=180."""
    nome = 'bn_f_%d_%d_%s' % (int(w * 100), int(h * 100), '_'.join('%s%s' % (a, str(b).replace('#', '')) for a, b in sorted(k.items())))
    from geo import REG
    return REG[nome] if nome in REG else ed5.finestra(nome, w, h, **k)


def riduci_tinte(nome, tetto, proteggi=()):
    """Accorpa le tinte quasi uguali dentro lo stesso materiale (stessa texture, stessa emissione) finche' il modello flattened non ha al piu'
    `tetto` materiali Unity: ogni tinta distinta = un materiale = un renderer. Fonde sempre la coppia piu' economica (distanza RGB pesata x radice
    dell'area minore: prima i dettagli piccoli e simili, le superfici grandi tengono il loro colore); la tinta del gruppo e' la media pesata per area.
    `proteggi` = tinte da non toccare (restano e contano nel tetto). Riscrive anche le istanze figlie. Restituisce (prima, dopo)."""
    from geo import REG
    mods, pila = {}, [nome]
    while pila:
        n = pila.pop()
        if n not in mods:
            mods[n] = REG[n]
            pila += [f[0] for f in REG[n].figli]
    rgb = lambda h: tuple(int(h[i:i + 2], 16) for i in (1, 3, 5))
    area = {}
    for (mat, tinta, e, _), v, t in tutte_le_parti(nome):
        a = sum(math.sqrt(sum(c * c for c in cross(sub(v[j], v[i]), sub(v[k], v[i])))) / 2 for i, j, k in t)
        area[(mat, tinta, e)] = area.get((mat, tinta, e), 0.0) + a
    gruppi = {}   # (mat, e) -> lista di [rgb medio, peso, tinte, fisso]
    for (mat, tinta, e), a in area.items():
        gruppi.setdefault((mat, e), []).append([rgb(tinta), a + 1e-9, {tinta}, tinta in proteggi])
    prima = sum(len(g) for g in gruppi.values())
    dist = lambda p, q: 2 * (p[0] - q[0]) ** 2 + 4 * (p[1] - q[1]) ** 2 + 3 * (p[2] - q[2]) ** 2
    while sum(len(g) for g in gruppi.values()) > tetto:
        best = None
        for k, g in gruppi.items():
            for i in range(len(g)):
                for j in range(i + 1, len(g)):
                    if g[i][3] or g[j][3]:
                        continue
                    d = dist(g[i][0], g[j][0]) * math.sqrt(min(g[i][1], g[j][1]))   # i dettagli piccoli confluiscono per primi
                    if best is None or d < best[0]:
                        best = (d, k, i, j)
        if best is None:
            break
        _, k, i, j = best
        a, b = gruppi[k][i], gruppi[k].pop(j)
        w = a[1] + b[1]
        a[0] = tuple((a[0][c] * a[1] + b[0][c] * b[1]) / w for c in range(3))
        a[1], a[2] = w, a[2] | b[2]
    mappa = {}
    for (mat, e), g in gruppi.items():
        for c in g:
            nuova = '#%02x%02x%02x' % tuple(int(round(x)) for x in c[0])
            for t in c[2]:
                mappa[(mat, t, e)] = nuova
    for m in mods.values():
        nuovi = {}
        for (mat, tinta, e, tag), (v, t) in m.parti.items():
            p = nuovi.setdefault((mat, mappa.get((mat, tinta, e), tinta), e, tag), [[], []])
            off = len(p[0])
            p[0].extend(v)
            p[1].extend((a + off, b + off, c + off) for a, b, c in t)
        m.parti = nuovi
    return prima, sum(len(g) for g in gruppi.values())


def muro_z(m, mat, tinta, x0, x1, y0, y1, z0, z1, buchi=()):
    """Parete piena (spessore z0..z1) con buchi rettangolari (hx0, hx1, hy0, hy1): scatole per fasce orizzontali, senza sovrapposizioni."""
    ys = sorted({y0, y1} | {y for b in buchi for y in (b[2], b[3]) if y0 < y < y1})
    for ya, yb in zip(ys, ys[1:]):
        iv = [(x0, x1)]
        for hx0, hx1, hy0, hy1 in buchi:
            if hy0 <= ya and hy1 >= yb:
                nuovo = []
                for a, b in iv:
                    if hx1 <= a or hx0 >= b:
                        nuovo.append((a, b))
                        continue
                    if hx0 > a:
                        nuovo.append((a, hx0))
                    if hx1 < b:
                        nuovo.append((hx1, b))
                iv = nuovo
        for a, b in iv:
            m.add(mat, tinta, *caja(a, ya, z0, b, yb, z1))


def falda(m, mat, tinta, x0, x1, za, ya, zb, yb, sp):
    """Lastra inclinata: faccia alta dalla quota (za, ya) a (zb, yb), spessore verticale sp."""
    v = [(x0, ya, za), (x1, ya, za), (x1, yb, zb), (x0, yb, zb), (x0, ya - sp, za), (x1, ya - sp, za), (x1, yb - sp, zb), (x0, yb - sp, zb)]
    t = []
    for q in [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
        t += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
    m.add(mat, tinta, v, _orienta(v, t))


def estrudi(m, mat, tinta, poly_xz, y0, y1):
    """Poligono convesso in pianta (x, z) estruso da y0 a y1."""
    n = len(poly_xz)
    v = [(x, y0, z) for x, z in poly_xz] + [(x, y1, z) for x, z in poly_xz] + [(sum(p[0] for p in poly_xz) / n, y0, sum(p[1] for p in poly_xz) / n),
                                                                                  (sum(p[0] for p in poly_xz) / n, y1, sum(p[1] for p in poly_xz) / n)]
    t = []
    for i in range(n):
        j = (i + 1) % n
        t += [(i, j, n + j), (i, n + j, n + i), (i, j, 2 * n), (n + i, n + j, 2 * n + 1)]
    m.add(mat, tinta, v, _orienta(v, t))


def timpano(m, mat, tinta, x0, x1, pts_zy):
    """Triangolo (z, y) estruso lungo x da x0 a x1: frontone laterale del tetto a falde."""
    v = [(x0, y, z) for z, y in pts_zy] + [(x1, y, z) for z, y in pts_zy]
    t = [(0, 1, 2), (3, 4, 5)]
    for i in range(3):
        j = (i + 1) % 3
        t += [(i, j, 3 + j), (i, 3 + j, 3 + i)]
    m.add(mat, tinta, v, _orienta(v, t))


def catena(m, mat, tinta, pts, r, n=5):
    for a, b in zip(pts, pts[1:]):
        m.add(mat, tinta, *tubo(a, b, r, r, n))


def tetto_v(m, x0, x1, zf, zb, ye, yr, tegola, colmo, sp=0.2, fascia=MARRONE, grondaia='#5a4a40'):
    """Tetto a falde con colmo lungo x: lastre in coppi da (zf, ye) e (zb, ye) al colmo (yr), colmo in rilievo, fascia e grondaie."""
    zm = (zf + zb) / 2
    falda(m, 'tegole', tegola, x0, x1, zf, ye, zm, yr, sp)
    falda(m, 'tegole', tegola, x0, x1, zb, ye, zm, yr, sp)
    m.add('tegole', colmo, *caja(x0 - 0.02, yr - 0.03, zm - 0.14, x1 + 0.02, yr + 0.1, zm + 0.14))
    for z, s in ((zf, -1), (zb, 1)):
        m.add('legno', fascia, *caja(x0, ye - sp - 0.1, z - 0.03 if s < 0 else z, x1, ye + 0.06, z if s < 0 else z + 0.03))
        m.add('metallo', grondaia, *tubo((x0 + 0.04, ye - sp - 0.1, z + s * 0.07), (x1 - 0.04, ye - sp - 0.1, z + s * 0.07), 0.05, 0.05, 6))
    return zm


def quota_tetto(z, zf, zb, ye, yr, sp=0.2):
    """Quota della faccia inferiore del tetto in z (per posare i comignoli)."""
    zm = (zf + zb) / 2
    t = (z - zf) / (zm - zf) if z < zm else (zb - z) / (zb - zm)
    return ye + (yr - ye) * t - sp


def pluviale(m, x, z, y0, y1, tinta=MARRONE):
    m.add('metallo', tinta, *tubo((x, y0, z), (x, y1, z), 0.04, 0.04, 6))
    for y in (y0 + 0.3, (y0 + y1) / 2, y1 - 0.3):
        m.add('metallo', tinta, *caja(x - 0.05, y, z - 0.01, x + 0.05, y + 0.04, z + 0.06))   # staffe sul muro (muro a z+0.06...)


def cartello(m, righe, cx, y_top, h, larg, zf, tavola, ink, cornice=MARRONE, s=-1, interlinea=1.45, mat='legno', h2=None):
    """Tavola di legno sporgente dal piano di facciata zf verso s (-1 = verso -z) con righe di lettere in rilievo.
    righe = [testo, ...] tutte alte h (h2 = altezza della prima riga se diversa). Restituisce la quota del bordo basso."""
    n = len(righe)
    hs = [h2 if (i == 0 and h2) else h for i in range(n)]
    tot = sum(x * interlinea for x in hs) + 0.1
    y0, y1 = y_top - tot, y_top
    z_est = zf + s * 0.07
    zc0, zc1 = sorted((zf, zf + s * 0.1))
    m.add('legno', cornice, *caja(cx - larg / 2 - 0.05, y0 - 0.05, zc0, cx + larg / 2 + 0.05, y1 + 0.05, zc1))
    m.add(mat, tavola, *caja(cx - larg / 2, y0, zf + s * 0.1, cx + larg / 2, y1, zf + s * 0.115))
    y = y_top - 0.05
    sp = 0.018
    for r, t in enumerate(righe):
        y -= hs[r] * interlinea
        ed5.scritta(m, t, cx, y + hs[r] * (interlinea - 1) / 2, zf + s * 0.115 - sp if s < 0 else zf + s * 0.115, hs[r], ink, 0, sp)
    return y0


def tapparella(m, cx, y0, w, h, zf, tinta='#4a2a21', cornice=BIANCO, s=-1):
    """Finestra con tapparella chiusa (marrone) e cornice bianca in rilievo sulla facciata a zf."""
    z1 = zf + s * 0.04
    zc0, zc1 = sorted((zf, z1))
    for (a, b, c, d) in ((cx - w / 2 - 0.1, y0 - 0.1, cx - w / 2, y0 + h + 0.1), (cx + w / 2, y0 - 0.1, cx + w / 2 + 0.1, y0 + h + 0.1),
                         (cx - w / 2, y0 + h, cx + w / 2, y0 + h + 0.1), (cx - w / 2, y0 - 0.1, cx + w / 2, y0)):
        m.add('intonaco', cornice, *caja(a, b, zc0, c, d, zc1))
    m.add('legno', tinta, *caja(cx - w / 2, y0, zf + s * 0.005, cx + w / 2, y0 + h, zf + s * 0.025))
    for k in range(int(h / 0.075)):
        y = y0 + 0.02 + k * 0.075
        zz = sorted((zf + s * 0.025, zf + s * 0.04))
        m.add('legno', tinta, *obliquo(cx - w / 2, y, zz[0], cx + w / 2, y + 0.04, zz[1], 0, 0.0))
    m.add('legno', '#2a1812', *caja(cx - w / 2, y0 + h - 0.12, zf + s * 0.04, cx + w / 2, y0 + h, zf + s * 0.075))   # cassonetto della tapparella
    m.add('pietra', '#b8b2a0', *caja(cx - w / 2 - 0.14, y0 - 0.16, zf - 0.0 if s > 0 else zf - 0.13, cx + w / 2 + 0.14, y0 - 0.1, zf + 0.13 if s > 0 else zf))


def persiana_chiusa(m, cx, y0, w, h, zf, tinta=VERDE, s=-1, aperta=0.0):
    """Due ante a lamelle chiuse sul muro (s = verso l'esterno). aperta = 0..1 apre l'anta di destra a ventaglio."""
    zc = sorted((zf, zf + s * 0.045))
    for sx in (-1, 1):
        x0, x1 = (cx - w / 2, cx - 0.01) if sx < 0 else (cx + 0.01, cx + w / 2)
        m.add('legno', tinta, *caja(x0, y0, zc[0], x1, y0 + h, zc[1]))
        for k in range(int(h / 0.08)):
            y = y0 + 0.05 + k * 0.08
            zz = sorted((zf + s * 0.045, zf + s * 0.062))
            m.add('legno', tinta, *obliquo(x0 + 0.04, y, zz[0], x1 - 0.04, y + 0.05, zz[1], 0, 0.0))


def sedia(m_nome='bn_sedia'):
    """Sedia monoblocco di plastica bianca (anni 90) con braccioli; fronte +z, 0,55 x 0,95 x 0,52."""
    from geo import REG
    if m_nome in REG:
        return REG[m_nome]
    m = Mod(m_nome)
    B = '#ebe9e2'
    m.add('liscio', B, *caja(-0.22, 0.43, -0.22, 0.22, 0.47, 0.22))
    m.add('liscio', B, *caja(-0.23, 0.45, -0.23, 0.23, 0.5, -0.2))
    for sx in (-1, 1):
        m.add('liscio', B, *caja(sx * 0.22 - 0.02, 0.5, -0.2, sx * 0.22 + 0.02, 0.68, 0.18))      # bracciolo (apoggio)
        m.add('liscio', B, *caja(sx * 0.22 - 0.02, 0.45, 0.14, sx * 0.22 + 0.02, 0.68, 0.18))     # montante anteriore
        for dz in (-0.2, 0.18):   # gambe piene, svasate verso terra (r 0,035 -> 0,045)
            m.add('liscio', B, *tubo((sx * 0.2, 0.44, dz), (sx * 0.24, 0.0, dz + (0.03 if dz > 0 else -0.04)), 0.035, 0.045, 6))
    m.add('liscio', B, *caja(-0.21, 0.5, -0.24, 0.21, 0.56, -0.2))
    # schienale monoblocco: un solo pannello inclinato, con tre asole strette scure
    m.add('liscio', B, *obliquo(-0.21, 0.56, -0.27, 0.21, 0.94, -0.25, 0, -0.08))
    for x in (-0.09, 0.0, 0.09):
        zf0 = -0.25 - 0.08 * (0.66 - 0.56) / 0.38
        m.add('liscio', '#4a4843', *obliquo(x - 0.011, 0.66, zf0 - 0.002, x + 0.011, 0.84, zf0 + 0.003, 0, -0.08 * 0.18 / 0.38))
    return m


def tavolo(m_nome='bn_tavolo'):
    """Tavolino quadrato di plastica bianca con bordo rialzato e gambe svasate (0,75 x 0,72 x 0,75)."""
    from geo import REG
    if m_nome in REG:
        return REG[m_nome]
    m = Mod(m_nome)
    B = '#ecebe5'
    m.add('liscio', B, *caja(-0.375, 0.68, -0.375, 0.375, 0.71, 0.375))
    for (a, b, c, d) in ((-0.375, -0.375, 0.375, -0.34), (-0.375, 0.34, 0.375, 0.375), (-0.375, -0.34, -0.34, 0.34), (0.34, -0.34, 0.375, 0.34)):
        m.add('liscio', B, *caja(a, 0.71, b, c, 0.74, d))
    for sx in (-1, 1):
        for sz in (-1, 1):
            m.add('liscio', B, *tubo((sx * 0.3, 0.68, sz * 0.3), (sx * 0.34, 0.0, sz * 0.34), 0.04, 0.03, 6))
    return m


def vaso_pietra(m, x, z, s=1.0):
    """Vaso di pietra grezza tondo con un arbusto (in primo piano a sinistra nella foto)."""
    m.add('pietra', '#a39b86', *prisma(x, z, 0, 0.62 * s, 0.26 * s, 0.31 * s, 10))
    m.add('pietra', '#8f8872', *prisma(x, z, 0.6 * s, 0.68 * s, 0.34 * s, 0.34 * s, 10))
    m.add('terra', '#4a3a2c', *prisma(x, z, 0.66 * s, 0.7 * s, 0.28 * s, 0.28 * s, 10))
    rng = random.Random(int(x * 100))
    for i in range(6):
        m.add('erba', '#3d6a38', *esfera(x + rng.uniform(-0.15, 0.15), 0.95 * s + rng.uniform(-0.1, 0.25), z + rng.uniform(-0.15, 0.15), 0.2, 0.2, 0.2, 6, 4))


def cespuglio(m, x, z, r, h, seed=1, fiori=None):
    rng = random.Random(seed)
    m.add('terra', '#4a3a2c', *prisma(x, z, 0, 0.06, r * 0.9, r * 0.9, 8))
    for i in range(7):
        a = rng.uniform(0, 6.28)
        d = rng.uniform(0, r * 0.7)
        yy = rng.uniform(0.35, h)
        m.add('erba', rng.choice(['#3d6a38', '#2f5a30', '#4b7a3a']), *esfera(x + math.cos(a) * d, yy, z + math.sin(a) * d, 0.3 * r + 0.1, 0.28 * r + 0.1, 0.3 * r + 0.1, 7, 4))
    if fiori:
        for i in range(8):
            a = rng.uniform(0, 6.28)
            d = rng.uniform(0.1, r * 0.9)
            m.add('liscio', rng.choice(fiori), *esfera(x + math.cos(a) * d, rng.uniform(0.5, h + 0.1), z + math.sin(a) * d, 0.05, 0.05, 0.05, 5, 3))


# ----------------------------------------------------------------------------------------------- bottega
ZF = -0.4          # piano della facciata
X0, X1 = -0.4, 6.4
ZB = 11.95         # faccia esterna del muro posteriore
HS = 3.3           # solaio / marcapiano
HT = 6.6           # sommita' dei muri
YE = 6.62          # quota di gronda del tetto
YR = 8.5           # colmo
ZGF, ZGB = -1.15, 12.7   # gronde


def bottega_esterno():
    m = Mod('bottega_esterno')
    # ---- muri
    varco = (2.5, 3.57, 0.0, 2.3)
    vetrina = (4.0, 5.6, 0.9, 2.3)
    muro_z(m, 'intonaco', ROSSO, X0, X1, 0, HT, ZF, -0.02, [varco, vetrina])
    for x0, x1 in ((X0, -0.02), (6.02, X1)):
        m.add('intonaco', ROSSO, *caja(x0, 0, -0.02, x1, HT, 11.58))
    muro_z(m, 'intonaco', ROSSO, X0, X1, 0, HT, 11.58, ZB, [(1.5, 3.9, 0.0, 2.55)])   # varco posteriore: serranda del magazzino
    m.add('legno', '#7a5a38', *caja(-0.02, 3.04, -0.02, 6.02, 3.3, 11.58))           # solaio del primo piano (4 cm sopra il soffitto del guscio)
    # ---- tetto
    zm = tetto_v(m, X0, X1, ZGF, ZGB, YE, YR, COPPI_SC, '#6e3528')
    for xa, xb in ((X0, -0.02), (6.02, X1)):
        timpano(m, 'intonaco', ROSSO, xa, xb, [(ZF, HT), (ZB, HT), (zm, YR - 0.45)])
    ed4.comignolo(m, 4.9, quota_tetto(9.2, ZGF, ZGB, YE, YR) + 0.1, 9.2, 1.5)
    ed4.comignolo(m, 1.3, quota_tetto(10.2, ZGF, ZGB, YE, YR) + 0.1, 10.2, 1.3)
    # antenna televisiva sul colmo, con la sua deriva
    m.add('metallo', '#52575c', *tubo((1.0, YR, zm), (1.0, YR + 2.4, zm), 0.025, 0.02, 5))
    m.add('metallo', '#52575c', *tubo((1.0, YR + 1.7, zm - 0.7), (1.0, YR + 1.7, zm + 0.7), 0.015, 0.015, 4))
    for i in range(4):
        m.add('metallo', '#52575c', *tubo((1.0, YR + 2.4 - i * 0.18, zm - 0.5 + i * 0.05), (1.0, YR + 2.4 - i * 0.18, zm + 0.5 - i * 0.05), 0.012, 0.012, 4))
    # ---- zoccolo, marcapiano bianco, feritoie scure
    for a, b in ((X0, 2.38), (3.69, 3.94), (5.66, X1)):
        m.add('pietra', '#6f6b64', *caja(a, 0, ZF - 0.03, b, 0.25, ZF))
    m.add('intonaco', BIANCO, *caja(X0 - 0.03, 3.2, ZF - 0.07, X1 + 0.03, 3.45, ZF))
    for a, b in ((2.6, 4.0), (4.35, 5.9)):
        m.add('liscio', '#1a1210', *caja(a, 3.55, ZF - 0.012, b, 3.64, ZF + 0.02))
    # ---- porta del negozio: stipiti di legno, soglia, tendina a perline sul varco
    for a, b in ((2.38, 2.5), (3.57, 3.69)):
        m.add('legno', MARRONE, *caja(a, 0, ZF - 0.06, b, 2.42, ZF))
    m.add('legno', MARRONE, *caja(2.38, 2.3, ZF - 0.06, 3.69, 2.42, ZF))
    m.add('pietra', '#9a9484', *caja(2.5, 0, ZF, 3.57, 0.08, -0.02))
    m.add('pietra', '#9a9484', *caja(2.25, 0, ZF - 0.4, 3.82, 0.1, ZF))
    # ---- vetrina: telaio e davanzale, avvisi incollati sul vetro
    for a, b, c, d in ((3.94, 0.84, 4.0, 2.36), (5.6, 0.84, 5.66, 2.36), (3.94, 2.3, 5.66, 2.36), (4.78, 0.9, 4.82, 2.3)):
        m.add('legno', MARRONE, *caja(a, b, ZF - 0.05, c, d, ZF + 0.01))
    m.add('pietra', '#a8a290', *caja(3.9, 0.78, ZF - 0.16, 5.7, 0.9, -0.02))
    for k, (x, y, w, h, t) in enumerate(((4.15, 1.5, 0.21, 0.3, 'stampa_a'), (4.45, 1.2, 0.3, 0.21, 'stampa_b'), (5.1, 1.45, 0.21, 0.3, 'stampa_a'), (5.3, 1.1, 0.18, 0.25, 'stampa_b'))):
        m.add(t, '#efe8d0' if k % 2 == 0 else '#d6c8a0', *caja(x, y, -0.045, x + w, y + h, -0.03))
    # ---- insegne
    cartello(m, ['ALIMENTARI da ANNA', 'PRODOTTI TIPICI'], 4.15, 3.12, 0.13, 3.9, ZF, LEGNO_INS, '#f6ecd0', interlinea=1.4)
    cartello(m, ['SALUMI', 'E', 'FORMAGGI'], 5.88, 2.75, 0.13, 0.96, ZF - 0.06, LEGNO_INS, '#f6ecd0', interlinea=2.3, h2=0.14)   # ~1,0 x 1,0 m come in foto
    # targhetta del numero civico accanto alla porta laterale
    m.add('legno', '#6a3f20', *caja(1.78, 1.52, ZF - 0.05, 2.02, 1.74, ZF))
    for a, b, c_, d_, t_ in ((1.79, 1.525, 2.01, 1.735, '#ece6d4'), (1.8, 1.54, 2.0, 1.55, '#27497c'), (1.8, 1.71, 2.0, 1.72, '#27497c')):
        m.add('liscio', t_, *caja(a, b, ZF - 0.056 - (0.002 if t_ != '#ece6d4' else 0), c_, d_, ZF - 0.05))
    ed5.scritta(m, '28', 1.9, 1.56, ZF - 0.064, 0.14, '#1d3461', 0, 0.006)
    # ---- porta laterale con pensilina in coppi e mensole
    cx = 1.2
    for a, b in ((cx - 0.58, cx - 0.5), (cx + 0.5, cx + 0.58)):
        m.add('intonaco', BIANCO, *caja(a, 0, ZF - 0.05, b, 2.28, ZF))
    m.add('intonaco', BIANCO, *caja(cx - 0.58, 2.2, ZF - 0.05, cx + 0.58, 2.28, ZF))
    m.add('legno', '#2f1d14', *caja(cx - 0.5, 0, ZF - 0.03, cx + 0.5, 2.2, ZF))
    for k in range(3):
        a = cx - 0.46 + k * 0.31
        m.add('liscio', '#1d2528', *caja(a, 0.7, ZF - 0.04, a + 0.27, 2.1, ZF - 0.03))
    m.add('metallo', '#c9a227', *caja(cx + 0.36, 1.0, ZF - 0.05, cx + 0.4, 1.12, ZF - 0.03))
    m.add('pietra', '#9a9484', *caja(cx - 0.65, 0, ZF - 0.45, cx + 0.65, 0.1, ZF - 0.05))
    # pensilina larga ~3,15 m (oltre lo spigolo sinistro, sopra la casa grigia): coppi, fascia sottile in legno, intradosso chiaro, due mensole curve
    px0, px1 = -0.85, 2.3
    falda(m, 'tegole', COPPI, px0, px1, ZF, 3.1, ZF - 1.0, 2.6, 0.09)
    falda(m, 'legno', '#7a5a38', px0 + 0.02, px1 - 0.02, ZF - 0.02, 3.1 - 0.09, ZF - 0.98, 2.6 - 0.09, 0.025)   # intradosso in legno chiaro (non si vede nero)
    m.add('legno', LEGNO_P, *caja(px0 - 0.03, 2.52, ZF - 1.04, px1 + 0.03, 2.64, ZF - 1.0))                      # fascia ~12 cm
    for xx in (px0 - 0.03, px1):
        m.add('legno', LEGNO_P, *caja(xx, 2.5, ZF - 1.0, xx + 0.03, 2.9, ZF - 0.03))
    for xx in (px0 + 0.35, px1 - 0.45):   # mensole curve: due nastri concentrici di sezione piena (r 7 cm / 5 cm), aggancio al muro e alla fascia
        for rr, r in ((0.0, 0.07), (0.14, 0.05)):
            pts = [(xx, 1.92 + rr + (0.62 - rr * 0.5) * (1 - math.cos(a)), ZF - (0.97 - rr * 0.6) * math.sin(a) - 0.02) for a in [i / 8 * math.pi / 2 for i in range(9)]]
            catena(m, 'legno', LEGNO_P, pts, r, 6)
        m.add('legno', LEGNO_P, *caja(xx - 0.07, 2.5, ZF - 0.1, xx + 0.07, 2.62, ZF))   # ceppo di appoggio al muro
    # ---- piano di sopra: finestra con tapparella a sinistra
    tapparella(m, 1.2, 4.5, 0.95, 1.55, ZF)
    # ---- veranda vetrata a telaio marrone sopra la porta e la vetrina (telai 12 cm, base chiara 8 cm come il bordo bianco della foto)
    vx0, vx1, vz = 2.5, 5.95, ZF - 0.55
    FR = 0.12
    VETRO = '#1d2830'
    m.add('intonaco', ROSSO, *caja(vx0, 3.85, vz, vx1, 4.62, ZF))
    m.add('intonaco', BIANCO, *caja(vx0 - 0.03, 3.78, vz - 0.03, vx1 + 0.03, 3.86, ZF))
    m.add('liscio', '#1a1210', *caja(vx0 + 0.1, 4.7, ZF - 0.03, vx1 - 0.1, 6.2, ZF))       # fondo scuro dietro i vetri
    m.ins(fin(1.2, 1.3, persiane=VERDE, luce='#1d2a26', e=0, lamelle=False), 4.2, 4.72, ZF - 0.03, rot=180)
    for (a, b, c, d) in ((vx0, 4.62, vx1, 4.74), (vx0, 6.2, vx1, 6.34)):
        m.add('legno', MARRONE, *caja(a, b, vz - 0.02, c, d, vz + 0.06))
    for xx in (vx0, 4.19, vx1 - FR):
        m.add('legno', MARRONE, *caja(xx, 4.74, vz - 0.02, xx + FR, 6.2, vz + 0.06))
    m.add('liscio', VETRO, *caja(vx0 + FR, 4.74, vz + 0.01, 4.19, 6.2, vz + 0.03))
    m.add('liscio', VETRO, *caja(4.19 + FR, 4.74, vz + 0.01, vx1 - FR, 6.2, vz + 0.03))
    for xx, sg in ((vx0, 1), (vx1 - 0.06, -1)):
        m.add('legno', MARRONE, *caja(xx, 4.62, vz, xx + 0.06, 6.34, ZF))
        m.add('liscio', VETRO, *caja(xx + 0.015 if sg > 0 else xx + 0.025, 4.74, vz + 0.06, xx + 0.035 if sg > 0 else xx + 0.045, 6.2, ZF - 0.01))
    m.add('legno', MARRONE, *caja(vx0 - 0.03, 6.34, vz - 0.03, vx1 + 0.03, 6.44, ZF))
    # tendina di pizzo sul lato sinistro del varco del negozio (come in foto 03): tre pieghe sfalsate
    for k, (xa, xb, tn) in enumerate(((2.54, 2.74, '#e9e4d6'), (2.72, 2.92, '#ddd8c8'), (2.9, 3.04, '#e9e4d6'))):
        m.add('tessuto', tn, *caja(xa, 0.45 + 0.03 * k, -0.2 + 0.02 * k, xb, 2.25, -0.18 + 0.02 * k))
    m.add('metallo', '#4a4540', *tubo((2.52, 2.26, -0.19), (3.06, 2.26, -0.19), 0.012, 0.012, 5))
    # ---- dettagli: pluviale, macchie di umidita' (niente telecamere: anacronistiche per il 1990)
    pluviale(m, X0 + 0.12, ZF - 0.07, 0.2, YE - 0.4)
    rng = random.Random(28)
    for _ in range(9):
        x = rng.uniform(0.0, 6.2)
        y0 = rng.uniform(0.3, 2.8) if rng.random() < 0.4 else rng.uniform(3.6, 5.5)
        m.add('crosta', '#8d2e25', *caja(x, y0, ZF - 0.004, x + rng.uniform(0.04, 0.14), y0 + rng.uniform(0.5, 1.3), ZF + 0.01))
    m.add('crosta', '#8d2e25', *caja(0.0, 6.2, ZF - 0.004, 6.3, 6.6, ZF + 0.01))   # sporco sotto la gronda
    # ---- finestre sul retro
    for x, y in ((1.5, 4.5), (4.5, 4.5)):
        m.ins(fin(1.0, 1.3, persiane=VERDE, luce='#1d2a26', e=0, lamelle=False), x, y, ZB, rot=0)
    m.add('metallo', '#4a4a4a', *caja(1.45, 2.55, ZB, 3.95, 2.6, ZB + 0.3))   # pensilina di lamiera sopra il portone di scarico
    # ---- pavimento rosa davanti all'ingresso, gradino e aiuola di muratura a destra
    m.add('piastrelle', '#c58b82', *caja(1.4, 0, ZF - 2.0, 5.5, 0.035, ZF))
    m.add('intonaco', ROSSO, *caja(5.62, 0, ZF - 0.7, 6.4, 0.85, ZF))
    m.add('pietra', '#a8a290', *caja(5.58, 0.85, ZF - 0.74, 6.4, 0.92, ZF))
    m.add('terra', '#4a3a2c', *caja(5.7, 0.92, ZF - 0.66, 6.4, 0.97, ZF - 0.04))
    return m


# ----------------------------------------------------------------------------------------------- arredo davanti
def bottega_arredo():
    m = Mod('bottega_arredo')
    zf = ZF
    # Sedie separate: le gambe svasate del modello non si incastrano in una pila.
    m.ins(tavolo(), 1.85, 0, zf - 1.55, rot=8)
    # Lascia libero il varco (2.50..3.57) fino al bordo del marciapiede.
    m.ins(tavolo(), 4.77, 0, zf - 1.55, rot=-12)
    m.ins(sedia(), .94, 0, zf - 1.62, rot=190)
    m.ins(sedia(), .94, 0, zf - .73, rot=185)
    m.ins(sedia(), 5.57, 0, zf - 1.55, rot=-25)
    # vasi di fiori
    vaso_pietra(m, 0.0, zf - 0.55)
    cespuglio(m, 2.1, zf - 0.55, 0.45, 1.45, seed=3)
    ed5.vaso(m, 1.49, 0, zf - 0.5, 0.45, fiori=('#f2c21b', '#e9a81a', '#f2d21b'))
    ed5.vaso(m, .48, 0, zf - 0.45, 0.4, fiori=('#f2c21b', '#e9a81a'))
    ed5.vaso(m, 5.9, 0.97, zf - 0.35, 0.38, fiori=('#a24ab8', '#d94a9a', '#e8e4f0'))
    ed5.vaso(m, 5.55, 0.97, zf - 0.35, 0.36, fiori=('#f2d21b', '#e9a81a'))
    ed5.vaso(m, 6.0, 0, zf - 1.0, 0.65, fiori=('#d94a5a', '#f2d21b', '#e8e4f0'))
    m.add('liscio', '#d6b320', *caja(5.1, 0.97, zf - 0.55, 5.45, 1.17, zf - 0.2))            # cassetta di plastica gialla con fiori
    m.add('liscio', '#c9a21c', *caja(5.12, 1.17, zf - 0.55, 5.43, 1.2, zf - 0.2))
    cespuglio(m, 5.28, zf - 0.38, 0.25, 0.42, seed=9, fiori=('#f2d21b', '#a24ab8'))
    # tinozza blu a sinistra della porta
    m.add('gomma', '#2b5ea8', *prisma(2.15, zf - 0.95, 0, 0.5, 0.22, 0.24, 10))
    m.add('liscio', '#e8e8ee', *prisma(2.15, zf - 0.95, 0.2, 0.3, 0.234, 0.235, 10))
    # cartoni accanto all'ingresso (a destra): pila di scatole e cartoni piegati appoggiati
    C = '#b89a6a'
    m.add('cartone', C, *caja(3.8, 0, zf - 0.9, 4.45, 0.4, zf - 0.35))
    m.add('cartone', '#a98c5e', *caja(3.82, 0.4, zf - 0.85, 4.35, 0.75, zf - 0.4))
    m.add('cartone', '#c4a674', *caja(4.05, 0.75, zf - 0.8, 4.4, 1.0, zf - 0.45))
    m.add('cartone', C, *obliquo(4.5, 0, zf - 0.2, 5.0, 1.3, zf - 0.06, 0, -0.1))
    m.add('cartone', '#a98c5e', *obliquo(4.75, 0, zf - 0.28, 5.25, 1.15, zf - 0.1, 0, -0.1))
    m.add('cartone', '#c4a674', *obliquo(3.6, 0, zf - 0.3, 3.8, 0.8, zf - 0.08, 0, -0.1))
    m.add('legno', '#7a5a38', *caja(5.1, 0, zf - 0.9, 5.7, 0.14, zf - 0.3))              # bancale di legno
    m.add('cartone', C, *caja(5.2, 0.14, zf - 0.8, 5.6, 0.55, zf - 0.4))
    # cassette rosse e blu impilate
    for k, c in enumerate(('#b02a2a', '#2f5fa8')):
        m.add('liscio', c, *caja(3.7, 0.0 + k * 0.22, zf - 1.35, 4.2, 0.2 + k * 0.22, zf - 0.95))
    return m


# ----------------------------------------------------------------------------------------------- case accanto
def casa_ocra():
    """Casa a destra: ocra, balcone in ferro battuto curvo, persiane verdi. Pivot al centro della base del fronte (z=0, fronte verso -z), 7 x 9, colmo a 7,9."""
    m = Mod('casa_ocra')
    W, D, H = 7.0, 9.0, 6.4
    OC = '#d6a066'
    x0, x1 = -W / 2, W / 2
    muro_z(m, 'intonaco', OC, x0, x1, 0, H, 0, D)
    # rivestimento a lastre rettangolari di marmo/travertino chiaro (alte ~0,95 m, giunti verticali ogni 0,6 m), opache: niente pietra a opus incertum
    nl = int(round(W / 0.6))
    for k in range(nl):
        m.add('liscio', ('#d8d2c2', '#d1cbbb', '#dcd7c9')[k % 3], *caja(x0 + k * W / nl, 0, -0.03, x0 + (k + 1) * W / nl, 0.95, 0))
    for k in range(1, nl):
        m.add('liscio', '#b8b2a0', *caja(x0 + k * W / nl - 0.005, 0, -0.035, x0 + k * W / nl + 0.005, 0.95, -0.03))
    m.add('liscio', '#bdb7a5', *caja(x0, 0.95, -0.045, x1, 1.01, 0))
    m.add('intonaco', '#c99458', *caja(x0 - 0.02, 3.2, -0.05, x1 + 0.02, 3.34, 0))  # marcapiano
    zm = tetto_v(m, x0, x1, -0.55, D + 0.5, H + 0.02, H + 1.5, '#8c4a3b', '#6e3528', 0.18)
    for xa, xb in ((x0, x0 + 0.3), (x1 - 0.3, x1)):
        timpano(m, 'intonaco', OC, xa, xb, [(0, H), (D, H), (zm, H + 1.15)])
    ed4.comignolo(m, 1.6, quota_tetto(6.5, -0.55, D + 0.5, H + 0.02, H + 1.5) + 0.1, 6.5, 1.3)
    # balcone curvo in ferro battuto sul fronte
    bx, bw, p = -0.7, 3.0, 0.8
    a = bw / 2
    arco = [(bx - a * math.cos(t), -p * math.sin(t)) for t in [i / 10 * math.pi for i in range(11)]]
    estrudi(m, 'pietra', '#b8b2a0', [(bx - a - 0.05, 0.0)] + arco[1:-1] + [(bx + a + 0.05, 0.0)], 3.2, 3.34)
    yb = 3.34
    n = 22
    pts_alto, pts_basso = [], []
    for i in range(n + 1):
        t = i / n * math.pi
        px, pz = bx - a * math.cos(t), -p * math.sin(t) * 0.97
        h = 1.0 + 0.12 * math.sin(t)
        if 0 < i < n:
            m.add('metallo', FERRO, *caja(px - 0.011, yb, pz - 0.011, px + 0.011, yb + h, pz + 0.011))
        pts_alto.append((px, yb + h, pz))
        pts_basso.append((px, yb + 0.1, pz))
    catena(m, 'metallo', FERRO, pts_alto, 0.022, 5)
    catena(m, 'metallo', FERRO, pts_basso, 0.016, 4)
    # porta-finestra del balcone con persiane verdi chiuse e finestra sotto
    m.add('intonaco', '#e0d6c0', *caja(bx - 0.62, 3.34, -0.04, bx + 0.62, 5.7, 0))
    persiana_chiusa(m, bx, 3.4, 1.15, 2.2, -0.04)
    m.ins(fin(1.2, 1.3, persiane=None, luce='#1b2326', e=0, lamelle=False, telaio='#e8e2d0'), bx, 1.35, 0, rot=180)
    persiana_chiusa(m, bx, 1.2, 1.25, 1.45, -0.19)
    # finestra a destra al piano di sopra e porta con pensilina in basso a destra
    m.add('intonaco', '#e0d6c0', *caja(2.2 - 0.62, 3.85, -0.045, 2.2 + 0.62, 5.5, 0))
    m.add('pietra', '#b8b2a0', *caja(2.2 - 0.65, 3.78, -0.2, 2.2 + 0.65, 3.85, 0))
    persiana_chiusa(m, 2.2, 3.9, 1.1, 1.5, -0.06)
    cx = 2.3
    m.add('legno', '#c9a85a', *caja(cx - 0.5, 0, -0.05, cx + 0.5, 2.2, 0))
    for k in range(5):
        m.add('metallo', '#3a3228', *caja(cx - 0.42 + k * 0.21, 0.1, -0.07, cx - 0.4 + k * 0.21, 2.1, -0.05))
    m.add('pietra', '#9a9484', *caja(cx - 0.6, 0, -0.35, cx + 0.6, 0.1, -0.05))
    falda(m, 'tegole', '#b5593b', cx - 0.9, cx + 0.9, 0, 2.95, -1.0, 2.5, 0.08)
    m.add('legno', '#7a3f2a', *caja(cx - 0.93, 2.3, -1.04, cx + 0.93, 2.56, -1.0))
    m.add('liscio', '#e6e0d0', *caja(cx + 0.68, 1.5, -0.04, cx + 0.8, 1.62, 0))
    pluviale(m, x1 - 0.1, -0.08, 0.2, H - 0.1)
    m.add('crosta', '#b88652', *caja(-3.4, 5.9, -0.004, 3.4, 6.4, 0.01))
    return m


def casa_grigia():
    """Casa a sinistra: intonaco grigio ammuffito (texture muffa), balcone con ringhiera dritta, porte scure, pluviale. 7 x 9, colmo a 6,7, un po' piu' bassa della bottega."""
    m = Mod('casa_grigia')
    W, D, H = 7.0, 9.0, 5.5
    G = '#b9b7ad'
    x0, x1 = -W / 2, W / 2
    muro_z(m, 'muffa', G, x0, x1, 0, H, 0, D)
    m.add('cemento', '#8d8a82', *caja(x0, 0, -0.04, x1, 0.5, 0))
    # gronda larga in cemento (la lastra sporgente, annerita)
    m.add('muffa', '#8f8d84', *caja(x0 - 0.05, H - 0.08, -0.85, x1 + 0.02, H + 0.28, 0.05))
    zm = tetto_v(m, x0 - 0.02, x1, -0.85, D + 0.4, H + 0.28, H + 1.5, '#946052', '#7a4a3e', 0.16, fascia='#6a5a50')
    for xa, xb in ((x0, x0 + 0.3), (x1 - 0.3, x1)):
        timpano(m, 'muffa', G, xa, xb, [(0, H + 0.28), (D, H + 0.28), (zm, H + 1.35)])
    ed4.comignolo(m, -1.2, quota_tetto(6.0, -0.85, D + 0.4, H + 0.28, H + 1.5) + 0.1, 6.0, 1.3)
    # balcone con ringhiera di ferro dritta, sul lato sinistro del primo piano
    bx0, bx1, bp = -3.3, -0.4, 0.95
    m.add('cemento', '#a4a29a', *caja(bx0, 2.9, -bp, bx1, 3.1, 0))
    yb = 3.1
    for i in range(int((bx1 - bx0) / 0.14) + 1):
        x = bx0 + 0.02 + i * (bx1 - bx0 - 0.04) / int((bx1 - bx0) / 0.14)
        m.add('metallo', FERRO, *caja(x - 0.012, yb, -bp + 0.03, x + 0.012, yb + 1.0, -bp + 0.056))
    for sx in (bx0 + 0.03, bx1 - 0.03):
        m.add('metallo', FERRO, *caja(sx - 0.012, yb, -bp + 0.03, sx + 0.012, yb + 1.0, -0.0))
    m.add('metallo', FERRO, *caja(bx0, yb + 1.0, -bp + 0.02, bx1, yb + 1.05, -bp + 0.06))
    m.add('metallo', FERRO, *caja(bx0, yb + 0.1, -bp + 0.02, bx1, yb + 0.13, -bp + 0.06))
    m.add('metallo', FERRO, *caja(bx0, yb + 1.0, -bp + 0.02, bx0 + 0.04, yb + 1.05, 0))
    m.add('metallo', FERRO, *caja(bx1 - 0.04, yb + 1.0, -bp + 0.02, bx1, yb + 1.05, 0))
    # porta-finestra verde (persiana) sul balcone e finestra bianca a destra
    persiana_chiusa(m, -2.7, 3.15, 1.0, 2.15, -0.04, tinta='#3d6a4a')
    m.add('intonaco', '#d8d2bf', *caja(-2.2, 3.15, -0.04, -1.45, 5.2, 0))
    m.add('vetro', '#242d31', *caja(-2.14, 3.3, -0.06, -1.51, 5.05, -0.04))
    m.add('legno', '#d8d2bf', *caja(-1.84, 3.3, -0.07, -1.8, 5.05, -0.04))
    m.add('pietra', '#a4a29a', *caja(-2.3, 3.07, -0.2, -1.35, 3.15, 0))
    m.ins(fin(0.8, 1.35, persiane='#3d6a4a', luce='#222a2e', e=0, lamelle=True, telaio='#d8d2bf'), 1.8, 3.4, 0, rot=180)
    # piano terra: due ingressi scuri, uno con grata di ferro; assi e cartone appoggiati
    m.add('liscio', '#1a1614', *caja(-1.5, 0, -0.05, -0.7, 2.15, 0))
    m.add('liscio', '#241e1b', *caja(0.1, 0, -0.05, 0.95, 2.15, 0))
    for k in range(5):
        m.add('metallo', FERRO, *caja(0.17 + k * 0.17, 0.05, -0.08, 0.19 + k * 0.17, 2.1, -0.05))
    m.add('legno', '#8a5a3a', *caja(-0.65, 0, -0.45, -0.1, 1.65, -0.38))   # pannello di legno appoggiato al muro
    m.add('legno', '#6a5a48', *caja(-1.5, 0, -0.5, -0.5, 0.12, -0.15))    # bancale
    m.add('cartone', '#9a8a68', *caja(-1.45, 0.12, -0.45, -0.95, 0.5, -0.2))
    m.add('pietra', '#a4a29a', *caja(-1.6, 0, -0.1, 1.05, 0.06, 0.0))
    pluviale(m, x1 - 0.12, -0.9 + 0.82, 0.2, H + 0.05, tinta='#3a3836')
    # colature e macchie nere sotto la gronda e agli spigoli (oltre alla texture)
    rng = random.Random(7)
    for _ in range(7):
        x = rng.uniform(x0 + 0.2, x1 - 0.3)
        m.add('crosta', '#4a4a3e', *caja(x, rng.uniform(1.0, 3.0), -0.004, x + rng.uniform(0.05, 0.2), rng.uniform(3.3, H - 0.2), 0.01))
    return m


# ----------------------------------------------------------------------------------------------- scrittura
def scrivi_specchiato(nome, cartella):
    """.obj compatto (un solo oggetto, un submesh per materiale, vertici saldati a 1 cm, UV per asse dominante).
    Specchia x (x_obj = -x_unity) e rigira i triangoli: Unity importa specchiando x e restituisce esattamente la geometria costruita."""
    mtl, usati, facce, vi, vv, vts, vtv = [], set(), {}, {}, [], {}, []
    for key, v, t in tutte_le_parti(nome):
        mat, tinta, e, tag = key
        mn, gen, sc, _, _ = MATERIALI[mat]
        nm = '{}_{}{}'.format(mn, tinta[1:], '_e' if e else '')
        if nm not in usati:
            usati.add(nm)
            kd = ' '.join('{:.3f}'.format(int(tinta[i:i + 2], 16) / 255) for i in (1, 3, 5))
            mtl += ['newmtl ' + nm, 'Kd ' + kd]
            if gen != 'liscio':
                mtl.append('map_Kd texture/{}.png'.format(gen))
            if e:
                mtl.append('Ke ' + kd)
        righe = facce.setdefault(nm, [])
        v = [(-x, y, z) for x, y, z in v]
        for a, b, c in t:
            A, B, C = v[a], v[c], v[b]
            n = cross(sub(B, A), sub(C, A))
            if max(abs(q) for q in n) < 1e-12:
                continue
            ax = max(range(3), key=lambda i: abs(n[i]))
            f = []
            for p in (A, B, C):
                q = tuple(round(x, 2) for x in p)
                if q not in vi:
                    vi[q] = len(vv) + 1
                    vv.append(q)
                uv = (p[2], p[1]) if ax == 0 else (p[0], p[2]) if ax == 1 else (p[0], p[1])
                u = (round(uv[0] / sc, 3), round(uv[1] / sc, 3))
                if u not in vts:
                    vts[u] = len(vtv) + 1
                    vtv.append(u)
                f.append('{}/{}'.format(vi[q], vts[u]))
            righe.append('f ' + ' '.join(f))
    testa = ['# {} - v5 nuova, 1 unita = 1 metro, coordinate locali del negozio (si posa con identita)'.format(nome), 'mtllib {}.mtl'.format(nome), 'o ' + nome]
    testa += ['v {:g} {:g} {:g}'.format(*p) for p in vv] + ['vt {:g} {:g}'.format(*u) for u in vtv]
    for nm, fs in facce.items():
        testa += ['usemtl ' + nm] + fs
    (cartella / (nome + '.obj')).write_text('\n'.join(testa) + '\n')
    (cartella / (nome + '.mtl')).write_text('\n'.join(mtl) + '\n')


def texture_muffa(dest):
    """Intonaco con macchie di umidita': bianco sporco con aloni grigio-verdi, risalita dal basso e colate scure. Piastrellabile."""
    from PIL import Image, ImageDraw, ImageFilter
    n = 512
    rng = random.Random(11)
    base = Image.new('L', (n, n), 238)
    d = ImageDraw.Draw(base)
    for _ in range(380):   # granulosita' dell'intonaco
        x, y, r = rng.randrange(n), rng.randrange(n), rng.randrange(1, 4)
        c = rng.randrange(205, 245)
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                d.ellipse((x + ox - r, y + oy - r, x + ox + r, y + oy + r), fill=c)
    macchie = Image.new('L', (n, n), 255)
    dm = ImageDraw.Draw(macchie)
    for _ in range(26):    # aloni di umidita'
        x, y = rng.randrange(n), rng.randrange(n)
        rx, ry = rng.randrange(25, 90), rng.randrange(40, 160)
        c = rng.randrange(110, 190)
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                dm.ellipse((x + ox - rx, y + oy - ry, x + ox + rx, y + oy + ry), fill=c)
    for _ in range(18):    # colate verticali scure
        x, y = rng.randrange(n), rng.randrange(n)
        w, l = rng.randrange(3, 10), rng.randrange(120, 380)
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                dm.rectangle((x + ox, y + oy, x + ox + w, y + oy + l), fill=rng.randrange(95, 150))
    tile = Image.new('L', (3 * n, 3 * n))
    for i in range(3):
        for j in range(3):
            tile.paste(macchie, (i * n, j * n))
    macchie = tile.filter(ImageFilter.GaussianBlur(9)).crop((n, n, 2 * n, 2 * n))
    out = Image.new('RGB', (n, n))
    px_b, px_m, po = base.load(), macchie.load(), out.load()
    for y in range(n):
        for x in range(n):
            b, k = px_b[x, y], px_m[x, y] / 255
            r = b * (0.55 + 0.45 * k)
            g = b * (0.62 + 0.38 * k)
            bl = b * (0.52 + 0.4 * k)
            po[x, y] = (int(r), int(g), int(bl))
    out.save(dest)


def main():
    USCITA.mkdir(parents=True, exist_ok=True)
    nomi = ['bottega_esterno', 'bottega_arredo', 'casa_ocra', 'casa_grigia']
    for f in (bottega_esterno, bottega_arredo, casa_ocra, casa_grigia):
        f()
    tex = USCITA / 'texture'
    tex.mkdir(exist_ok=True)
    TETTO = {'bottega_esterno': 19, 'bottega_arredo': 19, 'casa_ocra': 19, 'casa_grigia': 19}   # materiali Unity (= renderer) per modello
    for n in nomi:
        prima, dopo = riduci_tinte(n, TETTO[n], proteggi=(VERDE, MARRONE, '#f6ecd0'))
        print('{:18s} tinte {} -> {}'.format(n, prima, dopo))
        scrivi_specchiato(n, USCITA)
    usate = set()
    for n in nomi:
        usate |= {r.split('/')[-1] for r in (USCITA / (n + '.mtl')).read_text().split() if r.startswith('texture/')}
    for t in sorted(usate):
        if t == 'muffa.png':
            texture_muffa(tex / t)
        else:
            shutil.copy(RADICE / 'obj_v4' / 'texture' / t, tex / t)
    RES.mkdir(parents=True, exist_ok=True)
    (RES / 'texture').mkdir(exist_ok=True)
    for n in nomi:
        for ext in ('.obj', '.mtl'):
            shutil.copy(USCITA / (n + ext), RES / (n + ext))
    for t in usate:
        shutil.copy(tex / t, RES / 'texture' / t)
    for n in nomi:
        print('{:18s} {:6d} tri'.format(n, conta_tri(n)))
    print('texture:', ', '.join(sorted(usate)))


if __name__ == '__main__':
    main()
