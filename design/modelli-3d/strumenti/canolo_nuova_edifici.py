#!/usr/bin/env python3
"""v5: gli EDIFICI del resto di Canolo Nuova: un .obj per edificio (estruso sulla sagoma OSM vera) + edifici.json con la posa.

Dopo la generazione: blender_rifinitura.py (pulizia, normali, controlli, copia in Assets) e blender_render.py (contact sheet); vedi i loro docstring.
Uso: python3 canolo_nuova_edifici.py [--solo b05 b36a] [--controlla]
  -> design/modelli-3d/obj_v5/nuova/edifici/{b<id>.obj,.mtl, b<id>_l1.obj (LOD 1), texture/, edifici.json}
  -> copia in Assets/Resources/Models/v5/nuova/edifici (senza .meta: li crea l'editor) e le texture mancanti in .../nuova/texture
Dati: design/paese_canolo_nuova/paese_export/dati_osm/r_edifici_vicini.geojson (61 sagome; NON hanno id OSM: l'id e' l'indice
nel file, 'b05' = sesta feature; il seed della varieta' e' il crc32 della prima coordinata, quindi stabile anche se l'ordine cambia).

Stile = viale_europa_nuova.py / bottega_nuova.py (v5, anni 90, usurato): intonaci ocra/salmone/grigio/rosso/bianco sporco con macchie di umidita',
tetti in coppi con grondaie e pluviali, balconi con ringhiere in ferro, persiane verdi/marrone (alcune chiuse), pensiline in coppi con mensole,
civici. Riusa geo.py, edifici_v4/v5, canolo_v4.obb, canolo_v5.scrivi, viale_europa_nuova (falda, coppi, hexa), bottega_nuova (muffa).

Convenzioni IDENTICHE a canolo_v5.py (vedi la sua docstring): pivot = centro dell'OBB della sagoma a quota 0, modello Python con il fronte che
guarda +z, file scritto ruotato di 180 gradi (importatore Unity: x_unity = -x_obj). In Unity il modello risulta (a, y, -b) con a lungo il fronte
e b lungo la normale del fronte; yaw Unity = -r (r = 'r' del json, gradi); posizione Unity = (cx + TX, quota, TZ - cz), cioe' lo stesso
OSM -> Unity di Canolo.cs. Il fronte (b+) guarda la strada piu' vicina. Le mura scendono a y = -1 per coprire il dislivello del Terrain.
"""
import json
import math
import random
import shutil
import sys
import zlib
from pathlib import Path

import bottega_nuova  # noqa: F401  (registra il materiale 'muffa' e le cifre del font)
import canolo_v4 as cn
import canolo_v5 as c5
import canolo_geo as cg
import edifici_v5 as ed5  # noqa: F401
from edifici_v4 import comignolo
from edifici_v5 import piatta
from geo import MATERIALI, MI, REG, Mod, _orienta, caja, conta_tri, cross, dot, piano, sub, tubo, prisma
from viale_europa_nuova import falda, hexa

# intonaco degli edifici: texture quasi uniforme (macchie localizzate, tiling 4.5 m) al posto di 'intonaco' (nuvole che si ripetono ogni 1.4 m)
MATERIALI.append(('intonaco_edif', 'intonaco_edif', 4.5, 0.04, 0.3))
MI['intonaco_edif'] = len(MATERIALI) - 1
# intonaco senza macchie tonde, tiling 9 m: tutto tranne le case del centro (che restano su intonaco_edif)
MATERIALI.append(('intonaco_largo', 'intonaco_largo', 9.0, 0.04, 0.3))
MI['intonaco_largo'] = len(MATERIALI) - 1
CENTRO = (-62, -100, 58, 14)   # zona Unity intoccabile (xmin, zmin, xmax, zmax)
INTONACO = 'intonaco_edif'     # materiale in cui snap_palette fa confluire gli intonaci

AQUI = Path(__file__).resolve().parent
RADICE = AQUI.parent
DATI = RADICE.parent / 'paese_canolo_nuova' / 'paese_export' / 'dati_osm'
USCITA = RADICE / 'obj_v5' / 'nuova' / 'edifici'
UNITY = RADICE.parent.parent / 'Assets' / 'Resources' / 'Models' / 'v5' / 'nuova'
TEX_SRC = RADICE / 'obj_v5' / 'nuova' / 'texture'
ROT = (math.pi, 1.0, 0.0, 0.0, 0.0)
LAT0, LON0 = 38.332, 16.159556
BUDGET = 5800
FH = 3.0        # altezza di un piano
FONDO = -1.0    # le mura scendono sotto il suolo

INTONACI = [('ocra', '#cdae6c'), ('salmone', '#d29582'), ('grigio', '#aaa79b'), ('rosso', '#a85a4a'), ('bianco', '#d8d2c2'),
            ('giallo', '#d6bd74'), ('rosa', '#c99a8e')]
PERSIANE = ['#2f5b3a', '#4a3326', '#2f5b3a', '#3d2a20']
PORTE = ['#5a3d2b', '#3d2a20', '#2f4a3a', '#4a3326']
FERRI = ['#2b2d2f', '#2d4a3a', '#1c1c1e']
COPPI = ['#a9553a', '#b8654a', '#94472f', '#9c5c44']
ZOCCOLI = ['#85807a', '#8d867a', '#7a766e']

# Palette condivisa: ogni tinta distinta = un materiale = un renderer in Unity (R1 N1). Prima del salvataggio ogni tinta va alla piu' vicina.
PALETTE = {
    'intonaco_edif': [c for _, c in INTONACI] + ['#76746c'],          # 7 intonaci + 'sporco' (colate, umidita'): 8
    'intonaco': [c for _, c in INTONACI] + ['#76746c'],
    'intonaco_largo': [c for _, c in INTONACI] + ['#76746c'],
    'metallo': ['#1c1c1e', '#2d4a3a', '#3a2c26', '#5a5e62', '#8a8d8f', '#c9a227'],
    'legno': ['#2a1d16', '#4a3326', '#5a3d2b', '#704c35', '#2f5b3a', '#d9d0b8'],
    'tegole': ['#94472f', '#a9553a', '#b8654a', '#7a5a4a'],
    'pietra': ['#85807a', '#9a9484', '#b8b2a0'],
    'cemento': ['#6f6e69', '#8d8a82'],
    'vetro': ['#14181b', '#2a3238', '#e8d2a0'],
    'tessuto': ['#b59a6a'],
    'mattone': ['#a35d46'],
}
SPORCO = '#76746c'
_SNAPPATI = set()


def _vicino(tinta, pal):
    c = [int(tinta[i:i + 2], 16) for i in (1, 3, 5)]
    return min(pal, key=lambda q: sum((a - int(q[i:i + 2], 16)) ** 2 for a, i in zip(c, (1, 3, 5))))


def snap_palette():
    """Riporta alla palette le tinte dei modelli registrati e non ancora trattati (accorpa le parti con la stessa chiave)."""
    inv = {i: n for n, i in MI.items()}
    for nm, m in list(REG.items()):
        if nm in _SNAPPATI:
            continue
        _SNAPPATI.add(nm)
        nuove = {}
        for (mat, tinta, e, tag), (v, t) in m.parti.items():
            if inv.get(mat) in ('intonaco', 'intonaco_edif'):
                mat = MI[INTONACO]
            pal = PALETTE.get(inv.get(mat))
            if pal and not e:
                tinta = _vicino(tinta, pal)
            d = nuove.setdefault((mat, tinta, e, tag), [[], []])
            off = len(d[0])
            d[0].extend(v)
            d[1].extend((a + off, b + off, c + off) for a, b, c in t)
        m.parti = nuove


def texture_intonaco_edif():
    """512 px senza giunture: base chiara quasi uniforme, grana fine, 3 aloni larghi appena visibili, 5 colature verticali (niente nuvole che si ripetono)."""
    from PIL import Image, ImageChops, ImageDraw, ImageFilter
    N = 512
    rng = random.Random(1990)

    def blur_wrap(im, r):
        big = Image.new('L', (3 * N, 3 * N))
        for a in range(3):
            for b in range(3):
                big.paste(im, (a * N, b * N))
        return big.filter(ImageFilter.GaussianBlur(r)).crop((N, N, 2 * N, 2 * N))

    grana = Image.effect_noise((N, N), 18).point(lambda v: 128 + (v - 128) // 6)
    nube = blur_wrap(Image.effect_noise((N, N), 60), 22).point(lambda v: 128 + (v - 128) * 2)
    base = ImageChops.add(Image.new('L', (N, N), 244), grana, 1.0, -128)
    base = ImageChops.add(base, nube, 1.0, -128)
    mac = Image.new('L', (N, N), 0)
    d = ImageDraw.Draw(mac)
    for _ in range(3):                                      # aloni larghi (umidita')
        x, y, r = rng.randrange(N), rng.randrange(N), rng.randrange(70, 120)
        for dx in (-N, 0, N):
            for dy in (-N, 0, N):
                d.ellipse((x + dx - r, y + dy - r * 0.8, x + dx + r, y + dy + r * 0.8), fill=26)
    mac = blur_wrap(mac, 28)
    col = Image.new('L', (N, N), 0)
    d = ImageDraw.Draw(col)
    for _ in range(5):                                      # colature
        x, y, w, h = rng.randrange(N), rng.randrange(N), rng.randrange(5, 12), rng.randrange(120, 260)
        for dy in (-N, 0):
            d.rectangle((x, y + dy, x + w, y + dy + h), fill=22)
    mac = ImageChops.add(mac, blur_wrap(col, 6))
    base = ImageChops.subtract(base, mac)
    TEX_SRC.mkdir(parents=True, exist_ok=True)
    Image.merge('RGB', (base, base.point(lambda v: v - 1), base.point(lambda v: v - 4))).save(TEX_SRC / 'intonaco_edif.png')


def texture_intonaco_largo():
    """1024 px senza giunture (9 m): rumore a tre scale poco contrastato e colature sottili; nessuna macchia riconoscibile, quindi non si vede il passo."""
    from PIL import Image, ImageChops, ImageDraw, ImageFilter
    N = 1024
    rng = random.Random(1991)

    def rumore(celle, ampiezza):   # rumore di valore: griglia piccola ripetuta 3x3, ingrandita, ritaglio centrale
        g = Image.frombytes('L', (celle, celle), rng.randbytes(celle * celle))
        big = Image.new('L', (3 * celle, 3 * celle))
        for i in range(3):
            for j in range(3):
                big.paste(g, (i * celle, j * celle))
        im = big.resize((3 * N, 3 * N), Image.BICUBIC).crop((N, N, 2 * N, 2 * N))
        return im.point(lambda v: 128 + round((v - 128) * ampiezza / 256))

    def blur_wrap(im, r):
        big = Image.new('L', (3 * N, 3 * N))
        for i in range(3):
            for j in range(3):
                big.paste(im, (i * N, j * N))
        return big.filter(ImageFilter.GaussianBlur(r)).crop((N, N, 2 * N, 2 * N))

    base = Image.new('L', (N, N), 241)
    for celle, amp in ((7, 14), (23, 10), (90, 8), (512, 14)):
        base = ImageChops.add(base, rumore(celle, amp), 1.0, -128)
    col = Image.new('L', (N, N), 0)
    d = ImageDraw.Draw(col)
    for _ in range(45):
        x, y, w, h = rng.randrange(N), rng.randrange(N), rng.randrange(2, 9), rng.randrange(40, 280)
        for dy in (-N, 0):
            d.rectangle((x, y + dy, x + w, y + dy + h), fill=rng.randrange(5, 14))
    base = ImageChops.subtract(base, blur_wrap(col, 4))
    TEX_SRC.mkdir(parents=True, exist_ok=True)
    Image.merge('RGB', (base, base.point(lambda v: max(0, v - 1)), base.point(lambda v: max(0, v - 4)))).save(TEX_SRC / 'intonaco_largo.png')


def intonaco_largo(obj):
    """Passa un .obj gia' generato (e il suo .mtl) da intonaco_edif a intonaco_largo, riscalando solo le UV delle sue facce. Geometria invariata."""
    k = MATERIALI[MI['intonaco_edif']][2] / MATERIALI[MI['intonaco_largo']][2]
    righe = obj.read_text().split('\n')
    vt = [l for l in righe if l.startswith('vt ')]
    nuove, visti, mat = [], {}, ''
    for i, l in enumerate(righe):
        if l.startswith('usemtl '):
            mat = l[7:]
            righe[i] = l.replace('intonaco_edif_', 'intonaco_largo_')
        elif l.startswith('f ') and mat.startswith('intonaco_edif_'):
            f = []
            for c in l.split()[1:]:
                p = c.split('/')
                if p[1] not in visti:
                    u, v = vt[int(p[1]) - 1].split()[1:]
                    nuove.append('vt {:g} {:g}'.format(round(float(u) * k, 3), round(float(v) * k, 3)))
                    visti[p[1]] = str(len(vt) + len(nuove))
                p[1] = visti[p[1]]
                f.append('/'.join(p))
            righe[i] = 'f ' + ' '.join(f)
    if not nuove:
        return
    ultima = max(i for i, l in enumerate(righe) if l.startswith('vt '))
    righe[ultima + 1:ultima + 1] = nuove
    obj.write_text('\n'.join(righe))
    mtl = obj.with_suffix('.mtl')
    mtl.write_text(mtl.read_text().replace('intonaco_edif', 'intonaco_largo'))


def in_centro(x, z):
    return CENTRO[0] <= x <= CENTRO[2] and CENTRO[1] <= z <= CENTRO[3]


def sposta_uv(path, seed):
    """Sfasa tutte le UV di un .obj di (ox, oy) in [0, 1) dal seed: due edifici con la stessa parete non mostrano la stessa texture."""
    r = random.Random(seed)
    ox, oy = r.random(), r.random()
    righe = path.read_text().split('\n')
    for i, l in enumerate(righe):
        if l.startswith('vt '):
            _, u, v = l.split()
            righe[i] = 'vt {:g} {:g}'.format(round(float(u) + ox, 3), round(float(v) + oy, 3))
    path.write_text('\n'.join(righe))


KX_L, KZ_L = 111320 * math.cos(math.radians(LAT0)), 110574


def a_unity_L(x, z):
    """Punto del frame LEGGIMI (x est, z nord) -> Unity (x, z), via lon/lat e la trasformazione di canolo_v5/canolo_nuova."""
    return c5.a_unity(*cg.proietta(LAT0 + z / KZ_L, LON0 + x / KX_L))


def a_unity_P(x, z):
    """Punto del frame Python (x est, z sud) -> Unity."""
    return a_unity_L(x, -z)


def xz(c):
    """lon/lat -> frame 'Python' dei modelli: come il LEGGIMI (stessa origine, x est) ma con z a SUD, come canolo_v5 (altrimenti i modelli escono specchiati)."""
    return ((c[0] - LON0) * KX_L, -(c[1] - LAT0) * KZ_L)


# --------------------------------------------------------------------------- geometria 2D
def area_s(p):
    return sum(p[i][0] * p[(i + 1) % len(p)][1] - p[(i + 1) % len(p)][0] * p[i][1] for i in range(len(p))) / 2


def dentro(pt, poly):
    r = False
    for i in range(len(poly)):
        (x1, z1), (x2, z2) = poly[i], poly[(i + 1) % len(poly)]
        if (z1 > pt[1]) != (z2 > pt[1]) and pt[0] < (x2 - x1) * (pt[1] - z1) / (z2 - z1) + x1:
            r = not r
    return r


def pulisci(p, eps=0.15):
    out = []
    for q in p:
        if not out or math.hypot(q[0] - out[-1][0], q[1] - out[-1][1]) > eps:
            out.append(q)
    if len(out) > 1 and math.hypot(out[0][0] - out[-1][0], out[0][1] - out[-1][1]) <= eps:
        out.pop()
    return out


def clip(poly, o, d, t0, t1):
    """Sutherland-Hodgman: tiene la parte con t0 <= (P-o).d <= t1."""
    def lato(p, ge, t):
        out = []
        for i in range(len(p)):
            a, b = p[i], p[(i + 1) % len(p)]
            fa = ((a[0] - o[0]) * d[0] + (a[1] - o[1]) * d[1] - t) * (1 if ge else -1)
            fb = ((b[0] - o[0]) * d[0] + (b[1] - o[1]) * d[1] - t) * (1 if ge else -1)
            if fa >= 0:
                out.append(a)
            if (fa >= 0) != (fb >= 0):
                k = fa / (fa - fb)
                out.append((a[0] + (b[0] - a[0]) * k, a[1] + (b[1] - a[1]) * k))
        return out
    return pulisci(lato(lato(poly, True, t0), False, t1), 0.05)


def orecchie(poly):
    """Triangolazione a orecchie di un poligono semplice CCW (indici)."""
    def c2(o, a, b):
        return (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])

    def in_tri(p, a, b, c):
        return c2(a, b, p) > 1e-9 and c2(b, c, p) > 1e-9 and c2(c, a, p) > 1e-9
    idx, tris, guard = list(range(len(poly))), [], 0
    while len(idx) > 3 and guard < 500:
        guard += 1
        for k in range(len(idx)):
            i0, i1, i2 = idx[k - 1], idx[k], idx[(k + 1) % len(idx)]
            a, b, c = poly[i0], poly[i1], poly[i2]
            if c2(a, b, c) <= 1e-9:
                continue
            if any(in_tri(poly[j], a, b, c) for j in idx if j not in (i0, i1, i2)):
                continue
            tris.append((i0, i1, i2))
            idx.pop(k)
            break
        else:
            break
    if len(idx) == 3:
        tris.append(tuple(idx))
    return tris


def rettangoli(poly, tol=0.8):
    """Decomposizione a fette lungo a (poligono nel frame locale, ~allineato agli assi): lista di (a0, a1, b0, b1)."""
    xs = sorted(p[0] for p in poly)
    cl = [xs[0]]
    for x in xs[1:]:
        if x - cl[-1] > tol:
            cl.append(x)
    fette = []
    for i in range(len(cl) - 1):
        a0, a1 = cl[i], cl[i + 1]
        am = (a0 + a1) / 2
        zs = []
        for k in range(len(poly)):
            p, q = poly[k], poly[(k + 1) % len(poly)]
            if (p[0] <= am) != (q[0] <= am):
                zs.append(p[1] + (am - p[0]) / (q[0] - p[0]) * (q[1] - p[1]))
        zs.sort()
        for j in range(0, len(zs) - 1, 2):
            fette.append([a0, a1, zs[j], zs[j + 1]])
    uniti = []
    for s in fette:
        for r in uniti:
            if abs(r[1] - s[0]) < 1e-6 and abs(r[2] - s[2]) < tol and abs(r[3] - s[3]) < tol:
                r[1] = s[1]
                r[2], r[3] = min(r[2], s[2]), max(r[3], s[3])
                break
        else:
            uniti.append(s)
    return [tuple(r) for r in uniti if (r[1] - r[0]) * (r[3] - r[2]) >= 6 and min(r[1] - r[0], r[3] - r[2]) >= 1.8]


def offset_quad(Q, ds):
    """Sposta ogni lato i (Q[i]->Q[i+1], CCW) verso fuori di ds[i] e rifa' gli incroci."""
    n = len(Q)
    rette = []
    for i in range(n):
        p, q = Q[i], Q[(i + 1) % n]
        L = math.hypot(q[0] - p[0], q[1] - p[1]) or 1
        t = ((q[0] - p[0]) / L, (q[1] - p[1]) / L)
        nm = (t[1], -t[0])
        rette.append(((p[0] + nm[0] * ds[i], p[1] + nm[1] * ds[i]), t, nm))
    out = []
    for i in range(n):
        (p0, t0, n0), (p1, t1, n1) = rette[i - 1], rette[i]
        den = t0[0] * t1[1] - t0[1] * t1[0]
        if abs(den) < 1e-6:
            out.append((Q[i][0] + n0[0] * ds[i - 1], Q[i][1] + n0[1] * ds[i - 1]))
            continue
        k = ((p1[0] - p0[0]) * t1[1] - (p1[1] - p0[1]) * t1[0]) / den
        out.append((p0[0] + t0[0] * k, p0[1] + t0[1] * k))
    return out


def lerp(a, b, t):
    return tuple(a[i] + (b[i] - a[i]) * t for i in range(len(a)))


def scuro(tinta, k=0.72):
    return '#%02x%02x%02x' % tuple(int(int(tinta[i:i + 2], 16) * k) for i in (1, 3, 5))


# --------------------------------------------------------------------------- sotto-modelli (istanze, davanti al muro: z >= 0)
def nome(*parti):
    return '_'.join(str(p).replace('#', '') for p in parti)


def sm_finestra(w, h, pers, telaio, luce, e, chiusa, det, tenda=None):
    n = 'nf_' + nome(int(w * 100), int(h * 100), pers or 'x', telaio, luce, e, int(chiusa), det, tenda or 'x')
    if n in REG:
        return REG[n]
    m = Mod(n)
    if det >= 3:
        # LOD1: niente piani. Cassa in rilievo (telaio o persiane chiuse), vetro rientrato nella cassa, montante; da lontano legge come finestra vera
        if chiusa and pers:
            m.add('legno', pers, *caja(-w / 2 - 0.1, -0.05, 0.0, w / 2 + 0.1, h + 0.05, 0.07))
            m.add('legno', '#2a1d16', *caja(-0.015, 0.0, 0.07, 0.015, h, 0.08))
        else:
            m.add('legno', telaio, *caja(-w / 2 - 0.1, -0.05, 0.0, w / 2 + 0.1, h + 0.05, 0.06))
            m.add('vetro', luce, *piano((-w / 2 + 0.02, 0.02, 0.062), (w / 2 - 0.02, 0.02, 0.062), (w / 2 - 0.02, h - 0.02, 0.062), (-w / 2 + 0.02, h - 0.02, 0.062), (0, h / 2, 1)), e=e)
            m.add('legno', telaio, *caja(-0.02, 0.02, 0.058, 0.02, h - 0.02, 0.07))
            if pers:   # persiane aperte ai lati
                for sx in (-1, 1):
                    m.add('legno', pers, *caja(min(sx * (w / 2 + 0.1), sx * (w / 2 + 0.1 + w / 4)), -0.03, 0.0, max(sx * (w / 2 + 0.1), sx * (w / 2 + 0.1 + w / 4)), h + 0.03, 0.04))
        return m
    t = 0.06
    m.add('vetro', luce, *caja(-w / 2, 0.0, 0.004, w / 2, h, 0.012), e=e)
    if det <= 1:
        for (x0, y0, x1, y1) in ((-w / 2 - t, -0.04, -w / 2, h + 0.04), (w / 2, -0.04, w / 2 + t, h + 0.04), (-w / 2, h, w / 2, h + 0.04), (-w / 2, -0.04, w / 2, 0.0)):
            m.add('legno', telaio, *caja(x0, y0, -0.02, x1, y1, 0.05))
        if det == 0:
            m.add('legno', telaio, *caja(-0.018, 0, 0.0, 0.018, h, 0.04))
            m.add('pietra', '#b8b2a0', *caja(-w / 2 - 0.1, h + 0.04, -0.035, w / 2 + 0.1, h + 0.12, 0.08))
    else:
        m.add('legno', telaio, *caja(-w / 2 - t, -0.04, -0.02, w / 2 + t, h + 0.04, 0.006))
    m.add('pietra', '#b8b2a0', *caja(-w / 2 - 0.1, -0.085, -0.035, w / 2 + 0.1, -0.03, 0.15))
    if tenda and det == 0:
        m.add('tessuto', tenda, *caja(-w / 2 + 0.02, 0.1, 0.014, -w * 0.12, h - 0.06, 0.026))
        m.add('tessuto', tenda, *caja(w * 0.12, 0.1, 0.014, w / 2 - 0.02, h - 0.06, 0.026))
    if pers:
        if chiusa:   # persiane chiuse: due ante piene sul vetro
            for x0, x1 in ((-w / 2 - t, 0.0), (0.0, w / 2 + t)):
                m.add('legno', pers, *caja(x0 + 0.004, -0.03, 0.05, x1 - 0.004, h + 0.03, 0.09))
            if det == 0:
                for yy in (0.25, h * 0.5, h - 0.3):
                    m.add('legno', scuro(pers, 0.7), *caja(-w / 2 - t, yy, 0.09, w / 2 + t, yy + 0.04, 0.105))
        else:
            for sx in (-1, 1):
                cx = sx * (w / 2 + 0.06 + w / 4)
                m.add('legno', pers, *caja(cx - w / 4, -0.03, 0.0, cx + w / 4, h + 0.03, 0.035))
    return m


def sm_porta(kind, tinta, det):
    n = 'np_' + nome(kind, tinta, det)
    if n in REG:
        return REG[n]
    m = Mod(n)
    if kind == 'serranda':
        w, h = 2.3, 2.4
        m.add('metallo', tinta, *caja(-w / 2, 0, 0.02, w / 2, h, 0.06))
        if det <= 1:
            for k in range(1, 6):
                m.add('metallo', scuro(tinta, 0.8), *caja(-w / 2, k * 0.4, 0.06, w / 2, k * 0.4 + 0.04, 0.08))
        m.add('cemento', '#7a766e', *caja(-w / 2 - 0.12, 0, -0.03, -w / 2, h + 0.1, 0.1))
        m.add('cemento', '#7a766e', *caja(w / 2, 0, -0.03, w / 2 + 0.12, h + 0.1, 0.1))
        m.add('cemento', '#7a766e', *caja(-w / 2 - 0.12, h, -0.03, w / 2 + 0.12, h + 0.1, 0.1))
        return m
    w, h = 1.0, 2.1
    if det >= 3:
        m.add('legno', tinta, *caja(-w / 2, 0, 0.02, w / 2, h, 0.06))
        return m
    m.add('legno' if kind == 'legno' else 'metallo', tinta, *caja(-w / 2, 0, 0.02, w / 2, h, 0.05))
    for (x0, y0, x1, y1) in ((-w / 2 - 0.1, 0, -w / 2, h + 0.1), (w / 2, 0, w / 2 + 0.1, h + 0.1), (-w / 2 - 0.1, h, w / 2 + 0.1, h + 0.1)):
        m.add('pietra', '#a8a290', *caja(x0, y0, -0.03, x1, y1, 0.1))
    if kind == 'ferro':
        for k in range(6):
            x = -w / 2 + 0.14 + k * 0.144
            m.add('metallo', '#c9b36a', *caja(x - 0.015, 0.15, 0.05, x + 0.015, h - 0.15, 0.08))
    elif det <= 1:
        for (y0, y1) in ((0.15, 0.95), (1.05, h - 0.15)):
            m.add('legno', scuro(tinta, 1.25), *caja(-w / 2 + 0.1, y0, 0.05, w / 2 - 0.1, y1, 0.07))
    m.add('metallo', '#c9a227', *caja(w / 2 - 0.16, 1.0, 0.05, w / 2 - 0.12, 1.12, 0.09))
    m.add('pietra', '#9a9484', *caja(-w / 2 - 0.12, 0, -0.035, w / 2 + 0.12, 0.12, 0.4))
    if det <= 1:   # usura: soglia lisciata dai passi, borchia lucida sotto la maniglia, legno scalciato in basso
        def toppa(mat, pts, z):
            m.add(mat, pts[0], *piano(*[(x, y, z) for x, y in pts[1]], (0, 0.5, z + 5)))
        m.add('liscio', '#c4bda9', *piano((-0.3, 0.122, 0.12), (0.22, 0.122, 0.08), (0.34, 0.122, 0.398), (-0.26, 0.122, 0.398), (0, 2, 0.2)))
        toppa('liscio', ('#e6cc7a', [(w / 2 - 0.19, 0.9), (w / 2 - 0.09, 0.9), (w / 2 - 0.09, 1.2), (w / 2 - 0.19, 1.2)]), 0.074)
        toppa('liscio', ('#6e5446', [(-w / 2 + 0.03, 0.12), (w / 2 - 0.05, 0.12), (w / 2 - 0.22, 0.19), (-w / 2 + 0.3, 0.25)]), 0.078)
    return m


def sm_pensilina(det, passo=0.26):
    n = 'npe_%d' % det
    if n in REG:
        return REG[n]
    m = Mod(n)
    ya, yb, d = 2.78, 2.46, 1.05
    m.add('tegole', COPPI[1], *falda(-1.0, 1.0, 0.0, d, ya, yb, 0.1))
    if det <= 1:
        for i in range(int(1.9 / passo)):
            x = -0.95 + (i + 0.5) * 1.9 / int(1.9 / passo)
            m.add('tegole', COPPI[i % 3], *tubo((x, ya + 0.02, 0.0), (x, yb + 0.02, d), 0.035, 0.035, 4))
    m.add('legno', '#4a3326', *caja(-1.02, yb - 0.2, d - 0.03, 1.02, yb - 0.04, d + 0.04))
    if det <= 2:
        for sx in (-0.82, 0.82):
            m.add('legno', '#5a3d2b', *tubo((sx, 2.05, 0.04), (sx, yb - 0.12, d - 0.1), 0.04, 0.04, 4))
            m.add('legno', '#5a3d2b', *caja(sx - 0.04, yb - 0.18, 0.0, sx + 0.04, yb - 0.1, d - 0.08))
    return m


def sm_balcone(larg, ferro, det):
    n = 'nb_' + nome(int(larg * 100), ferro, det)
    if n in REG:
        return REG[n]
    m = Mod(n)
    prof = 0.9
    m.add('pietra', '#a8a290', *caja(-larg / 2, 0, 0.0, larg / 2, 0.12, prof))
    if det >= 3:
        m.add('metallo', ferro, *caja(-larg / 2, 0.12, prof - 0.04, larg / 2, 1.05, prof))
        return m
    passo = 0.2 if det == 0 else 0.3
    k = int(larg / passo)
    for i in range(k + 1):
        px = -larg / 2 + 0.05 + i * (larg - 0.1) / k
        m.add('metallo', ferro, *caja(px - 0.012, 0.12, prof - 0.04, px + 0.012, 1.0, prof - 0.016))
    m.add('metallo', ferro, *caja(-larg / 2, 1.0, prof - 0.05, larg / 2, 1.05, prof))
    for sx in (-1, 1):
        m.add('metallo', ferro, *caja(sx * (larg / 2 - 0.025) - 0.012, 0.12, 0.0, sx * (larg / 2 - 0.025) + 0.012, 1.0, prof))
        m.add('metallo', ferro, *caja(sx * (larg / 2 - 0.025) - 0.02, 1.0, 0.0, sx * (larg / 2 - 0.025) + 0.02, 1.05, prof))
    return m


def sm_civico(testo):
    n = 'nc_' + testo
    if n in REG:
        return REG[n]
    m = Mod(n)
    h = 0.14
    px = h / 7
    tot = len(testo) * 6 * px - px
    m.add('liscio', '#e6e1d2', *caja(-tot / 2 - 0.06, 0, 0.0, tot / 2 + 0.06, h + 0.12, 0.025))
    piatta(m, testo, -tot / 2, 0.06, 0.028, px, '#2a2a30')
    return m


def sm_contatore():
    if 'ncont' in REG:
        return REG['ncont']
    m = Mod('ncont')
    m.add('metallo', '#9b9a94', *caja(-0.17, 0, 0.0, 0.17, 0.35, 0.1))
    m.add('vetro', '#3a4048', *caja(-0.11, 0.1, 0.1, 0.11, 0.28, 0.105))
    return m


def sm_antenna():
    if 'nant' in REG:
        return REG['nant']
    m = Mod('nant')
    m.add('metallo', '#52575c', *tubo((0, 0, 0), (0, 2.6, 0), 0.025, 0.02, 5))
    for i in range(4):
        y = 2.6 - i * 0.2
        m.add('metallo', '#52575c', *tubo((-0.55 + 0.06 * i, y, 0), (0.55 - 0.06 * i, y, 0), 0.012, 0.012, 3))
    m.add('metallo', '#52575c', *tubo((0, 1.7, -0.5), (0, 1.7, 0.5), 0.015, 0.015, 3))
    return m


def sm_serbatoio():
    if 'nserb' in REG:
        return REG['nserb']
    m = Mod('nserb')
    for sx, sz in ((-0.45, -0.45), (0.45, -0.45), (-0.45, 0.45), (0.45, 0.45)):
        m.add('metallo', '#5a5e62', *caja(sx - 0.03, 0, sz - 0.03, sx + 0.03, 0.5, sz + 0.03))
    m.add('metallo', '#26282a', *prisma(0, 0, 0.5, 1.6, 0.6, 0.6, 10))
    m.add('metallo', '#1c1d1f', *prisma(0, 0, 1.6, 1.68, 0.4, 0.3, 10))
    return m


# --------------------------------------------------------------------------- dati
class Dati:
    def __init__(self):
        g = json.load(open(DATI / 'r_edifici_vicini.geojson'))
        osm = json.load(open(RADICE.parent.parent / 'Assets' / 'Resources' / 'canolo_osm.json'))['edifici']
        oc = [(e['id'], [sum(p[k] for p in e['pts'][:-1]) / (len(e['pts']) - 1) for k in (0, 1)]) for e in osm]
        self.feat = []
        for i, f in enumerate(g['features']):
            ring = f['geometry']['coordinates'][0][:-1]
            pts = pulisci([xz(c) for c in ring])
            if area_s(pts) < 0:
                pts.reverse()
            gc = [cg.proietta(c[1], c[0]) for c in ring]
            cen = (sum(p[0] for p in gc) / len(gc), sum(p[1] for p in gc) / len(gc))
            oid = min(oc, key=lambda t: math.hypot(t[1][0] - cen[0], t[1][1] - cen[1]))[0]
            self.feat.append(dict(idx=i, osm=oid, pts=pts, tags=f['properties'], seed=oid))
        self.strade = []
        for fn in ('r_strade_di_interesse', 'r_strade_vicine'):
            for f in json.load(open(DATI / (fn + '.geojson')))['features']:
                gm = f['geometry']
                righe = [gm['coordinates']] if gm['type'] == 'LineString' else gm['coordinates'] if gm['type'] == 'MultiLineString' else []
                for r in righe:
                    p = [xz(c[:2]) for c in r]
                    for k in range(len(p) - 1):
                        L = math.hypot(p[k + 1][0] - p[k][0], p[k + 1][1] - p[k][1])
                        for j in range(max(1, int(L / 2))):
                            self.strade.append(lerp(p[k], p[k + 1], j / max(1, int(L / 2))))
        self.bar = [xz(f['geometry']['coordinates'][:2]) for f in json.load(open(DATI / 'r_verde_e_luoghi.geojson'))['features']
                    if f['geometry']['type'] == 'Point' and f['properties'].get('amenity') == 'bar']

    def occupato(self, pt, esclusi):
        return any(dentro(pt, f['pts']) for f in self.feat if f['idx'] not in esclusi)


def posa(pts, strade):
    """Posa come canolo_v5: OBB, fronte = lato piu' vicino alla strada. Restituisce dict con cx, cz, th (rad), Lf, Dd."""
    (cx, cz), u, v, w, d = cn.obb(pts + [pts[0]])
    lati = [((cx + u[0] * w / 2, cz + u[1] * w / 2), u, d, w), ((cx - u[0] * w / 2, cz - u[1] * w / 2), (-u[0], -u[1]), d, w),
            ((cx + v[0] * d / 2, cz + v[1] * d / 2), v, w, d), ((cx - v[0] * d / 2, cz - v[1] * d / 2), (-v[0], -v[1]), w, d)]
    (mx, mz), nf, Lf, Dd = min(lati, key=lambda l: (round(cn.dist_strada(l[0][0], l[0][1], strade) / 4), -l[2]))
    return dict(cx=cx, cz=cz, th=math.atan2(nf[0], nf[1]), Lf=Lf, Dd=Dd, u=u, v=v, w=w, d=d)


class Padre:
    """Decisioni comuni a tutti i pezzi di una sagoma (piani, stile, colori delle unita' di una fila)."""

    def __init__(self, f):
        self.f = f
        self.rng = random.Random(f['seed'])
        pts = f['pts']
        (cx, cz), u, v, w, d = cn.obb(pts + [pts[0]])
        self.L, self.D = max(w, d), min(w, d)
        self.dir = u if w >= d else v
        self.centro = (cx, cz)
        A = area_s(pts)
        self.A = A
        self.fill = A / (w * d)
        r = self.rng
        if A < 60:
            self.tipo, self.piani = 'baracca', 1
        elif (self.L >= 21 and self.D <= 17 and self.fill > 0.5) or (self.L > 40 and self.fill < 0.5):
            self.tipo, self.piani = 'schiera', (3 if r.random() < 0.18 else 2)
        else:
            self.tipo = 'incompiuto' if (90 <= A <= 330 and r.random() < 0.10) else 'casa'
            if A < 110:
                self.piani = 1 if r.random() < 0.45 else 2
            elif self.tipo == 'incompiuto':
                self.piani = 2
            else:
                self.piani = 3 if (A >= 170 and self.D >= 9 and r.random() < 0.25) else 2
        self.pitch = r.uniform(0.25, 0.31)
        self.unita = {}
        self.pers_base = r.choice(PERSIANE)
        self.zoc = r.choice(ZOCCOLI)
        self.tegole = r.choice(COPPI)
        self.n_tot = max(2, round(self.L / r.uniform(6.6, 7.8))) if self.tipo == 'schiera' else 1
        self.acceso = r.randrange(6) == 0   # una finestra accesa ogni sei edifici

    def unita_g(self, g):
        if g in self.unita:
            return self.unita[g]
        r = random.Random(self.f['seed'] * 131 + g * 7 + 1)
        prec = self.unita.get(g - 1)
        while True:
            nm, col = r.choice(INTONACI)
            if not prec or prec['nm'] != nm:
                break
        u = dict(nm=nm, col=col, band=scuro(col, 0.92), pers=r.choice(PERSIANE) if r.random() < 0.85 else self.pers_base,
                 porta=r.choice(PORTE), ferro=r.choice(FERRI), lato=r.choice((-1, 1)), bal=r.random() < 0.55,
                 pens=r.random() < 0.55, kind=r.choice(['legno', 'legno', 'ferro']), civ=None, door_done=False,
                 tenda=r.choice([None, None, '#b59a6a', '#c9c0a0']), chiuse=r.random() < 0.18)
        self.unita[g] = u
        return u


# --------------------------------------------------------------------------- costruzione di un pezzo
def costruisci(P, pezzo, det, dati):
    """P = Padre, pezzo = dict(id, pts (OSM CCW), u0, k (unita' del pezzo)). Restituisce (Mod, h, info)."""
    pts = pezzo['pts']
    ps = pezzo.get('posa') or posa(pts, dati.strade)
    cx, cz, th, Lf, Dd = ps['cx'], ps['cz'], ps['th'], ps['Lf'], ps['Dd']
    c, s = math.cos(th), math.sin(th)

    def loc(p):
        dx, dz = p[0] - cx, p[1] - cz
        return (dx * c - dz * s, dx * s + dz * c)

    def mondo(p, c=c, s=s, cx=cx, cz=cz):   # legati: s e c vengono riassegnati nei cicli sotto
        return (cx + p[0] * c + p[1] * s, cz - p[0] * s + p[1] * c)
    poly = [loc(p) for p in pts]
    rng = random.Random(P.f['seed'] * 17 + pezzo['u0'] * 3 + det)   # dettagli minuti (macchie, comignoli) per pezzo
    rng2 = random.Random(P.f['seed'] * 17 + pezzo['u0'] * 3)         # decisioni che NON cambiano tra i LOD
    nm = pezzo['id']
    m = Mod(nm + ('' if det < 3 else '_l1') + ('' if det in (0, 3) else '_d%d' % det))
    piani = P.piani
    H = FH * piani + 0.2 if P.tipo != 'baracca' else 2.7
    incompiuto = P.tipo == 'incompiuto'
    piatto = P.tipo in ('baracca', 'incompiuto')
    esclusi = {P.f['idx']} if pezzo['u0'] == 0 and pezzo['k'] == P.n_tot else set()
    # (con i pezzi della stessa sagoma niente esclusione: i vicini sono altri pezzi)
    esclusi = {P.f['idx']}
    strade = [loc(q) for q in dati.strade if abs(q[0] - cx) < 70 and abs(q[1] - cz) < 70]

    # ---- rettangoli (tetti, unita') e poligono locale
    if len(poly) == 4:
        rects = [poly]
    else:
        rr = rettangoli(poly)
        rects = [[(a0, b0), (a1, b0), (a1, b1), (a0, b1)] for (a0, a1, b0, b1) in rr]
        if not rects:
            rects = [[(-Lf / 2, -Dd / 2), (Lf / 2, -Dd / 2), (Lf / 2, Dd / 2), (-Lf / 2, Dd / 2)]]
    unit_rects, g0 = [], pezzo['u0']
    for Q in rects:
        lens = [math.hypot(Q[(i + 1) % 4][0] - Q[i][0], Q[(i + 1) % 4][1] - Q[i][1]) for i in range(4)]
        long_i = 0 if lens[0] + lens[2] >= lens[1] + lens[3] else 1
        ax = ((Q[(long_i + 1) % 4][0] - Q[long_i][0] + Q[(long_i + 2) % 4][0] - Q[(long_i + 3) % 4][0]) / 2,
              (Q[(long_i + 1) % 4][1] - Q[long_i][1] + Q[(long_i + 2) % 4][1] - Q[(long_i + 3) % 4][1]) / 2)
        ln = math.hypot(*ax) or 1
        ax = (ax[0] / ln, ax[1] / ln)
        pr = [q[0] * ax[0] + q[1] * ax[1] for q in Q]
        Lr = max(pr) - min(pr)
        if P.tipo == 'schiera':
            k = pezzo['k'] if len(rects) == 1 else max(1, round(Lr / 7.2)) if Lr >= 13.5 else 1
        else:
            k = 1
        unit_rects.append(dict(Q=Q, ax=ax, p0=min(pr), Lr=Lr, k=k, g0=g0))
        g0 += k

    def unita_at(p):
        for ur in unit_rects:
            if dentro(p, ur['Q']):
                break
        else:
            ur = min(unit_rects, key=lambda r: math.hypot(p[0] - sum(q[0] for q in r['Q']) / 4, p[1] - sum(q[1] for q in r['Q']) / 4))
        t = ((p[0] * ur['ax'][0] + p[1] * ur['ax'][1]) - ur['p0']) / (ur['Lr'] or 1)
        return ur['g0'] + max(0, min(ur['k'] - 1, int(t * ur['k'])))

    # ---- corpo: mura per ogni lato del poligono, divise per unita'
    N = len(poly)
    runs = []
    for i in range(N):
        p, q = poly[i], poly[(i + 1) % N]
        L = math.hypot(p[0] - q[0], p[1] - q[1])
        if L < 0.05:
            continue
        u = ((p[0] - q[0]) / L, (p[1] - q[1]) / L)
        n = (-u[1], u[0])
        O = q
        mid = (O[0] + u[0] * L / 2 + n[0] * 0.3, O[1] + u[1] * L / 2 + n[1] * 0.3)
        # lato rivolto alla strada piu' vicina?
        near = min(strade, key=lambda z: math.hypot(z[0] - mid[0], z[1] - mid[1])) if strade else None
        strada = False
        if near:
            dd = math.hypot(near[0] - mid[0], near[1] - mid[1])
            strada = dd < 30 and (n[0] * (near[0] - mid[0]) + n[1] * (near[1] - mid[1])) / (dd or 1) > 0.55
        # spezzo in corse per unita'
        step = 0.25
        cuts, last = [0.0], None
        nS = max(1, int(L / step))
        for j in range(nS):
            sa = (j + 0.5) * L / nS
            g = unita_at((O[0] + u[0] * sa - n[0] * 0.5, O[1] + u[1] * sa - n[1] * 0.5))
            if last is not None and g != last and sa - cuts[-1] > 1.0:
                cuts.append(round(sa, 1))
                # ponytail: senza questo la corsa si spezza ogni metro (muri ciechi); attivo solo per il resto del paese, per non cambiare le case nuove gia' approvate
                if 'sfrangiata' in pezzo:
                    last = g
            last = g if last is None or sa - cuts[-1] > 1.0 else last
        cuts.append(L)
        for a, b in zip(cuts, cuts[1:]):
            if b - a < 0.05:
                continue
            gm = unita_at((O[0] + u[0] * (a + b) / 2 - n[0] * 0.5, O[1] + u[1] * (a + b) / 2 - n[1] * 0.5))
            runs.append(dict(O=O, u=u, n=n, s0=a, s1=b, L=L, g=gm, strada=strada, edge=i, fine0=(a == 0.0), fine1=(b == L)))
    if not any(r['strada'] for r in runs):   # nessun lato guarda la strada: il fronte dell'OBB
        for r in runs:
            r['strada'] = r['n'][1] > 0.7
    maxL = max(runs, key=lambda r: r['s1'] - r['s0'])
    if not any(r['strada'] for r in runs):
        maxL['strada'] = True

    def pt(r, s, o=0.0):
        return (r['O'][0] + r['u'][0] * s + r['n'][0] * o, r['O'][1] + r['u'][1] * s + r['n'][1] * o)

    def p3(r, s, y, o=0.0):
        a = pt(r, s, o)
        return (a[0], y, a[1])

    def quad_muro(r, sa, sb, ya, yb, o, mat, tinta, e=0):
        m.add(mat, tinta, *piano(p3(r, sa, ya, o), p3(r, sb, ya, o), p3(r, sb, yb, o), p3(r, sa, yb, o), p3(r, (sa + sb) / 2, (ya + yb) / 2, o + 5)), e=e)

    def banda(r, sa, sb, ya, yb, o, mat, tinta):   # scatola lungo la corsa, sporge di o
        pa, pb = pt(r, sa), pt(r, sb)
        v = [(pa[0], ya, pa[1]), (pb[0], ya, pb[1]), (pb[0] + r['n'][0] * o, ya, pb[1] + r['n'][1] * o), (pa[0] + r['n'][0] * o, ya, pa[1] + r['n'][1] * o)]
        v = v + [(x, yb, z) for x, _, z in v]
        m.add(mat, tinta, *hexa(v))

    zoc = P.zoc
    done_edge = set()
    for r in runs:
        un = P.unita_g(r['g'])
        col = '#8d8a82' if incompiuto else un['col']
        mat = 'cemento' if incompiuto else 'intonaco_edif'
        quad_muro(r, r['s0'], r['s1'], FONDO, H, 0.0, mat, col)
        if r['edge'] not in done_edge:   # zoccolo e cornicione sono continui sul lato intero
            done_edge.add(r['edge'])
            banda(r, 0.0, r['L'], FONDO, 0.7, 0.04, 'pietra', zoc)
            banda(r, 0.0, r['L'], 0.7, 0.76, 0.06, 'pietra', scuro(zoc, 1.1))
    # ---- coperture
    h_top = H
    if piatto:
        tr = orecchie(poly)
        for (i0, i1, i2) in tr:
            v = [(poly[i][0], H, poly[i][1]) for i in (i0, i1, i2)]
            n_ = cross(sub(v[1], v[0]), sub(v[2], v[0]))
            m.add('cemento', '#6f6e69' if not incompiuto else '#8d8a82', v, [(0, 1, 2)] if n_[1] > 0 else [(0, 2, 1)])
        for r in runs:   # parapetto
            if r['L'] > 0 and r['s0'] == 0.0:
                banda(r, 0.0, r['L'], H, H + 0.4, -0.18, 'cemento', '#8d8a82')
        h_top = H + 0.4
        if incompiuto:   # ferri di ripresa sui pilastri d'angolo
            for (a, b) in poly:
                for k in range(3):
                    off = (k - 1) * 0.07
                    m.add('metallo', '#6a3f2a', *tubo((a - c * 0 + off, H, b + off), (a + off * 1.5, H + rng2.uniform(1.0, 1.6), b + off * 1.5), 0.012, 0.012, 4))
            h_top = H + 1.6
        elif P.tipo == 'baracca' and rng2.random() < 0.5 and det <= 1:
            q0 = poly[0]
            m.ins(sm_serbatoio(), (poly[0][0] + poly[2 % N][0]) / 2, H, (poly[0][1] + poly[2 % N][1]) / 2)
            h_top = H + 1.7
    else:
        tr = orecchie(poly)   # soletta sotto i tetti: copre eventuali spazi tra rettangoli
        for (i0, i1, i2) in tr:
            v = [(poly[i][0], H, poly[i][1]) for i in (i0, i1, i2)]
            n_ = cross(sub(v[1], v[0]), sub(v[2], v[0]))
            m.add('cemento', '#6f6e69', v, [(0, 1, 2)] if n_[1] > 0 else [(0, 2, 1)])
        tegola = P.tegole
        y0 = H - 0.08
        for Q in rects:
            lens = [math.hypot(Q[(i + 1) % 4][0] - Q[i][0], Q[(i + 1) % 4][1] - Q[i][1]) for i in range(4)]
            g = 0 if lens[0] + lens[2] <= lens[1] + lens[3] else 1
            span = (lens[(g + 1) % 4] + lens[(g + 3) % 4]) / 2
            rise = max(0.9, min(2.3, span / 2 * P.pitch))
            ext, ds = [], []
            for i in range(4):
                a_, b_ = Q[i], Q[(i + 1) % 4]
                Ls = lens[i]
                nn = ((b_[1] - a_[1]) / Ls, -(b_[0] - a_[0]) / Ls)
                mp = ((a_[0] + b_[0]) / 2 + nn[0] * 0.5, (a_[1] + b_[1]) / 2 + nn[1] * 0.5)
                es = not dentro(mp, poly)
                ext.append(es)
                ds.append((0.2 if i in (g, (g + 2) % 4) else 0.38) if es else 0.0)
            hip = (lens[g] + lens[(g + 2) % 4]) / 2 / max(span, 0.1) < 1.35 and P.tipo == 'casa' and rng2.random() < 0.7
            Qo = offset_quad(Q, ds)
            h_top = max(h_top, y0 + rise + 0.12)
            tinta = tegola if rng2.random() < 0.8 else rng2.choice(COPPI)
            if hip:
                ap = (sum(q[0] for q in Qo) / 4, y0 + rise * 0.9, sum(q[1] for q in Qo) / 4)
                v = [(q[0], y0, q[1]) for q in Qo] + [ap]
                tt = [(0, 1, 4), (1, 2, 4), (2, 3, 4), (3, 0, 4), (0, 1, 2), (0, 2, 3)]
                m.add('tegole', tinta, v, _orienta(v, tt))
                for i in range(4):   # gronda
                    a_, b_ = Qo[i], Qo[(i + 1) % 4]
                    if det <= 2:
                        m.add('metallo', '#6a6e72', *tubo((a_[0], y0 - 0.06, a_[1]), (b_[0], y0 - 0.06, b_[1]), 0.04, 0.04, 5))
                continue
            A0, A1, A2, A3 = [Qo[(g + i) % 4] for i in range(4)]   # lato g = timpano, g+1 = gronda, g+2 = timpano, g+3 = gronda
            R1 = lerp(A0, A1, 0.5)
            R2 = lerp(A2, A3, 0.5)
            v = [(q[0], y0, q[1]) for q in (A0, A1, A2, A3)] + [(R1[0], y0 + rise, R1[1]), (R2[0], y0 + rise, R2[1])]
            # falde (tegole) + sottogronda (legno scuro); timpani in intonaco se il lato e' esterno
            m.add('tegole', tinta, v, _orienta(v, [(1, 2, 5), (1, 5, 4), (3, 0, 4), (3, 4, 5)]))
            m.add('legno', '#5a4636', v, _orienta(v, [(0, 1, 2), (0, 2, 3)]))
            for (ia, ib, ir, ei) in ((0, 1, 4, g), (2, 3, 5, (g + 2) % 4)):
                tt = [(ia, ib, ir)]
                if ext[ei]:
                    col_t = P.unita_g(unita_at(lerp(Q[ei], Q[(ei + 1) % 4], 0.5)))['col']
                    m.add('intonaco', col_t, v, _orienta(v, tt))
                else:
                    m.add('tegole', tinta, v, _orienta(v, tt))
            m.add('tegole', scuro(tinta, 0.8), *tubo((R1[0], y0 + rise + 0.04, R1[1]), (R2[0], y0 + rise + 0.04, R2[1]), 0.1, 0.1, 4))
            gutter = [(A1, A2), (A3, A0)]
            for (ea, eb) in gutter:
                if det <= 2:
                    m.add('metallo', '#6a6e72', *tubo((ea[0], y0 - 0.06, ea[1]), (eb[0], y0 - 0.06, eb[1]), 0.04, 0.04, 5))
                if det <= 1:
                    # coppi: tubi dalla gronda al colmo, passo adattato (massimo ~14 per falda)
                    Le = math.hypot(eb[0] - ea[0], eb[1] - ea[1])
                    nt = min(14 if det == 0 else 8, max(4, int(Le / 0.6)))
                    ra, rb = (R1, R2) if (ea, eb) == (A1, A2) else (R2, R1)
                    rr_ = (R1, R2) if (ea, eb) == (A1, A2) else (R2, R1)
                    for j in range(nt):
                        t = (j + 0.5) / nt
                        pe, pr_ = lerp(ea, eb, t), lerp(rr_[0], rr_[1], t)
                        m.add('tegole', COPPI[(j + len(nm)) % 4], *tubo((pe[0], y0 + 0.02, pe[1]), (pr_[0], y0 + rise + 0.02, pr_[1]), 0.034, 0.034, 4))
                # chiazze di tegole sostituite/sbiadite sulla falda
                if det <= 1:
                    for _ in range(2):
                        t = rng.uniform(0.15, 0.85)
                        pe, pr_ = lerp(ea, eb, t), lerp((R1 if (ea, eb) == (A1, A2) else R2), (R2 if (ea, eb) == (A1, A2) else R1), t)
                        q0, q1 = lerp(pe, pr_, 0.25), lerp(pe, pr_, 0.55)
                        wv = (-(pr_[1] - pe[1]), pr_[0] - pe[0])
                        wl = math.hypot(*wv) or 1
                        wv = (wv[0] / wl * 0.5, wv[1] / wl * 0.5)
                        Z = lambda q, sg: (q[0] + sg * wv[0], y0 + rise * (math.hypot(q[0] - pe[0], q[1] - pe[1]) / (math.hypot(pr_[0] - pe[0], pr_[1] - pe[1]) or 1)) + 0.012 + 0.007 * _, q[1] + sg * wv[1])
                        m.add('tegole', rng.choice(['#7a5a4a', '#b0725a', '#6c4a3e']), *piano(Z(q0, -1), Z(q0, 1), Z(q1, 1), Z(q1, -1), (q0[0], y0 + rise + 5, q0[1])))
            # comignolo ogni tanto, antenna
            if rng2.random() < 0.55 and det <= 2:
                f = rng2.uniform(0.2, 0.8)
                pr_ = lerp(R1, R2, f)
                comignolo(m, pr_[0], y0 + rise - 0.5, pr_[1], 1.5)
                h_top = max(h_top, y0 + rise + 1.1)
            if rng2.random() < 0.45 and det <= 1:
                pr_ = lerp(R1, R2, rng2.uniform(0.2, 0.8))
                m.ins(sm_antenna(), pr_[0], y0 + rise, pr_[1])
    # ---- facciate
    primo_porta = {}
    occ = []   # ingombri sulla corsa corrente (s0, s1, y0, y1): le macchie non ci passano sopra (z-fighting col vetro)

    def libero_st(sa, sb, ya, yb):
        return not any(sa < o[1] and sb > o[0] and ya < o[3] and yb > o[2] for o in occ)
    acc_toccata = [False]

    def fin(r, s, yb, w, h, un, chiusa=False, acceso=False):
        luce = '#e8d2a0' if acceso else '#2a3238'
        mdl = sm_finestra(w, h, un['pers'] if not incompiuto else None, '#d9d0b8', luce, int(acceso), chiusa, det, un['tenda'] if (h < 1.5) else None)
        pt_ = pt(r, s)
        m.ins(mdl, pt_[0], yb, pt_[1], rot=math.degrees(math.atan2(r['n'][0], r['n'][1])))
        occ.append((s - w / 2 - 0.6, s + w / 2 + 0.6, yb - 0.2, yb + h + 0.2))

    def libero(r, s, prof=0.6):
        w_ = mondo(pt(r, s, prof))
        return not dati.occupato(w_, esclusi) or True and not dati.occupato(w_, esclusi)

    n_run_porta = {}
    ingressi = []
    for r in runs:
        un = P.unita_g(r['g'])
        occ.clear()
        Lr = r['s1'] - r['s0']
        rot = math.degrees(math.atan2(r['n'][0], r['n'][1]))
        if Lr < 1.4:
            continue
        # finestre fuori dai muri in comune con altri edifici
        def ok(s, o=0.5):
            return not dati.occupato(mondo(pt(r, s, o)), esclusi)
        mid_ok = ok((r['s0'] + r['s1']) / 2, 0.5)
        if not mid_ok:
            continue
        # marcapiano e cornicione sulle facciate
        if r['strada'] and det <= 2 and not incompiuto:
            for k in range(1, piani):
                banda(r, r['s0'], r['s1'], FH * k - 0.1, FH * k + 0.08, 0.04, 'intonaco', un['band'])
            banda(r, r['s0'], r['s1'], H - 0.36, H - 0.05, 0.05, 'intonaco', un['band'])
        # porta (una per unita'): sul lato strada
        s_door = None
        if r['strada'] and not un['door_done'] and Lr >= 2.6 and P.tipo != 'incompiuto':
            un['door_done'] = True
            s_door = r['s0'] + Lr / 2 + un['lato'] * max(0.0, (Lr - 2.4) * 0.3)
            s_door = max(r['s0'] + 1.3, min(r['s1'] - 1.3, s_door))
            if P.tipo == 'baracca':
                kind, tinta = 'serranda', '#8a8d8f'
                s_door = r['s0'] + Lr / 2
            else:
                kind, tinta = un['kind'], un['porta'] if un['kind'] == 'legno' else '#4a3a2a'
            pp = pt(r, s_door)
            # Coordinate locali del modello importato in Unity e normale esterna.
            if P.tipo in ('casa', 'schiera') and kind != 'serranda':
                ingressi.append([round(v, 4) for v in (pp[0], -pp[1], r['n'][0], -r['n'][1])])
            m.ins(sm_porta(kind, tinta, det), pp[0], 0.0, pp[1], rot=rot)
            occ.append((s_door - 1.3, s_door + 1.3, 0.0, 3.0))
            if FONDO < -1.0:   # terreno in pendenza: gradini sotto la soglia
                for k in range(3):
                    ya, o1 = FONDO * (k + 1) / 3, 0.42 + 0.25 * k
                    w2 = 1.3 if kind == 'serranda' else 0.65
                    banda(r, s_door - w2, s_door + w2, ya, ya - FONDO / 3, o1, 'pietra', '#9a9484')
            if kind != 'serranda':
                if un['pens'] and Lr >= 3.4 and ok(s_door, 1.3) and det <= 2:
                    m.ins(sm_pensilina(det), pp[0], 0.0, pp[1], rot=rot)
                if det <= 1:
                    civ = str(rng2.randrange(1, 90))
                    if 'civico' in pezzo:
                        civ = pezzo['civico'](r['g'])
                    sc = s_door + (-1.0 if un['lato'] > 0 else 1.0) * 0.0 + (-0.95 if s_door - r['s0'] > 1.9 else 0.95)
                    cp = pt(r, sc)
                    m.ins(sm_civico(civ), cp[0], 1.55, cp[1], rot=rot)
                    occ.append((sc - 0.3, sc + 0.3, 1.5, 1.9))
                    cs = pt(r, s_door + (0.95 if sc < s_door else -0.95))
                    if det == 0 and rng2.random() < 0.6:
                        m.ins(sm_contatore(), cs[0], 0.9, cs[1], rot=rot)
                        occ.append((s_door + (0.95 if sc < s_door else -0.95) - 0.3, s_door + (0.95 if sc < s_door else -0.95) + 0.3, 0.85, 1.35))
        # finestre
        if r['strada']:
            nb = max(1, int((Lr - 0.8) / 2.9))
        else:
            nb = int((Lr - 0.8) / 4.2)
            if 'sfrangiata' in pezzo and Lr >= 3.5:
                nb = max(1, nb)   # nessun fianco cieco su edifici avvicinabili da ogni lato
        if nb <= 0:
            nb = 0
        sb_ = None
        for k in range(piani):
            for i in range(nb):
                s = r['s0'] + 0.4 + (i + 0.5) * (Lr - 0.8) / nb
                if s_door is not None and k == 0 and abs(s - s_door) < 1.5:
                    continue
                if not r['strada'] and rng.random() < 0.3:
                    continue
                if not ok(s, 0.6):
                    continue
                if not r['strada'] and k == 0 and rng.random() < 0.5:
                    continue   # rete: parecchie finestre del piano terra murate/assenti
                acc = (not acc_toccata[0]) and P.acceso and k == piani - 1 and r['strada'] and rng2.random() < 0.5
                if acc:
                    acc_toccata[0] = True
                chiusa = (un['chiuse'] and rng2.random() < 0.7) or rng2.random() < 0.12
                # balcone: portafinestra al primo piano, nella finestra piu' vicina al centro
                if r['strada'] and k == 1 and un['bal'] and Lr >= 4.4 and not incompiuto and abs(s - (r['s0'] + Lr / 2)) <= (Lr - 0.8) / nb / 2 + 0.01 and not un.get('bal_done'):
                    un['bal_done'] = True
                    fin(r, s, FH * k + 0.12, 1.0, 2.05, un, chiusa=False, acceso=acc)
                    bp = pt(r, s)
                    m.ins(sm_balcone(2.3 if Lr > 5.2 else 1.8, un['ferro'], det), bp[0], FH * k, bp[1], rot=rot)
                    occ.append((s - 1.3, s + 1.3, FH * k - 0.1, FH * k + 1.2))
                    continue
                if incompiuto:
                    luce = '#14181b'
                    sp = pt(r, s)
                    m.ins(sm_finestra(1.1, 1.3, None, '#7a766e', luce, 0, False, max(det, 2)), sp[0], FH * k + 1.0, sp[1], rot=rot)
                    occ.append((s - 0.8, s + 0.8, FH * k + 0.8, FH * k + 2.5))
                    continue
                fin(r, s, FH * k + 1.0, 1.0, 1.3, un, chiusa=chiusa, acceso=acc)
        # pluviale a fine corsa
        if det <= 3 and (r['fine0'] or (r['s0'] > 0 and rng2.random() < 0.7)) and Lr >= 2.0 and r['strada']:
            pp = pt(r, r['s0'] + 0.12, 0.06)
            m.add('metallo', '#3a2c26', *tubo((pp[0], 0.0, pp[1]), (pp[0], H - 0.1, pp[1]), 0.04, 0.04, 5))
            if det <= 1:
                for yy in (0.8, 2.4):
                    m.add('metallo', '#2a201c', *tubo((pp[0], yy, pp[1]), (pp[0], yy + 0.05, pp[1]), 0.06, 0.06, 5))
        # spigolo sbeccato: lo zoccolo ha perso un pezzo e sopra affiora il laterizio
        if det <= 1 and r['fine0'] and r['strada'] and r['s0'] <= 0.01:
            for o, tinta, pts in ((0.063, '#c4bda9', ((0.0, 0.42), (0.11, 0.55), (0.2, 0.76), (0.0, 0.76))),
                                  (0.02, '#6e5446', ((0.0, 0.92), (0.07, 1.04), (0.12, 1.22), (0.0, 1.38)))):
                m.add('liscio', tinta, *piano(*[p3(r, s_, y_, o) for s_, y_ in pts], p3(r, 0.05, 1.0, o + 5)))
        # usura: macchie di umidita' alla base, colate, intonaco scrostato
        if det <= 1:
            sc_ = SPORCO
            for _ in range(int(Lr / 2.2) + 1):
                sa = rng.uniform(r['s0'], max(r['s0'], r['s1'] - 1.0))
                sb2 = min(r['s1'], sa + rng.uniform(0.5, 1.6))
                yt = rng.uniform(0.95, 1.9)
                if libero_st(sa, sb2, 0.76, yt):
                    if not pezzo.get('sfrangiata'):
                        quad_muro(r, sa, sb2, 0.76, yt, 0.014, 'muffa', '#a09e92')
                        continue
                    ys = [0.8] + [0.76 + (yt - 0.76) * rng.uniform(0.15, 0.75) for _ in range(5)] + [0.8]   # bordo frastagliato, non un rettangolo
                    for k in range(6):
                        x0, x1 = sa + (sb2 - sa) * k / 6, sa + (sb2 - sa) * (k + 1) / 6
                        m.add('muffa', '#a09e92', *piano(p3(r, x0, 0.76, 0.014), p3(r, x1, 0.76, 0.014), p3(r, x1, ys[k + 1], 0.014), p3(r, x0, ys[k], 0.014), p3(r, x0, 1.0, 5.014)))
            for _ in range(int(Lr / 3.0) + 1):
                sa = rng.uniform(r['s0'] + 0.1, max(r['s0'] + 0.1, r['s1'] - 0.3))
                yb = rng.uniform(H - 0.5, H - 0.1)
                sb3, ya3 = min(r['s1'], sa + rng.uniform(0.08, 0.2)), yb - rng.uniform(1.2, 2.8)
                if libero_st(sa, sb3, ya3, yb):
                    quad_muro(r, sa, sb3, ya3, yb, 0.02, 'intonaco_edif', sc_)
            if rng.random() < 0.55 and not incompiuto:
                sa = rng.uniform(r['s0'] + 0.2, max(r['s0'] + 0.21, r['s1'] - 1.0))
                ya = rng.uniform(1.0, H - 1.5)
                sb4, yb4 = min(r['s1'], sa + rng.uniform(0.3, 0.8)), ya + rng.uniform(0.3, 0.7)
                if libero_st(sa, sb4, ya, yb4):
                    quad_muro(r, sa, sb4, ya, yb4, 0.026, 'mattone', '#a35d46')
        # cavo elettrico dal cornicione alla porta (anni 90)
        if det == 0 and s_door is not None and rng2.random() < 0.7:
            a_ = pt(r, s_door - 1.8, 0.05)
            b_ = pt(r, s_door + 0.1, 0.05)
            m.add('metallo', '#1c1c1c', *tubo((a_[0], H - 0.5, a_[1]), (b_[0], 2.9, b_[1]), 0.012, 0.012, 3))
    h_top = round(h_top, 2)
    info = dict(cx=cx, cz=cz, th=th, Lf=Lf, Dd=Dd, h=h_top, piani=piani, tipo=P.tipo, poly=poly, mondo=mondo)
    info['ingressi'] = ingressi
    return m, h_top, info


# --------------------------------------------------------------------------- pezzi (suddivisione delle file lunghe)
def prepara_pezzi(P):
    f = P.f
    nome = 'b%d' % f['osm']
    if P.tipo == 'schiera' and P.L > 30:
        k_tot = P.n_tot
        n_pezzi = math.ceil(k_tot / 4)
        base, extra = divmod(k_tot, n_pezzi)
        d = P.dir
        o = P.centro
        pr = [(p[0] - o[0]) * d[0] + (p[1] - o[1]) * d[1] for p in f['pts']]
        t_min, t_max = min(pr), max(pr)
        uw = (t_max - t_min) / k_tot
        out, u0 = [], 0
        for j in range(n_pezzi):
            k = base + (1 if j < extra else 0)
            sub_ = clip(f['pts'], o, d, t_min + u0 * uw - 1e-6, t_min + (u0 + k) * uw + 1e-6)
            if len(sub_) >= 3 and abs(area_s(sub_)) > 10:
                if area_s(sub_) < 0:
                    sub_.reverse()
                out.append(dict(id=nome + 'abcdefghij'[j], pts=sub_, u0=u0, k=k))
            u0 += k
        return out
    return [dict(id=nome, pts=f['pts'], u0=0, k=P.n_tot)]


def allinea_schiere(elenco):
    """Un'unica trasformazione rigida per fila, senza arrotondare i pivot al centimetro."""
    rot = math.radians(json.loads((UNITY.parents[2] / 'canolo_nuova.json').read_text())['trasformazione']['rot'])
    c, s = math.cos(rot), math.sin(rot)
    origini = {}
    for o in elenco:
        if o['tipo'] != 'schiera':
            continue
        u = o['unity']
        x, z, ux, uz = origini.setdefault(o['osm'], (o['cx'], o['cz'], u['x'], u['z']))
        dx, dz = o['cx']-x, o['cz']-z
        u['x'] = round(ux+c*dx-s*dz, 5)
        u['z'] = round(uz+s*dx+c*dz, 5)


def main():
    dati = Dati()
    solo = []
    if '--solo' in sys.argv:
        solo = [a for a in sys.argv[sys.argv.index('--solo') + 1:] if not a.startswith('--')]
    USCITA.mkdir(parents=True, exist_ok=True)
    texture_intonaco_edif()
    texture_intonaco_largo()
    if not solo:
        for f in list(USCITA.glob('b*.obj')) + list(USCITA.glob('b*.mtl')):
            f.unlink()
    saltati, elenco, tri_tot = [], [], 0
    sost = c5.SOST   # 'sostituiti' di Resources/canolo_nuova.json
    motivi = {1084716798: "fila della bottega Alimentari Stilo (Viale Europa 28): bottega + casa ocra + casa grigia + case a schiera di viale_europa_nuova",
              1084716797: "fila di Viale Europa a est della bottega, gia' vestita dalle case a schiera (casa_schiera_*)",
              1084716800: "fila di Viale Europa a ovest della bottega, gia' vestita dalle case a schiera (casa_schiera_*)",
              1053724040: "sotto la pineta del laghetto (pino_laricio_*), nessun edificio visibile",
              1096729684: "chiosco-bar con fontana e tettoia (chiosco_bar, fontana_tettoia, tettoia_legno)"}
    skip = set()
    for f in dati.feat:
        if f['tags'].get('name') == 'Madonna della Neve':
            saltati.append(dict(id='b%d' % f['osm'], motivo='chiesa Madonna della Neve (la fa un altro agent)'))
            skip.add(f['idx'])
        elif f['osm'] in sost:
            saltati.append(dict(id='b%d' % f['osm'], motivo=motivi.get(f['osm'], 'in "sostituiti" di canolo_nuova.json')))
            skip.add(f['idx'])
    tutti = [(P, prepara_pezzi(P)) for P in (Padre(f) for f in dati.feat if f['idx'] not in skip)]
    tex_usate = set()
    for P, pezzi in tutti:
        for pz in pezzi:
            if solo and pz['id'] not in solo:
                continue
            for det in (0, 1, 2):
                mod, h, info = costruisci(P, pz, det, dati)
                tri = conta_tri(mod.nome)
                if tri <= BUDGET:
                    break
            if '--controlla' in sys.argv:
                from controlla_mesh import controlla
                nt_, cc_ = controlla(mod.nome)
                print('   controlla %s: %d tri, %d coppie sovrapposte %s' % (pz['id'], nt_, len(cc_), [(a, b, round(r, 3)) for (a, b), r in cc_[:3]]))
            snap_palette()
            c5.scrivi(mod.nome, USCITA, ROT, dec=3)
            if mod.nome != pz['id']:
                (USCITA / (mod.nome + '.obj')).replace(USCITA / (pz['id'] + '.obj'))
                (USCITA / (mod.nome + '.mtl')).replace(USCITA / (pz['id'] + '.mtl'))
                p_ = USCITA / (pz['id'] + '.obj')
                p_.write_text(p_.read_text().replace('mtllib ' + mod.nome + '.mtl', 'mtllib ' + pz['id'] + '.mtl', 1).replace('o ' + mod.nome + '\n', 'o ' + pz['id'] + '\n', 1))
            sposta_uv(USCITA / (pz['id'] + '.obj'), pz['id'])
            m1, h1, _ = costruisci(P, pz, 3, dati)
            tri1 = conta_tri(m1.nome)
            snap_palette()
            c5.scrivi(m1.nome, USCITA, ROT, dec=3)
            sposta_uv(USCITA / (m1.nome + '.obj'), pz['id'])
            tri_tot += tri
            cx, cz, th = info['cx'], info['cz'], info['th']        # frame Python (z sud)
            # posa Unity e verifica della convenzione: modello locale (a, y, b) -> Unity (a, y, -b) ruotato di yaw, posato su a_unity_P(centro)
            ux, uz = a_unity_P(cx, cz)
            fx, fz = a_unity_P(cx + math.sin(th), cz + math.cos(th))
            yaw = math.degrees(math.atan2(-(fx - ux), -(fz - uz)))
            cy, sy = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
            for lp in info['poly']:
                wx, wz = a_unity_P(*info['mondo'](lp))
                px, pz_ = lp[0], -lp[1]
                ex, ez = ux + px * cy + pz_ * sy, uz - px * sy + pz_ * cy
                assert math.hypot(ex - wx, ez - wz) < 0.25, (pz['id'], ex - wx, ez - wz)
            if not in_centro(ux, uz):
                intonaco_largo(USCITA / (pz['id'] + '.obj'))
                intonaco_largo(USCITA / (m1.nome + '.obj'))
            elenco.append(dict(id=pz['id'], osm=P.f['osm'], cx=round(cx, 2), cz=round(-cz, 2), r=round(math.degrees(math.atan2(math.sin(th), -math.cos(th))), 2),
                               w=round(info['Lf'], 2), d=round(info['Dd'], 2), h=info['h'], piani=info['piani'], tipo=info['tipo'],
                               unity=dict(x=round(ux, 2), z=round(uz, 2), yaw=round(yaw, 2)), tri=tri, lod=det, tri_lod1=tri1, lod1=pz['id'] + '_l1',
                               pts=[[round(p[0], 2), round(-p[1], 2)] for p in pz['pts']], ingressi=info['ingressi']))
            print('{:16s} {:10s} {:5d} tri (det {}) lod1 {:4d}   piani {} h {:.1f}  {:.0f}x{:.0f}'.format(pz['id'], info['tipo'], tri, det, tri1, info['piani'], info['h'], info['Lf'], info['Dd']))
    if solo:
        return
    for f in USCITA.glob('*.mtl'):
        tex_usate |= {r.split('/')[-1] for r in f.read_text().split() if r.startswith('texture/')}
    (USCITA / 'texture').mkdir(exist_ok=True)
    for t in sorted(tex_usate):
        shutil.copy(TEX_SRC / t, USCITA / 'texture' / t)
    allinea_schiere(elenco)
    dati_json = dict(
        unita='metri', frame='frame metrico di paese_export/LEGGIMI.md: origine lat 38.332000 lon 16.159556, x = (lon-lon0)*111320*cos(lat0) est, z = (lat-lat0)*110574 nord',
        convenzione="cx, cz = centro dell'OBB della sagoma (= pivot del modello, quota 0) nel frame sopra; r = gradi, direzione (bearing dal nord, orario) verso cui guarda il fronte (la strada piu' vicina); "
                    "w = larghezza del fronte, d = profondita', h = quota massima del tetto sopra il pivot; pts = sagoma reale (CCW) nello stesso frame. "
                    "Obj come gli altri nuova/: importato in Unity il modello e' (a, y, -b) con a lungo il fronte e b lungo la sua normale uscente (le mura scendono a y=-1 per il dislivello del Terrain). "
                    "unity = posa pronta (x, z, yaw gradi) con la trasformazione OSM->Unity di canolo_nuova.json: position = (x, quota, z), rotation = Euler(0, yaw, 0).",
        note_id="id = b<id OSM> (id di canolo_osm.json, ritrovato per baricentro); le file lunghe sono divise in pezzi b<id>a, b<id>b... (campo osm = id OSM). Ogni edificio ha anche il LOD1 <id>_l1.obj (piu' leggero).",
        edifici=elenco, saltati=saltati)
    (USCITA / 'edifici.json').write_text(json.dumps(dati_json, separators=(',', ':'), ensure_ascii=False))
    # --- copia in Unity (senza .meta) e texture mancanti in nuova/texture
    if UNITY.parent.exists():
        dst = UNITY / 'edifici'
        dst.mkdir(parents=True, exist_ok=True)
        for pat in ('b*.obj', 'b*.mtl'):
            for f in dst.glob(pat):
                f.unlink()
        for f in USCITA.iterdir():
            if f.is_file():
                shutil.copy(f, dst / f.name)
        (dst / 'texture').mkdir(exist_ok=True)
        for t in tex_usate:
            shutil.copy(USCITA / 'texture' / t, dst / 'texture' / t)
            cond = UNITY / 'texture' / t
            if not cond.exists():
                (UNITY / 'texture').mkdir(exist_ok=True)
                shutil.copy(USCITA / 'texture' / t, cond)
            elif cond.read_bytes() != (USCITA / 'texture' / t).read_bytes():
                print('ATTENZIONE: nuova/texture/%s esiste con contenuto diverso, NON sovrascritta' % t)
    print('{} edifici, {} triangoli (LOD0)'.format(len(elenco), tri_tot))


def fix_mtl(obj, nome_):
    pass


if __name__ == '__main__':
    main()
