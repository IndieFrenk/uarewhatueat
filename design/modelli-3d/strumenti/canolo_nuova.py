#!/usr/bin/env python3
"""Canolo Nuova (Viale Europa, bottega Alimentari Stilo, chiosco-bar, pineta): dai geojson di design/paese_canolo_nuova/paese_export/dati_osm
all'Assets/Resources/canolo_nuova.json, che Canolo.cs e WorldBuilder.cs usano per costruire l'area giocabile (niente piu' piazza finta).

Uso: python3 canolo_nuova.py [--png mappa.png]   (libreria standard; --png richiede Pillow)

FRAME. canolo_geo.py e canolo_osm.json usano x EST, z SUD, origine LAT0/LON0 di canolo_geo. Il LEGGIMI usa un'origine leggermente diversa
(38.332, 16.159556, z NORD): qui si parte sempre da lat/lon e si passa per canolo_geo.proietta, cosi' i due insiemi di dati combaciano.
Conversione LEGGIMI -> frame di canolo_geo: x_g = x_L + (16.159556 - LON0) * KX,  z_g = -(z_L + (38.332 - LAT0) * KZ).

TRASFORMAZIONE OSM -> UNITY (rotazione + traslazione, uguale in Canolo.cs ToU/ToOsm). Con (E, N) = (x_g, -z_g):
    x_u = cos(rot)*E - sin(rot)*N + TX        z_u = sin(rot)*E + cos(rot)*N + TZ        (il nord e' ruotato di 'rot', nessuno specchio)
scelta perche' la sagoma vera della bottega coincida con il negozio di WorldBuilder: la fronte della fila di case (OSM) colpita dall'asse di Via Manzoni
oltre Viale Europa (foto 04: dalla via si vede in asse la facciata rossa) va a z = -0,45 con la normale verso -z, e il suo punto in asse con Via Manzoni
va a x = 3 (centro del guscio). Risultato: Viale Europa corre lungo x (z ~ -6), le case stanno a z > 0, Via Manzoni scende verso -z, il bar sta di fronte alla bottega.

BOTTEGA = Alimentari Stilo, Viale Europa 28: in OSM e' un pezzo della fila di case (un solo poligono, id stampato dallo script) a nord di Viale Europa, sul fronte
Via Manzoni. Foto 03/04: facciata rossa con veranda vetrata, ocra a destra (casa del protagonista, "casa_ocra"), grigia a sinistra ("casa_grigia").
BAR = punto OSM amenity=bar del frame LEGGIMI (26.2, -91.9): a sud di Viale Europa, ~30 m a est di Via Manzoni, di fronte alla bottega; il chiosco con
fontana e tettoia occupa l'impronta OSM che lo contiene. Il kiosk lontano (-298, 169) e' ignorato. La pineta sta dietro il chiosco (foto 06).

Viale Europa viene raddrizzata nella finestra giocabile (z = -6: il cordolo nord dista 2,25 m dalla facciata) e rientra sul tracciato OSM entro ~35 m.
Dati: (c) OpenStreetMap contributors (ODbL)."""
import json
import math
import random
import sys
from pathlib import Path

import canolo_geo as geo

QUI = Path(__file__).resolve().parent
RADICE = QUI.parents[2]
GEOJSON = RADICE / 'design' / 'paese_canolo_nuova' / 'paese_export' / 'dati_osm'
OSM = RADICE / 'Assets' / 'Resources' / 'canolo_osm.json'
USCITA = RADICE / 'Assets' / 'Resources' / 'canolo_nuova.json'

PORTA_U = (3.0, -0.45)          # dove va il centro della fronte della bottega in Unity (centro e facciata del guscio)
R_ZONA = 300.0                  # le strade entro questo raggio (segmenti) le disegna canolo_nuova.json, le altre canolo_osm.json
X_WIN = (-58.0, 62.0)           # finestra giocabile lungo Viale Europa
TAPER = 32.0                    # Viale Europa rientra sul tracciato OSM in 32 m oltre la finestra
Z_EUROPA = -6.0                 # asse di Viale Europa nella finestra (il cordolo nord dista 2,25 m dalla facciata: spazio per i tavolini della bottega)
W_EUROPA = 6.6                  # carreggiata (LEGGIMI: 6-7 m)
Z_CN, Z_CS = Z_EUROPA + W_EUROPA / 2, Z_EUROPA - W_EUROPA / 2   # cordoli nord e sud (-2,7 / -9,3)
Z_FRONTE = PORTA_U[1]           # piano delle facciate sulla fila nord
WIDTH = {'Viale Europa': W_EUROPA, 'Via Manzoni': 5.6, 'Via Bernardino Telesio': 5.2, 'Via Quattro Novembre': 5.2}   # asfalto; le altre: RoadWidth in Canolo.cs
X_MANZONI = (-1.8, 9.8)         # corridoio giocabile su Via Manzoni
Z_MANZONI_FINE = -42.0
Z_PIAZZALE = -13.9              # il piazzale davanti al chiosco arriva fin qui (fronte dei sedili del chiosco)
X_PIAZZALE = (9.8, 46.2)
CHIOSCO_X, CHIOSCO_Z = 37.5, -15.0   # centro della porta del chiosco (spostato di ~3 m a sud rispetto al punto OSM: spazio per il piazzale)
BAR_OSM_LEGGIMI = (26.2, -91.9)
LEGGIMI_LAT0, LEGGIMI_LON0 = 38.332, 16.159556

# case a schiera: (x centro, larghezza) lungo la fila nord; 0 = ocra (7 m), 1 = grigia (7 m) sono modelli a parte
GRIGIA_X, OCRA_X = -3.9, 9.9
SCHIERE_X = [-10.4, -16.4, -22.4, -30.4, -36.4, 16.4, 22.4, 28.4, 34.4, 40.4, 52.6]
PORTA_OCRA_DX = 2.3             # la porta della casa ocra sta a x locale 2,3 (bottega_nuova.py: cx = 2.3)

# pineta: rettangoli (xmin, zmin, xmax, zmax) in Unity
PINETA = [(11.0, -96.0, 19.0, -16.0), (19.0, -96.0, 40.0, -23.0)]


# ---------------- geometria piana (x, z) ----------------

def sub(a, b): return (a[0] - b[0], a[1] - b[1])
def dot(a, b): return a[0] * b[0] + a[1] * b[1]
def norm(a): return math.hypot(a[0], a[1])
def unit(a):
    n = norm(a)
    return (a[0] / n, a[1] / n)


def pt_seg(p, a, b):
    d = sub(b, a)
    t = 0 if dot(d, d) == 0 else max(0, min(1, dot(sub(p, a), d) / dot(d, d)))
    return norm(sub(p, (a[0] + d[0] * t, a[1] + d[1] * t))), t


def dist_poly(p, pts):
    return min(pt_seg(p, pts[i], pts[i + 1])[0] for i in range(len(pts) - 1))


def obb(poly):
    """Rettangolo minimo orientato: (centro, u, v, w, d) con u asse lungo, w >= d."""
    best = None
    for k in range(len(poly)):
        e = sub(poly[(k + 1) % len(poly)], poly[k])
        if norm(e) < 1e-4:
            continue
        u = unit(e)
        v = (-u[1], u[0])
        a = [dot(p, u) for p in poly]
        b = [dot(p, v) for p in poly]
        ar = (max(a) - min(a)) * (max(b) - min(b))
        if best is None or ar < best[0]:
            best = (ar, u, v, min(a), max(a), min(b), max(b))
    _, u, v, a0, a1, b0, b1 = best
    c = ((a0 + a1) / 2 * u[0] + (b0 + b1) / 2 * v[0], (a0 + a1) / 2 * u[1] + (b0 + b1) / 2 * v[1])
    w, d = a1 - a0, b1 - b0
    if d > w:
        u, v, w, d = v, u, d, w
    return c, u, v, w, d


def centroid(poly):
    return (sum(p[0] for p in poly) / len(poly), sum(p[1] for p in poly) / len(poly))


# ---------------- dati ----------------

def load(nome):
    return json.load(open(GEOJSON / nome, encoding='utf-8'))['features']


def xz(lon, lat):
    return geo.proietta(lat, lon)


def prop(f, k):
    return f['properties'].get(k)


def nome_strada(f):
    n = prop(f, 'name')
    if isinstance(n, str) and n.startswith('['):     # "['Viale Europa' 'Via Quattro Novembre']" oppure "['Viale Europa']"
        return n[2:].split("'")[0]
    return n[0] if isinstance(n, list) and n else n


def leggi():
    edifici = [{'idx': i, 'pts': [xz(*p) for p in f['geometry']['coordinates'][0]][:-1]} for i, f in enumerate(load('r_edifici_vicini.geojson'))]
    strade = []
    for nome, grp in (('r_strade_di_interesse.geojson', 'interesse'), ('r_strade_vicine.geojson', 'vicine')):
        for f in load(nome):
            strade.append({'gruppo': grp, 'nome': nome_strada(f), 'pts': [xz(*p) for p in f['geometry']['coordinates']]})
    bar = None
    for f in load('r_verde_e_luoghi.geojson'):
        if f['geometry']['type'] == 'Point' and prop(f, 'amenity') == 'bar':
            bar = xz(*f['geometry']['coordinates'])
    return edifici, strade, bar


def trova_bottega(edifici, strade):
    """Bottega = la fila di case colpita dall'asse di Via Manzoni oltre Viale Europa. Ritorna (edificio, giunzione J, direzione di Manzoni dalla giunzione)."""
    europa = [s for s in strade if s['gruppo'] == 'interesse' and s['nome'] == 'Viale Europa']
    manz = [s for s in strade if s['gruppo'] == 'interesse' and s['nome'] == 'Via Manzoni']
    best = None
    for m in manz:
        for end, other in ((m['pts'][0], m['pts'][1]), (m['pts'][-1], m['pts'][-2])):
            d = min(dist_poly(end, e['pts']) for e in europa)
            if best is None or d < best[0]:
                best = (d, end, unit(sub(other, end)))
    _, J, mdir = best
    ax = (-mdir[0], -mdir[1])
    hit = None
    for e in edifici:
        for k in range(len(e['pts'])):
            a, b = e['pts'][k], e['pts'][(k + 1) % len(e['pts'])]
            dx, dz = b[0] - a[0], b[1] - a[1]
            den = ax[0] * dz - ax[1] * dx
            if abs(den) < 1e-9:
                continue
            t = ((a[0] - J[0]) * dz - (a[1] - J[1]) * dx) / den
            s = ((a[0] - J[0]) * ax[1] - (a[1] - J[1]) * ax[0]) / den
            if 0 <= s <= 1 and 0 < t < 30 and (hit is None or t < hit[0]):
                hit = (t, e)
    assert hit, "nessun edificio sull'asse di Via Manzoni"
    return hit[1], J, mdir


def catena(europa, J):
    """Viale Europa come un'unica polilinea ordinata (i tratti del geojson compaiono nei due versi)."""
    seg = set()
    for e in europa:
        for a, b in zip(e['pts'], e['pts'][1:]):
            seg.add(frozenset((tuple(round(x, 3) for x in a), tuple(round(x, 3) for x in b))))
    adj = {}
    for s in seg:
        a, b = tuple(s)
        adj.setdefault(a, []).append(b)
        adj.setdefault(b, []).append(a)
    start = min(adj, key=lambda n: norm(sub(n, J)))

    def cammina(prev, cur):
        out = [cur]
        while True:
            nxt = [n for n in adj[cur] if n != prev]
            if not nxt:
                return out
            prev, cur = cur, nxt[0]
            out.append(cur)
    nb = adj[start]
    a = cammina(start, nb[0])
    b = cammina(start, nb[1]) if len(nb) > 1 else []
    return list(reversed(b)) + [start] + a


def trasformazione(bott, J, ch, strade_europa):
    c, u, v, w, d = obb(bott['pts'])
    lati = []
    for sgn in (1, -1):
        m = (c[0] + v[0] * sgn * d / 2, c[1] + v[1] * sgn * d / 2)
        lati.append((dist_poly(m, ch), m, (v[0] * sgn, v[1] * sgn)))
    _, _, n = min(lati)                       # normale della fronte verso la strada, in (x, z) di canolo_geo
    p0 = (c[0] + n[0] * d / 2, c[1] + n[1] * d / 2)
    dl = (-n[0], -n[1])                       # sguardo di chi sta in strada e guarda la facciata
    t_ = unit((-dl[1], dl[0]))                # la sua destra (in x est, z sud)
    FC = (p0[0] + t_[0] * dot(sub(J, p0), t_), p0[1] + t_[1] * dot(sub(J, p0), t_))   # fronte, in asse con Via Manzoni
    nE, nN = n[0], -n[1]
    rot = math.degrees(math.atan2(-1, 0)) - math.degrees(math.atan2(nN, nE))         # la normale deve andare a (0, -1)
    cs, sn = math.cos(math.radians(rot)), math.sin(math.radians(rot))
    FE, FN = FC[0], -FC[1]
    tx = PORTA_U[0] - (cs * FE - sn * FN)
    tz = PORTA_U[1] - (sn * FE + cs * FN)
    return rot, tx, tz


# ---------------- costruzione ----------------

def calcola():
    """(rot gradi, TX, TZ) della trasformazione OSM -> Unity, dai soli geojson (la usa anche canolo_v5.py)."""
    edifici, strade, bar = leggi()
    bott, J, _ = trova_bottega(edifici, strade)
    europa = [s for s in strade if s['gruppo'] == 'interesse' and s['nome'] == 'Viale Europa']
    ch = catena(europa, J)
    return trasformazione(bott, J, ch, europa)


def main():
    edifici, strade, bar = leggi()
    bott, J, _ = trova_bottega(edifici, strade)
    europa = [s for s in strade if s['gruppo'] == 'interesse' and s['nome'] == 'Viale Europa']
    ch = catena(europa, J)
    rot, tx, tz = trasformazione(bott, J, ch, europa)
    cs, sn = math.cos(math.radians(rot)), math.sin(math.radians(rot))

    def U(p):
        return (cs * p[0] + sn * p[1] + tx, sn * p[0] - cs * p[1] + tz)

    osm = json.load(open(OSM, encoding='utf-8'))
    # id OSM dell'edificio (canolo_osm.json) piu' vicino per centroide a un poligono dei geojson
    def id_osm(pts):
        c = centroid(pts)
        e = min(osm['edifici'], key=lambda e: norm(sub(centroid(e['pts'][:-1]), c)))
        assert norm(sub(centroid(e['pts'][:-1]), c)) < 1.0, 'edificio geojson senza corrispondente in canolo_osm.json'
        return e['id']

    id_bottega = id_osm(bott['pts'])
    # bar: punto OSM amenity=bar; controllo contro il valore del LEGGIMI (origine diversa)
    kx, kz = 111320.0 * math.cos(math.radians(LEGGIMI_LAT0)), 110574.0
    bar_L = ((geo.LON0 + bar[0] / geo.KX - LEGGIMI_LON0) * kx, (geo.LAT0 - bar[1] / geo.KZ - LEGGIMI_LAT0) * kz)
    assert abs(bar_L[0] - BAR_OSM_LEGGIMI[0]) < 1.0 and abs(bar_L[1] - BAR_OSM_LEGGIMI[1]) < 1.0, bar_L
    bar_u = U(bar)
    id_bar = None
    for e in edifici:                         # impronta OSM che contiene (o sta a meno di 3 m dal) punto del bar = chiosco + fontana + tettoia
        if dist_poly(bar, e['pts'] + [e['pts'][0]]) < 3 or _dentro(bar, e['pts']):
            id_bar = id_osm(e['pts'])

    # ---- Viale Europa raddrizzata: spostamento in z che dipende da x (e dalla distanza dall'asse per le strade che vi si innestano)
    chU = sorted((U(p) for p in ch), key=lambda p: p[0])

    def z_europa(x):
        for a, b in zip(chU, chU[1:]):
            if a[0] <= x <= b[0]:
                return a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0])
        return chU[0][1] if x < chU[0][0] else chU[-1][1]

    def w_taper(x):
        if X_WIN[0] <= x <= X_WIN[1]:
            return 1.0
        t = (X_WIN[0] - x if x < X_WIN[0] else x - X_WIN[1]) / TAPER
        return math.cos(min(1.0, t) * math.pi / 2) ** 2

    def sposta(p, nome):
        x, z = p
        w = w_taper(x)
        if w <= 0:
            return p
        if nome != 'Viale Europa':
            dch = dist_poly(p, chU)
            w *= max(0.0, 1 - dch / 8.0)
            if w <= 0:
                return p
        return (x, z + w * (Z_EUROPA - z_europa(x)))

    strade_out = []
    for s in osm['strade']:
        nome = s['tag'].get('name')
        pts = [U((a, b)) for a, b in s['pts']]
        if nome == 'Viale Europa':            # raddensata (5 m) nella zona dove viene spostata
            dens = []
            for a, b in zip(pts, pts[1:]):
                n = max(1, int(norm(sub(b, a)) / 5)) if min(abs(a[0]), abs(b[0])) < X_WIN[1] + TAPER + 20 else 1
                dens += [(a[0] + (b[0] - a[0]) * k / n, a[1] + (b[1] - a[1]) * k / n) for k in range(n)]
            dens.append(pts[-1])
            pts = dens
        pts = [sposta(p, nome) for p in pts]
        # segmenti con il punto medio entro R_ZONA dalla bottega: li disegna questo file (la stessa regola e' in Canolo.cs per canolo_osm.json)
        run = []
        for a, b in zip(pts, pts[1:]):
            dentro = norm(sub(((a[0] + b[0]) / 2, (a[1] + b[1]) / 2), PORTA_U)) < R_ZONA
            if dentro:
                if not run:
                    run = [a]
                run.append(b)
            elif run:
                strade_out.append({'nome': nome or '', 'hw': s['tag'].get('highway', ''), 'w': WIDTH.get(nome, 0), 'pts': [[round(q[0], 2), round(q[1], 2)] for q in run]})
                run = []
        if run:
            strade_out.append({'nome': nome or '', 'hw': s['tag'].get('highway', ''), 'w': WIDTH.get(nome, 0), 'pts': [[round(q[0], 2), round(q[1], 2)] for q in run]})

    manz_x = lambda z: 3.0 + (Z_EUROPA - z) * 0.0232     # Via Manzoni: da (3, -6) a (5,3, -103,7)

    # ---- area giocabile (poligono, invisibile ai colpi: barriere) e piazzale
    area = [(X_WIN[0], Z_FRONTE - 0.15), (X_WIN[1], Z_FRONTE - 0.15), (X_WIN[1], Z_CS - 1.5), (X_PIAZZALE[1], Z_CS - 1.5), (X_PIAZZALE[1], Z_PIAZZALE),
            (X_PIAZZALE[0], Z_PIAZZALE), (X_MANZONI[1], Z_MANZONI_FINE), (X_MANZONI[0], Z_MANZONI_FINE), (X_MANZONI[0], Z_CS - 1.35), (X_WIN[0], Z_CS - 1.35)]
    piazzale = [(X_PIAZZALE[0], Z_CS), (X_PIAZZALE[1], Z_CS), (X_PIAZZALE[1], Z_PIAZZALE), (X_PIAZZALE[0], Z_PIAZZALE)]

    arredo = []
    def metti(m, x, z, yaw=0.0, **k):
        d = {'m': 'nuova/' + m, 'x': round(x, 2), 'z': round(z, 2), 'yaw': round(yaw, 1)}
        d.update(k)
        arredo.append(d)
        return d

    gap = (0.2, 6.6)                                    # varco di Via Manzoni nella sponda sud
    manzoni_x_mid = manz_x(Z_CS)
    # cordolo + marciapiede: lato nord (case) e lato sud (parco / piazzale / est), moduli da 2 m che seguono il terreno
    x = X_WIN[0] + 1
    while x < X_WIN[1]:
        metti('cordolo_marciapiede', x, Z_CN, 0, t=1)
        if not (gap[0] < x < gap[1]) and not (X_PIAZZALE[0] < x < X_PIAZZALE[1]):
            metti('cordolo_marciapiede', x, Z_CS, 180, t=1)
        x += 2
    marciapiedi = [{'a': [[X_WIN[0], Z_CN], [X_WIN[1], Z_CN]], 'b': [[X_WIN[0], Z_FRONTE], [X_WIN[1], Z_FRONTE]]},
                   {'a': [[X_WIN[0], Z_CS], [gap[0], Z_CS]], 'b': [[X_WIN[0], Z_CS - 1.5], [gap[0], Z_CS - 1.5]]},
                   {'a': [[gap[1], Z_CS], [X_PIAZZALE[0], Z_CS]], 'b': [[gap[1], Z_CS - 1.5], [X_PIAZZALE[0], Z_CS - 1.5]]},
                   {'a': [[X_PIAZZALE[1], Z_CS], [X_WIN[1], Z_CS]], 'b': [[X_PIAZZALE[1], Z_CS - 1.5], [X_WIN[1], Z_CS - 1.5]]}]
    # muretto a secco con ringhiera verde: lato sud (parco giochi) e lungo il lato ovest di Via Manzoni (foto 04)
    x = X_WIN[0] + 1
    while x < gap[0] - 1:
        metti('muretto_ringhiera', x, Z_CS - 1.65, 0, t=1)
        x += 2
    z = Z_CS - 3.0
    while z > Z_MANZONI_FINE + 1:
        metti('muretto_ringhiera', X_MANZONI[0] - 0.15, z, 90, t=1)
        z -= 2
    # case: fila nord. Grigia a sinistra e ocra a destra della bottega (S2); le schiere dove OSM ha edifici sul viale
    for nome, cx in (('casa_grigia', GRIGIA_X), ('casa_ocra', OCRA_X)):
        metti(nome, cx, Z_FRONTE, 0, zg=Z_CN, dy=0.15, blocco=[7.0, 9.5, 8.0])
    for i, cx in enumerate(SCHIERE_X):
        metti('casa_schiera_%d' % (i % 4), cx, Z_FRONTE, 0, zg=Z_CN, dy=0.15, blocco=[6.0, 9.3, 8.0])
    # lampioni verdi ogni ~26 m, alternati (nord: braccio verso la strada = -z; sud: ruotati di 180)
    lampioni = [(-52, 'N'), (-27, 'S'), (-2, 'N'), (24, 'N'), (50, 'S')]
    for lx, lato in lampioni:
        metti('lampione_verde', lx, Z_CN + 0.4 if lato == 'N' else Z_CS - 0.4, 0 if lato == 'N' else 180, dy=0.15, luce=1)
    # segnaletica: cartello di dare precedenza al varco di Via Manzoni, scritte a terra (un filo sopra l'asfalto, lungo la strada)
    metti('cartello_precedenza', gap[0] - 0.7, Z_CS - 0.8, 0, dy=0.15)
    metti('scritta_viale_europa', -34, Z_EUROPA + 1.65, 90, dy=0.12)
    metti('scritta_viale_europa', 33, Z_EUROPA - 1.65, 270, dy=0.12)
    metti('scritte_incrocio', manz_x(-17), -17, 90, dy=0.12)
    metti('piazzale_scritte', 28, (Z_CS + Z_PIAZZALE) / 2 - 0.2, 0, dy=0.12)
    # parco giochi, tettoia in tegole e cedri sul lato ovest di Via Manzoni, dietro il muretto
    metti('parco_giochi', -9.0, -18.0, 0, blocco=[8.0, 6.0, 2.3])
    metti('tettoia_tegole', -8.0, -33.0, 180, blocco=[7.4, 5.6, 3.7])
    metti('cedro_0', -3.6, -13.0, 20)
    metti('cedro_1', -13.5, -27.0, 140)
    metti('cedro_0', -12.5, -38.0, 260)
    metti('cedro_1', -28.0, -12.2, 70)
    metti('panchina', -2.9, Z_CS - 0.9, 180, dy=0.15)
    metti('panchina', 20.0, Z_CS - 0.9, 180)
    # laghetto ai posti veri attorno al chiosco (S3): chiosco, fontana e tettoia in fila (fronte verso la strada), scalinata della pineta
    metti('chiosco_bar', CHIOSCO_X, CHIOSCO_Z, 180, blocco=[10.5, 4.9, 3.6, -0.15, 2.45])
    metti('fontana_tettoia', CHIOSCO_X - 8.0, CHIOSCO_Z - 0.6, 180, blocco=[3.2, 2.1, 2.9])
    metti('tettoia_legno', CHIOSCO_X - 13.2, CHIOSCO_Z - 1.0, 180, blocco=[5.2, 3.2, 4.0])
    metti('scalinata_steccato', 14.5, Z_PIAZZALE - 0.6, 180)

    # ---- pineta fitta: tronchi ogni 2-3 m con jitter, chiome che si toccano, niente sottobosco
    rng = random.Random(1990)
    alberi = []
    for (x0, z0, x1, z1) in PINETA:
        gx = x0 + 1.2
        while gx < x1 - 0.8:
            gz = z0 + 1.2
            while gz < z1 - 0.8:
                alberi.append([round(gx + rng.uniform(-.8, .8), 2), round(gz + rng.uniform(-.8, .8), 2), rng.randrange(3), round(rng.uniform(.85, 1.2), 2), rng.randrange(360)])
                gz += 2.6
            gx += 2.6

    # ---- edifici OSM sostituiti dai modelli nuovi (bottega, case, chiosco) o coperti dalla pineta
    def in_rect(c, r):
        return r[0] <= c[0] <= r[2] and r[1] <= c[1] <= r[3]
    rect_sost = [(-45, 0, 60, 16), (19, -26, 45, -8)] + [(r[0] - 2, r[1], r[2] + 2, r[3]) for r in PINETA]
    sostituiti = []
    for e in osm['edifici']:
        pts = [U(p) for p in e['pts'][:-1]]
        c, _, _, _, _ = obb(pts)
        if any(in_rect(c, r) for r in rect_sost):
            sostituiti.append(e['id'])

    por_bar = {'x': CHIOSCO_X, 'z': CHIOSCO_Z, 'yaw': 180.0, 'uscita': {'x': CHIOSCO_X, 'z': CHIOSCO_Z + 1.9, 'yaw': 0.0}}
    por_casa = {'x': round(OCRA_X + PORTA_OCRA_DX, 2), 'z': Z_FRONTE - 0.05, 'yaw': 0.0, 'uscita': {'x': round(OCRA_X + PORTA_OCRA_DX, 2), 'z': -1.5, 'yaw': 180.0}}
    out = {
        'trasformazione': {'rot': round(rot, 4), 'tx': round(tx, 3), 'tz': round(tz, 3)},
        'zona': {'cx': PORTA_U[0], 'cz': PORTA_U[1], 'r': R_ZONA},
        'bottega': {'id_osm': id_bottega, 'porta': {'x': PORTA_U[0], 'z': PORTA_U[1]}},
        'casa': {'id_osm': id_bottega, 'modello': 'casa_ocra', 'porta': por_casa},
        'bar': {'id_osm_impronta': id_bar, 'punto_osm_unity': [round(bar_u[0], 2), round(bar_u[1], 2)], 'porta': por_bar},
        'area': [[round(a, 2), round(b, 2)] for a, b in area],
        'piazzale': [[round(a, 2), round(b, 2)] for a, b in piazzale],
        'piazzale_z': [Z_CS, Z_PIAZZALE],
        'pineta': [list(r) for r in PINETA],
        'marciapiedi': marciapiedi,
        'strade': strade_out,
        'arredo': arredo,
        'alberi': alberi,
        'sostituiti': sostituiti,
    }
    USCITA.write_text(json.dumps(out, separators=(',', ':')), encoding='utf-8')
    print('rot %.4f tx %.3f tz %.3f' % (rot, tx, tz))
    print('bottega: id OSM %s (fila di case, Alimentari Stilo); casa del protagonista: casa_ocra nella stessa fila' % id_bottega)
    print('bar: punto OSM -> Unity (%.1f, %.1f); impronta OSM id %s; chiosco a (%.1f, %.1f)' % (bar_u[0], bar_u[1], id_bar, CHIOSCO_X, CHIOSCO_Z))
    print('edifici sostituiti', sostituiti, '| strade', len(strade_out), '| arredo', len(arredo), '| alberi pineta', len(alberi), '| KB', USCITA.stat().st_size // 1024)
    if '--png' in sys.argv:
        png(sys.argv[sys.argv.index('--png') + 1], U, edifici, out)


def _dentro(p, poly):
    r = False
    j = len(poly) - 1
    for i in range(len(poly)):
        a, b = poly[i], poly[j]
        if (a[1] > p[1]) != (b[1] > p[1]) and p[0] < (b[0] - a[0]) * (p[1] - a[1]) / (b[1] - a[1]) + a[0]:
            r = not r
        j = i
    return r


def png(dest, U, edifici, out):
    from PIL import Image, ImageDraw
    X0, X1, Z0, Z1, S = -110, 100, -100, 30, 7
    im = Image.new('RGB', (int((X1 - X0) * S), int((Z1 - Z0) * S)), (235, 235, 225))
    d = ImageDraw.Draw(im)
    P = lambda p: ((p[0] - X0) * S, (Z1 - p[1]) * S)
    for e in edifici:
        d.polygon([P(U(p)) for p in e['pts']], fill=(225, 190, 150), outline=(120, 60, 20))
    for s in out['strade']:
        d.line([P(p) for p in s['pts']], fill=(110, 110, 150), width=max(2, int((s['w'] or 4) * S)))
    d.polygon([P(p) for p in out['piazzale']], fill=(110, 110, 150))
    for r in out['pineta']:
        d.rectangle([P((r[0], r[3])), P((r[2], r[1]))], fill=(170, 210, 170))
    for t in out['alberi']:
        q = P(t)
        d.ellipse([q[0] - 4, q[1] - 4, q[0] + 4, q[1] + 4], fill=(30, 110, 40))
    for a in out['arredo']:
        q = P((a['x'], a['z']))
        col = (200, 60, 60) if 'casa' in a['m'] or 'chiosco' in a['m'] else (60, 60, 200)
        d.ellipse([q[0] - 3, q[1] - 3, q[0] + 3, q[1] + 3], fill=col)
    d.polygon([P(p) for p in out['area']], outline=(255, 0, 0))
    im.save(dest)


if __name__ == '__main__':
    main()
