#!/usr/bin/env python3
"""Canolo Nuova (Viale Europa, bottega Alimentari da Anna, chiosco-bar, pineta): dai geojson di design/paese_canolo_nuova/paese_export/dati_osm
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

BOTTEGA = Alimentari da Anna, Viale Europa 28: in OSM e' un pezzo della fila di case (un solo poligono, id stampato dallo script) a nord di Viale Europa, sul fronte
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
WIDTH = {'Viale Europa': W_EUROPA, 'Via Manzoni': 5.6, 'Via Bernardino Telesio': 5.2, 'Via Quattro Novembre': 6.4}   # asfalto; le altre: RoadWidth in Canolo.cs (Via Quattro Novembre: carreggiata ~6,5 m come nelle foto)
X_MANZONI = (-1.8, 9.8)         # corridoio giocabile su Via Manzoni
Z_MANZONI_FINE = -42.0
Z_PIAZZALE = -15.3              # il piazzale arriva sotto il fronte del chiosco (la porta sta a -15,0)
X_PIAZZALE = (9.8, 46.2)
CHIOSCO_X, CHIOSCO_Z = 27.0, -15.0   # centro della porta del chiosco: di fronte alla bottega (decisione di Francesco), ordine come foto 06: chiosco, fontana, scalinata, Via Manzoni; ~5 m di prato fra chiosco e fontana (R1 N4)
FONTANA_DX, SCALINATA_DX = 11.0, 15.5   # fontana e scalinata a ovest del chiosco (la soglia della scarpata in Canolo.Scarpata sta a x 13,3: bordo est della scalinata)
BAR_OSM_LEGGIMI = (26.2, -91.9)
LEGGIMI_LAT0, LEGGIMI_LON0 = 38.332, 16.159556

# case a schiera: (x centro, larghezza) lungo la fila nord; 0 = ocra (7 m), 1 = grigia (7 m) sono modelli a parte
GRIGIA_X, OCRA_X = -3.9, 9.9
SCHIERE_X = [-10.4, -16.4, -22.4, -30.4, -36.4, 16.4, 22.4, 28.4, 34.4, 40.4]
SCHIERE_I = [4, 5, 1, 2, 3, 1, 2, 3, 4, 5]     # variante casa_schiera_<i> (F2: 0=26 ocra, 1=24, 2=22, 3=20, 4=18 grigia, 5=16 grigia; la 0 e' la casa_ocra): verso est 24,22,20,18,16
# A ovest della bottega i civici SALGONO (30, 32, 34, 36, 38), ma i modelli esistenti portano solo 16..26: si prova prima casa_schiera_<i>_<civico> (modelli da produrre, vedi NOTA G1) e si ripiega
# sulla variante esistente (nessun errore se manca). NOTA G1 (viale_europa_nuova.py): servono casa_schiera_4_30, casa_schiera_5_32, casa_schiera_1_34, casa_schiera_2_36, casa_schiera_3_38 = stesse case
# con il civico 30..38 al posto del numero della variante; a est (16.4..40.4) i civici 24..16 sono gia' giusti.
CIVICI_OVEST = {-10.4: 30, -16.4: 32, -22.4: 34, -30.4: 36, -36.4: 38}
# Oltre il 16 (x > 46) i civici proseguono 14, 12, 10, ma non ci sono modelli con quei numeri: prima si riusavano 22, 20, 24 (civici doppi lungo il viale). Si prova casa_schiera_<i>_<civico> (da
# produrre) e si ripiega su casa_grigia (7 m, senza numero), quindi passo 7 m. Quando i modelli 14/12/10 esistono si puo' riportare il passo a 6 m.
EST_OLTRE = [(52.6, 'casa_schiera_4_14'), (58.6, 'casa_schiera_5_12'), (64.6, 'casa_schiera_1_10')]
CIVICO_MODELLO = dict(zip(('casa_schiera_%d' % i for i in range(6)), (26, 24, 22, 20, 18, 16)))   # civico stampato dalle varianti senza suffisso
GAP_N = [(-47.5, -40.5), (-58.5, -52.5)]   # innesti a nord: Via Volta (x ~ -44) e la stradina (x ~ -55,5)
GAP_S = [(44.0, 49.5)]                      # innesto a sud: Via Carducci (x ~ 46,5)
LAMPIONI_X = [-51, -26, -1, 24, 49]         # tutti sul lato case, passo 25 m (foto 01-02)
EXT = 40.0                                  # cordoli prolungati oltre la finestra giocabile (solo visivi)
PORTA_OCRA_DX = 2.3             # la porta della casa ocra sta a x locale 2,3 (bottega_nuova.py: cx = 2.3)

FASCE = [((-13.0, -98.0, -1.0, -38.0), 2.9, 1.0), ((47.0, -52.0, 60.0, -12.0), 2.9, 1.0)]   # altre fasce di pineta lungo il lato sud: (rettangolo, passo, densita')
# Bosco lontano (solo pini LOD, visti da lontano come un muro scuro). Orientamento (R2): Unity +x = NO del satellite, +z = SO. La pineta continua del satellite sta (1) oltre la Traversa (SP 85,
# z ~ 37..80 dietro la fila della bottega: in Unity a NORD delle case) e (2) oltre Via Campanella (in Unity a sud-est, x - z > 340). Il centro (Leopardi, Fermi, Galilei, Bandiera: cortili e orti)
# resta senza pini: filtro x - z e distanza dagli edifici.
BOSCO_N = ((-100.0, -520.0, 420.0, -140.0), 8.5, .9)        # oltre Via Campanella
BOSCO_SO = ((-260.0, 40.0, 340.0, 140.0), 5.2, .85)         # oltre la Traversa: fascia di ~100 m
BOSCO_DIST_EDIFICI = 8.0                                    # nei boschi lontani niente pini a meno di 8 m da un edificio (cortili)

# pineta: rettangoli (xmin, zmin, xmax, zmax) in Unity. A: il blocco dietro chiosco e scalinata (fra Via Manzoni e Via Carducci, fino alla strada a sud)
PINETA = [(12.0, -98.0, 44.0, -21.5)]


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


def leggi_luoghi():
    """Pose di luoghi.json (frame LEGGIMI). Il file e' scritto in cp1252 (non UTF-8): lo si legge come tale."""
    raw = (RADICE / 'Assets' / 'Resources' / 'Models' / 'v5' / 'nuova' / 'luoghi' / 'luoghi.json').read_bytes()
    try:
        txt = raw.decode('utf-8')
    except UnicodeDecodeError:
        txt = raw.decode('cp1252')
    return json.loads(txt)['pose']


def limiti_obj(nome):
    """Impronta (larghezza, profondita', dx, dz) nel frame locale di un modello di luoghi/ dall'obj (x specchiata dall'importer di Unity), o None se l'obj non c'e'."""
    f = RADICE / 'Assets' / 'Resources' / 'Models' / 'v5' / 'nuova' / 'luoghi' / (nome + '.obj')
    if not f.exists():
        return None
    v = [l.split() for l in f.read_text(encoding='utf-8', errors='replace').splitlines() if l.startswith('v ')]
    xs, zs = [-float(a[1]) for a in v], [float(a[3]) for a in v]
    return (round(max(xs) - min(xs), 2), round(max(zs) - min(zs), 2), round((max(xs) + min(xs)) / 2, 2), round((max(zs) + min(zs)) / 2, 2))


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
    # il piazzale entra di 0,5 m sotto il nastro di Viale Europa (bordo sud a Z_CS): niente fessura dove affiora il prato (R1 N6, R2 N1); Canolo.Piazzale lo posa 1 cm sotto la strada
    piazzale = [(X_PIAZZALE[0], Z_CS + 0.5), (X_PIAZZALE[1], Z_CS + 0.5), (X_PIAZZALE[1], Z_PIAZZALE), (X_PIAZZALE[0], Z_PIAZZALE)]

    # ---- edifici OSM sostituiti dai modelli nuovi (bottega, case, chiosco) o coperti dalla pineta
    def in_rect(c, r):
        return r[0] <= c[0] <= r[2] and r[1] <= c[1] <= r[3]
    rect_sost = [(-45, 0, 60, 16), (19, -26, 45, -8)] + [(r[0] - 2, r[1], r[2] + 2, r[3]) for r in PINETA]
    sostituiti = []
    edifici_u = []                    # sagome (Unity) degli edifici OSM che restano: la pineta ci sta a 3,5 m
    for e in osm['edifici']:
        pts = [U(p) for p in e['pts'][:-1]]
        c, _, _, _, _ = obb(pts)
        # Madonna della Neve e Forno da Rosa hanno già modelli propri in luoghi/.
        if e['id'] in (947602172, 947602168) or any(in_rect(c, r) for r in rect_sost):
            sostituiti.append(e['id'])
        else:
            edifici_u.append(pts)

    # ---- arredo
    arredo, esclusi, ingombri = [], [], []     # esclusi: poligoni dove la pineta non pianta alberi; ingombri: rettangoli senza alberi sparsi (luoghi grandi)

    def rotloc(x, z, yaw, lx, lz):
        a = math.radians(yaw)
        return (x + lx * math.cos(a) + lz * math.sin(a), z - lx * math.sin(a) + lz * math.cos(a))

    def impronta(x, z, yaw, w, d, ox=0.0, oz=0.0):
        """Poligono (4 angoli) dell'impronta di un modello: w x d nel frame locale, centro a (ox, oz) dal pivot."""
        return [rotloc(x, z, yaw, ox + sx * w / 2, oz + sz * d / 2) for sx, sz in ((-1, -1), (1, -1), (1, 1), (-1, 1))]

    def metti(m, x, z, yaw=0.0, foot=None, **k):
        """m puo' essere 'a|b': si posa il primo modello che esiste (i modelli nuovi di F1/F2 possono mancare). foot = (w, d, ox, oz): impronta da tenere libera dalla pineta."""
        d = {'m': '|'.join(n if n.startswith('nuova/') else 'nuova/' + n for n in m.split('|')), 'x': round(x, 2), 'z': round(z, 2), 'yaw': round(yaw % 360, 1)}
        d.update(k)
        arredo.append(d)
        if foot:
            esclusi.append(impronta(x, z, yaw, *foot))
        return d

    # asse di Viale Europa (spezzata disegnata da questo file): serve per prolungare i cordoli oltre la finestra giocabile
    asse = sorted((tuple(p) for s in strade_out if s['nome'] == 'Viale Europa' for p in s['pts']), key=lambda p: p[0])

    arco = [0.0]                                        # lunghezza d'arco cumulata dell'asse: i moduli del prolungamento si passano in lunghezza d'arco, non in x (R2 N3)
    for a, b in zip(asse, asse[1:]):
        arco.append(arco[-1] + norm(sub(b, a)))

    def s_di_x(x):
        for i in range(len(asse) - 1):
            a, b = asse[i], asse[i + 1]
            if a[0] <= x <= b[0] and b[0] > a[0]:
                return arco[i] + (x - a[0]) / (b[0] - a[0]) * (arco[i + 1] - arco[i])
        return None

    def asse_s(s):
        """(x, z, angolo) sull'asse alla lunghezza d'arco s; None oltre gli estremi (R2 N3: prima c'era il ripiego z = Z_EUROPA e i cordoli finivano nel prato oltre x 95,69)."""
        for i in range(len(asse) - 1):
            if arco[i] <= s <= arco[i + 1] and arco[i + 1] > arco[i]:
                t = (s - arco[i]) / (arco[i + 1] - arco[i])
                a, b = asse[i], asse[i + 1]
                return a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t, math.atan2(b[1] - a[1], b[0] - a[0])
        return None

    def in_gap(x, gaps):
        return any(a < x < b for a, b in gaps)

    def senza_gap(a, b, gaps):
        """Intervalli (a, b) meno i varchi."""
        segs = [(a, b)]
        for g0, g1 in gaps:
            nuovi = []
            for s0, s1 in segs:
                if g1 <= s0 or g0 >= s1:
                    nuovi.append((s0, s1))
                    continue
                if s0 < g0:
                    nuovi.append((s0, g0))
                if g1 < s1:
                    nuovi.append((g1, s1))
            segs = nuovi
        return segs

    gap = (0.2, X_PIAZZALE[0])                          # varco sulla sponda sud: Via Manzoni (0,2..6,6) e il prato fino al piazzale (niente moduli isolati a x 7 e 9: R2 N11, facevano da isola ai cassonetti)
    # cordolo + marciapiede: lato nord (case, 2,3 m fino al muro) e lato sud (parco / piazzale / est), moduli da 2 m che seguono il terreno. Gli innesti di Via Volta, della stradina
    # e di Via Carducci restano aperti.
    x = X_WIN[0] + 1
    while x < X_WIN[1]:
        if not in_gap(x, GAP_N):
            metti('cordolo_marciapiede_largo|cordolo_marciapiede', x, Z_CN, 0, t=1)
        if not (gap[0] < x < gap[1]) and not (X_PIAZZALE[0] < x < X_PIAZZALE[1]) and not in_gap(x, GAP_S):
            metti('cordolo_marciapiede', x, Z_CS, 180, t=1)
        x += 2
    # prolungamento visivo (niente collider) di ~40 m oltre la finestra, sulla tangente di Viale Europa
    for x_da, sg in ((X_WIN[1] + 1, 1), (X_WIN[0] - 1, -1)):
        s0 = s_di_x(x_da)
        for k in range(int(EXT / 2)):
            r = asse_s(s0 + sg * 2 * k) if s0 is not None else None
            if r is None:                                # fine della polilinea: stop (nessun cordolo fuori dalla strada)
                break
            xe, ze, ang = r
            nx_, nz_ = -math.sin(ang), math.cos(ang)
            yaw = -math.degrees(ang)
            metti('cordolo_marciapiede_largo|cordolo_marciapiede', xe + nx_ * W_EUROPA / 2, ze + nz_ * W_EUROPA / 2, yaw, t=1)
            metti('cordolo_marciapiede', xe - nx_ * W_EUROPA / 2, ze - nz_ * W_EUROPA / 2, yaw + 180, t=1)
    marciapiedi = []
    for a, b in senza_gap(X_WIN[0], X_WIN[1], GAP_N):
        marciapiedi.append({'a': [[a, Z_CN], [b, Z_CN]], 'b': [[a, Z_FRONTE], [b, Z_FRONTE]]})
    for a, b in ((X_WIN[0], gap[0]),) + tuple(senza_gap(X_PIAZZALE[1], X_WIN[1], GAP_S)):
        marciapiedi.append({'a': [[a, Z_CS], [b, Z_CS]], 'b': [[a, Z_CS - 1.5], [b, Z_CS - 1.5]]})
    # muretto basso con ringhiera verde: lato sud (parco giochi, aperto sull'incrocio: dallo scivolo si vede la strada, foto 01/04/05) e lungo il lato ovest di Via Manzoni (foto 04).
    # R2 N4/N12: niente siepe di tuie ne' muretto a secco su Via Manzoni (sono di Viale 4 Novembre, foto 03: vedi sotto) e niente tettoia in legno nel parco.
    x = X_WIN[0] + 1
    while x < gap[0] - 1:
        metti('muretto_ringhiera', x, Z_CS - 1.65, 0, t=1)
        x += 2
    z = Z_CS - 3.0
    while z > Z_MANZONI_FINE + 1:
        metti('muretto_ringhiera', X_MANZONI[0] - 0.15, z, 90, t=1)
        z -= 2
    # estremo est (foto 05 = civico 2): fra Via Carducci e la barriera, muretto con ringhiera e poi la recinzione a nido d'ape a lato giardino; i cassonetti stanno contro il muretto
    NIDO = (53.0, 61.0)
    x = GAP_S[0][1] + 1.0
    while x < NIDO[0]:
        metti('muretto_ringhiera', x, Z_CS - 1.65, 0, t=1)
        x += 2
    xn = NIDO[0] + 1.25
    while xn < NIDO[1]:
        metti('recinzione_nido_ape|muretto_ringhiera', xn, Z_CS - 1.65, 0, t=1)
        xn += 2.5

    # case: fila nord. Grigia a sinistra e ocra a destra della bottega (S2); le schiere dove OSM ha edifici sul viale (varianti di F2, ripiego i % 4)
    for nome, cx in (('casa_grigia', GRIGIA_X), ('casa_ocra', OCRA_X)):
        metti(nome, cx, Z_FRONTE, 0, zg=Z_CN, dy=0.15, blocco=[6.0, 9.5, 8.0])
    for cx, i in zip(SCHIERE_X, SCHIERE_I):
        nome = 'casa_schiera_%d' % i
        if cx in CIVICI_OVEST:                           # ovest: civico 30..38 se il modello c'e', altrimenti la variante esistente (metti('a|b') ripiega in silenzio)
            nome = 'casa_schiera_%d_%d|%s' % (i, CIVICI_OVEST[cx], nome)
        metti(nome, cx, Z_FRONTE, 0, zg=Z_CN, dy=0.15, blocco=[6.0, 9.3, 8.0])
    for cx, nome in EST_OLTRE:
        metti(nome + '|casa_grigia', cx, Z_FRONTE, 0, zg=Z_CN, dy=0.15, blocco=[6.0, 9.5, 8.0])
    # nessun civico doppio lungo il viale (28 = bottega, 26 = casa_ocra, casa_grigia senza numero), controllato sul primo nome di ogni catena; i civici a ovest devono salire con -x
    civici = []
    for a in arredo:
        n0 = a['m'].split('|')[0].split('/')[-1]
        if n0.startswith('casa_schiera_'):
            civici.append((a['x'], int(n0.split('_')[3]) if n0.count('_') == 3 else CIVICO_MODELLO[n0]))
    assert len(set(c for _, c in civici)) == len(civici), civici
    ovest = [c for _, c in sorted(civici) if c >= 30]
    assert ovest == sorted(ovest, reverse=True), civici            # da ovest a est: 38, 36, 34, 32, 30
    # lampioni verdi tutti sul lato case, ogni 25 m, sul filo del cordolo (foto 01-02): braccio verso la strada (-z)
    for lx in LAMPIONI_X:
        metti('lampione_verde', lx, Z_CN + 0.35, 0, dy=0.15, luce=1)
    # cassonetti (foto 05) sempre CONTRO UN MURO, mai su un'isola in mezzo all'incrocio (R2 N11): a nord a filo della facciata (z -1,3) accanto ai varchi di Volta e della stradina,
    # a sud sul marciapiede contro il muretto (z -9,9), subito a est dell'innesto di Via Carducci. Utilitarie anni 90 sul lato di sosta (foto 02/05/06), segnaletica
    metti('cassonetto_verde', -40.2, Z_FRONTE - 0.85, 0, dy=0.15)
    metti('cassonetto_grigio', -51.8, Z_FRONTE - 0.85, 0, dy=0.15)
    metti('cassonetto_verde', GAP_S[0][1] + 1.2, Z_CS - 0.6, 180, dy=0.15)
    metti('cassonetto_grigio', GAP_S[0][1] + 2.6, Z_CS - 0.6, 180, dy=0.15)
    metti('auto_panda', -22.0, -3.95, 90)
    metti('auto_uno', 30.0, -3.95, 90)
    metti('auto_panda', 20.5, -13.0, 80)   # non davanti alla scalinata
    metti('auto_uno', 41.2, -12.6, 300)
    metti('cartello_precedenza', gap[0] - 0.7, Z_CS - 0.8, 0, dy=0.15)
    # parco giochi APERTO (senza recinto ne' tettuccio blu, foto 01/04/05; ripiego sul vecchio parco_giochi), cedri, pini laricio sul lato ovest di Via Manzoni (dietro il muretto)
    metti('parco_giochi_aperto|parco_giochi', -10.5, -21.0, 0, blocco=[6.8, 4.5, 2.34, 0.24, -0.08], foot=(7.0, 4.7, 0.24, -0.08))   # stessa posa del vecchio parco; ingombro dell'obj aperto (6,7 x 4,4 m)
    # i cedri hanno la chioma di ~5,5 m di raggio: tronco a >= 6 m da muretti ed edifici (controllo sotto), pino_laricio_0 a >= 7 m dal cedro_0
    CEDRI = {'cedro_0': (-8.1, -17.1), 'cedro_1': (-8.8, -35.0)}
    metti('cedro_0', *CEDRI['cedro_0'], 20, foot=(7.0, 7.0, 0, 0))
    metti('cedro_1', *CEDRI['cedro_1'], 140, foot=(7.0, 7.0, 0, 0))
    metti('pino_laricio_0', -14.6, -13.4, 20, scala=.95)
    metti('pino_laricio_1', -19.2, -13.4, 140, scala=.9)
    metti('pino_laricio_2', -3.8, -20.6, 260, scala=1.0)
    metti('panchina', -2.9, Z_CS - 0.6, 180, dy=0.15)
    metti('panchina', 20.0, Z_CS - 0.9, 180)
    # R1 N3: niente tettoia_tegole sul piazzale (nella foto 06 a est del chiosco c'e' solo il parcheggio; se Francesco la vuole va addossata a una casa, mai sull'asfalto).
    # laghetto (foto 06, da est a ovest guardando a sud): chiosco, ~5 m di prato con la campata di steccato in diagonale, fontana, scalinata della pineta, poi Via Manzoni.
    # Chiosco di fronte alla bottega (decisione di Francesco); la scarpata (+1,2 m, Canolo.Base) comincia dietro la scalinata e dietro chiosco e fontana
    metti('chiosco_bar', CHIOSCO_X, CHIOSCO_Z, 180, blocco=[10.5, 6.1, 3.6, -0.16, 3.05], foot=(10.6, 8.9, -0.16, 1.7))
    metti('fontana_tettoia', CHIOSCO_X - FONTANA_DX, CHIOSCO_Z - 1.4, 180, blocco=[2.1, 1.95, 1.9, 0, -0.4], foot=(2.2, 2.1, 0, -0.4))
    metti('scalinata_steccato', CHIOSCO_X - SCALINATA_DX, CHIOSCO_Z - 1.2, 180, foot=(3.6, 4.9, 0, 1.4), zg=-15.4)   # in cima parte il sentiero (strada 'footway' x 11,5 -> 20) per area_picnic (24, -38, yaw 120)
    # steccato a croce (modulo 2,5 m) senza 'foot': la pineta lo tiene solo a 1,5 m (steccati), cosi' i pini arrivano a z ~ -24 dietro lo steccato e il chiosco (R1 N9)
    steccati = []                                       # (centro x, z, yaw) dei moduli per il test della pineta
    def steccato(x, z, yaw, **k):
        metti('steccato_croce', x, z, yaw, t=1, **k)
        steccati.append((x, z, yaw))
    for xs in (40.0, 42.5, 45.0):                       # davanti alla pineta e sul ciglio della scarpata (foto 06)
        steccato(xs, Z_PIAZZALE - 1.3, 0)
    for k in range(11):
        steccato(16.5 + 2.5 * k, -22.2, 0)
    steccato(CHIOSCO_X - 8.0, -14.6, 25)                # le due campate in diagonale sul piazzale fra fontana e chiosco, dal ciglio verso l'asfalto (foto 06)
    steccato(CHIOSCO_X - 5.7, -13.6, 25)

    # ---- pineta fitta: tronchi ogni ~3 m con jitter, chiome che si toccano, niente sottobosco. Alberi [x, z, variante, scala, yaw, bordo]: bordo = a meno di 6,5 m da strade, edifici,
    # arredo o dal margine del bosco (pini di bordo con la chioma bassa e fitta, foto 06); alberi che non stanno dentro a edifici, strade o arredo (3,5 m di margine)
    def dist_seg(p, a, b):
        return pt_seg(p, a, b)[0]

    def dist_poly_chiuso(p, pts):
        if _dentro(p, pts):
            return 0.0
        return min(dist_seg(p, pts[i], pts[(i + 1) % len(pts)]) for i in range(len(pts)))

    strade_larg = [(s['pts'], (s['w'] or {'tertiary': 6.0, 'residential': 4.6, 'service': 3.2}.get(s['hw'], 4.6)) / 2) for s in strade_out]

    # bounding box degli edifici (distanze solo dai vicini: il bosco lontano ha migliaia di candidati)
    edifici_bb = [(min(q[0] for q in e), min(q[1] for q in e), max(q[0] for q in e), max(q[1] for q in e), e) for e in edifici_u]

    def dist_edifici(p, lim):
        """Distanza (m) dall'edificio piu' vicino, al massimo 'lim'."""
        d = lim
        for x0, z0, x1, z1, e in edifici_bb:
            if x0 - d < p[0] < x1 + d and z0 - d < p[1] < z1 + d:
                d = min(d, dist_poly_chiuso(p, e))
        return d

    def libero(p, rect):
        """Distanza (m) dal piu' vicino ostacolo (arredo, edificio, strada), al massimo 8,5 m (le soglie usate sono tutte sotto: 3,5 / 4,5 / 6,5)."""
        d = 8.5
        for poly in esclusi:
            d = min(d, dist_poly_chiuso(p, poly))
        d = min(d, dist_edifici(p, d))
        for pts, hw in strade_larg:
            d = min(d, dist_poly(p, pts) - hw)
        return d

    def dist_steccati(p):
        d = 99.0
        for x_, z_, yw_ in steccati:
            d = min(d, dist_seg(p, rotloc(x_, z_, yw_, -1.3, 0), rotloc(x_, z_, yw_, 1.3, 0)))
        return d

    # distanze minime dei cedri: muretti (moduli di 2 m, yaw 0 lungo x, 90 lungo z) ed edifici >= 6 m, pino_laricio_0 >= 7 m dal cedro_0
    mur = [(rotloc(a['x'], a['z'], a['yaw'], -1.0, 0), rotloc(a['x'], a['z'], a['yaw'], 1.0, 0)) for a in arredo if a['m'].endswith('muretto_ringhiera') and a['x'] < 0 and a['z'] < 0]
    for nome_c, pc in CEDRI.items():
        dm, de = min(dist_seg(pc, *m_) for m_ in mur), dist_edifici(pc, 99.0)
        assert dm >= 6.0 and de >= 6.0, (nome_c, dm, de)
    p0 = next(a for a in arredo if a['m'].endswith('pino_laricio_0'))
    assert math.hypot(p0['x'] - CEDRI['cedro_0'][0], p0['z'] - CEDRI['cedro_0'][1]) >= 7.0

    rng = random.Random(1990)
    alberi = []

    def riempi(rect, passo, densita=1.0, filtro=None, da_edifici=0.0, nord=None):
        """Pini sulla griglia del rettangolo. filtro(p) = False scarta il punto; da_edifici = distanza minima dagli edifici (cortili del paese: niente pini);
        nord = distanza della prima fila dal margine nord (z max): la griglia parte da li' invece che dal margine sud (R1 N9: la prima fila dietro gli steccati sta a ~1,5-2 m, senza fascia vuota)."""
        gx = rect[0] + 1.2
        while gx < rect[2] - 0.8:
            gz = rect[1] + 1.2
            if nord is not None:
                gz = rect[3] - nord - passo * int((rect[3] - nord - gz) / passo)
            while gz < rect[3] - 0.8:
                p = (gx + rng.uniform(-.9, .9), gz + rng.uniform(-.9, .9))
                gz += passo
                for _ in range(4):                          # un pino finito a meno di 1,5 m dallo steccato si sposta indietro (-z) invece di lasciare un buco nella fila
                    if dist_steccati(p) >= 1.5:
                        break
                    p = (p[0], p[1] - 0.4)
                v, s_, yw = rng.randrange(3), rng.uniform(.9, 1.05), rng.randrange(360)
                if rng.random() > densita:
                    continue
                if filtro and not filtro(p):
                    continue
                d = libero(p, rect)
                if d < 3.5 or dist_steccati(p) < 1.5:      # gli steccati tengono solo 1,5 m (R1 N9: i pini arrivano a z ~ -24)
                    continue
                if da_edifici and dist_edifici(p, da_edifici) < da_edifici:
                    continue
                margine = min(rect[2] - p[0], p[0] - rect[0], rect[3] - p[1], p[1] - rect[1])   # sul margine del bosco: pino di bordo
                bordo = min(d, margine) < 6.5
                if bordo and d < 4.0:                  # la chioma dei pini di bordo e' larga 7 m (raggio 3,5): a 4 m da scalinata e chiosco non li tocca (era 4,5: lasciava ~2 m di fascia vuota dietro gli steccati)
                    continue
                alberi.append([round(p[0], 2), round(p[1], 2), v, round(s_, 2), yw, 1 if bordo else 0])
            gx += passo

    for r in PINETA:
        riempi(r, 2.9, nord=2.2)           # prima fila a z -23,7: 1,5 m dietro gli steccati a -22,2
    for r, passo, dens in FASCE:
        riempi(r, passo, dens)
    # bosco lontano (R2 N7): a nord della fila della bottega, oltre la Traversa (SP 85), e oltre Via Campanella; mai nei cortili del centro
    sp85 = sorted((p for s in strade_out if s['nome'].startswith('Strada Provinciale 85') for p in s['pts']), key=lambda p: p[0])

    def z_sp85(x):
        for a, b in zip(sp85, sp85[1:]):
            if a[0] <= x <= b[0] and b[0] > a[0]:
                return a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0])
        return None

    def oltre_traversa(p):                               # lato lontano dalle case, a piu' di 10 m dalla strada
        z = z_sp85(p[0])
        return z is not None and p[1] > z + 10.0 and dist_poly(p, sp85) > 10.0

    riempi(BOSCO_N[0], BOSCO_N[1], BOSCO_N[2], filtro=lambda p: p[0] - p[1] > 340.0, da_edifici=BOSCO_DIST_EDIFICI)
    riempi(BOSCO_SO[0], BOSCO_SO[1], BOSCO_SO[2], filtro=oltre_traversa, da_edifici=BOSCO_DIST_EDIFICI)

    # ---- Viale 4 Novembre (R2 N6, immagini canolo/piccole/03 e 04), fuori dall'area giocabile ma fondale del viale: dalla giunzione con Viale Europa (95,7, -0,3) per LUNGO4 m.
    # Carreggiata 6,4 m, cordolo con marciapiede su entrambi i lati; lato isolati (il piu' vicino agli edifici): muretto a secco basso con la siepe di tuie sopra; lato Traversa: steccato a croce,
    # tuie sparse, pineta di laricio alta e rada, un palo della luce in cemento ogni 35 m (solo modello, nessuna luce).
    LUNGO4 = 130.0
    q4 = next(s['pts'] for s in strade_out if s['nome'] == 'Via Quattro Novembre')
    q4 = q4 if q4[0][0] < q4[-1][0] else q4[::-1]
    assert len(q4) == 2, 'Via Quattro Novembre: il dressing assume un tratto rettilineo'
    A4 = tuple(q4[0])
    t4 = unit(sub(q4[1], q4[0]))
    n4 = (-t4[1], t4[0])
    yaw_t = -math.degrees(math.atan2(t4[1], t4[0]))     # yaw con l'asse locale x sulla tangente

    def p4(s, off, sg):
        return (A4[0] + t4[0] * s + n4[0] * sg * off, A4[1] + t4[1] * s + n4[1] * sg * off)
    # lato isolati = quello dove gli edifici sono piu' vicini (somma su campioni a 12 m dall'asse)
    somma = {1: 0.0, -1: 0.0}
    for s in range(5, int(LUNGO4), 5):
        for sg in (1, -1):
            somma[sg] += min(dist_poly_chiuso(p4(s, 12.0, sg), e) for e in edifici_u)
    sg_is = 1 if somma[1] < somma[-1] else -1
    sg_tr = -sg_is
    for k in range(int(LUNGO4 / 2)):
        s = 1.0 + 2 * k
        for sg in (1, -1):
            u = (n4[0] * sg, n4[1] * sg)
            x_, z_ = p4(s, WIDTH['Via Quattro Novembre'] / 2, sg)
            metti('cordolo_marciapiede', x_, z_, math.degrees(math.atan2(u[0], u[1])), t=1, v4=1)   # marciapiede verso l'esterno (+z locale)
        x_, z_ = p4(s, 4.85, sg_is)
        metti('muretto_secco_basso', x_, z_, yaw_t, t=1, v4=1)
    for k in range(int(LUNGO4 / 3)):
        x_, z_ = p4(1.5 + 3 * k, 4.85, sg_is)
        metti('siepe_tuia', x_, z_, yaw_t, dy=0.6, t=1, v4=1)    # siepe alta 2 m sul muretto di 0,84 m
    for k in range(int(LUNGO4 / 2.5)):
        x_, z_ = p4(1.25 + 2.5 * k, 5.0, sg_tr)
        steccato(x_, z_, yaw_t, v4=1)
    rng4 = random.Random(44)
    for k in range(int(LUNGO4 / 9)):
        x_, z_ = p4(4.5 + 9 * k + rng4.uniform(-2, 2), 6.6 + rng4.uniform(-.4, .4), sg_tr)
        metti('siepe_tuia', x_, z_, yaw_t + rng4.choice((0, 180)), scala=.5, t=1, v4=1)               # tuia isolata
    for k in range(int(LUNGO4 / 35) + 1):
        x_, z_ = p4(12.0 + 35 * k, 5.3, sg_tr)
        u = (n4[0] * sg_tr, n4[1] * sg_tr)
        metti('palo_luce_cemento', x_, z_, math.degrees(math.atan2(u[0], u[1])), t=1, v4=1)          # braccio (-z locale) verso la strada
    s = 0.0
    while s < LUNGO4 + 30:                                # pineta di laricio rada: 5 file da 9 a 28 m dall'asse sul lato Traversa
        for off in (9.0, 13.6, 18.2, 22.8, 27.4):
            if rng4.random() > .85:
                continue
            p = p4(s + rng4.uniform(-1.8, 1.8), off + rng4.uniform(-1.5, 1.5), sg_tr)
            if libero(p, None) < 3.5:
                continue
            alberi.append([round(p[0], 2), round(p[1], 2), rng4.randrange(3), round(rng4.uniform(.9, 1.05), 2), rng4.randrange(360), 1 if off < 12 else 0])
        s += 4.6

    # ---- luoghi di S6 (Assets/Resources/Models/v5/nuova/luoghi/luoghi.json, frame LEGGIMI, scritto in cp1252): chiesa, panificio, fontanelle, prato, alberi singoli
    for pz in leggi_luoghi():
        xg = pz['centro'][0] + (16.159556 - geo.LON0) * geo.KX
        zg_ = -(pz['centro'][1] + (38.332 - geo.LAT0) * geo.KZ)
        ux, uz = U((xg, zg_))
        yaw = pz['yaw_deg'] - rot                  # yaw Unity = yaw del json - rot (rot = -137,12)
        nome = pz['oggetto']
        if nome == 'fontanella':                   # mai in carreggiata: almeno 1,5 m dal bordo della strada
            for _ in range(8):
                pts, hw = min(strade_larg, key=lambda t: dist_poly((ux, uz), t[0]) - t[1])
                if dist_poly((ux, uz), pts) - hw >= 1.5:
                    break
                i = min(range(len(pts) - 1), key=lambda k: pt_seg((ux, uz), pts[k], pts[k + 1])[0])
                d_, t_ = pt_seg((ux, uz), pts[i], pts[i + 1])
                cx_, cz_ = pts[i][0] + (pts[i + 1][0] - pts[i][0]) * t_, pts[i][1] + (pts[i + 1][1] - pts[i][1]) * t_
                vx, vz = ux - cx_, uz - cz_
                n_ = math.hypot(vx, vz) or 1.0
                ux, uz = cx_ + vx / n_ * (hw + 2.0), cz_ + vz / n_ * (hw + 2.0)
        k = {}
        fp = {'chiesa_madonna_della_neve': (30.0, 26.6, 0.27, -0.7), 'panificio_pane_amore_fantasia': (7.0, 8.6, -1.0, 3.0)}.get(nome)
        if nome in ('piazzale_chiesa', 'chiesa_madonna_della_neve'):   # impronta letta dall'obj (campanile, pronao e piazzale cambiano con i modelli di G2); se manca resta quella a mano / nessuna posa
            fp = limiti_obj(nome) or fp
        if fp:
            # chiesa e panificio: quota al punto piu' basso dell'impronta (ripiano interrato, niente vuoto a valle); piazzale: quota MEDIA del terreno sotto la sagoma (superficie +0,05, gonna fino a -0,8)
            k = {('fpm' if nome == 'piazzale_chiesa' else 'fp'): list(fp)}
            if nome == 'chiesa_madonna_della_neve':
                k['dy'] = -0.3
        metti('luoghi/' + nome, ux, uz, yaw, **k)
        if fp:
            poly = impronta(ux, uz, yaw, *fp)
            if nome == 'piazzale_chiesa':          # niente dressing di Viale 4 Novembre (cordoli, muretti, siepi, pali, pini) dentro la piazza: ha il suo cordolo e i suoi paracarri
                arredo[:] = [a for a in arredo if not (a.get('v4') and _dentro((a['x'], a['z']), poly))]
                alberi[:] = [t for t in alberi if not _dentro((t[0], t[1]), poly)]
                esclusi.append(poly)
            ingombri.append([round(min(q[0] for q in poly) - 2, 1), round(min(q[1] for q in poly) - 2, 1), round(max(q[0] for q in poly) + 2, 1), round(max(q[1] for q in poly) + 2, 1)])

    serre = [[U(p) for p in s['pts'][:-1]] for s in osm['serre']]
    alberi = [a for a in alberi if all(dist_poly_chiuso(a[:2], s) >= 1.5 for s in serre)]
    por_bar = {'x': CHIOSCO_X, 'z': CHIOSCO_Z, 'yaw': 180.0, 'uscita': {'x': CHIOSCO_X, 'z': CHIOSCO_Z + 1.9, 'yaw': 0.0}}
    por_casa = {'x': round(OCRA_X + PORTA_OCRA_DX, 2), 'z': Z_FRONTE - 0.05, 'yaw': 0.0, 'uscita': {'x': round(OCRA_X + PORTA_OCRA_DX, 2), 'z': -1.5, 'yaw': 180.0}}
    out = {
        'trasformazione': {'rot': round(rot, 4), 'tx': round(tx, 3), 'tz': round(tz, 3)},
        'zona': {'cx': PORTA_U[0], 'cz': PORTA_U[1], 'r': R_ZONA},
        'bottega': {'id_osm': id_bottega, 'porta': {'x': PORTA_U[0], 'z': PORTA_U[1]}},
        'casa': {'id_osm': id_bottega, 'modello': 'casa_ocra', 'porta': por_casa},
        'bar': {'id_osm_impronta': id_bar, 'punto_osm_unity': [round(bar_u[0], 2), round(bar_u[1], 2)], 'porta': por_bar},
        # confine del mondo percorribile (Confine.cs) e cancelli aperti davanti a porte chiuse da recinti (verifica_percorsi.py)
        'confine': [-485, -470, 510, 150],
        'varchi': [[-168.2, -42.4], [-161.8, -42.9], [142.9, 8.8], [175.0, 11.8], [221.1, 64.7], [-1.9, -22.3], [-46.0, -10.95], [-42.0, -10.95]],   # ingresso del parco (-1.9) e Via Volta sul viale (gli ultimi due); parco giochi da Via Manzoni
        'area': [[round(a, 2), round(b, 2)] for a, b in area],
        'piazzale': [[round(a, 2), round(b, 2)] for a, b in piazzale],
        'piazzale_z': [Z_CS, Z_PIAZZALE],
        'pineta': [list(r) for r in PINETA],
        'marciapiedi': marciapiedi,
        'strade': strade_out,
        'arredo': arredo,
        'alberi': alberi,
        'ingombri': ingombri,
        'sostituiti': sostituiti,
    }
    try:                                    # infittimento del paese (serve shapely): vedi case_nuove.py
        import case_nuove
        case_nuove.aggiungi(out)
    except ImportError as err:
        print('ATTENZIONE: case nuove NON generate (usa uv run --with shapely --with pillow):', err)
    USCITA.write_text(json.dumps(out, separators=(',', ':')), encoding='utf-8')
    print('rot %.4f tx %.3f tz %.3f' % (rot, tx, tz))
    print('bottega: id OSM %s (fila di case, Alimentari da Anna); casa del protagonista: casa_ocra nella stessa fila' % id_bottega)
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
    X0, X1, Z0, Z1, S = -250, 380, -300, 100, 3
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
    for c in out.get('case', []):
        d.polygon([P((c['p'][i], c['p'][i + 1])) for i in range(0, 8, 2)], fill=(200, 80, 60), outline=(90, 20, 10))
    d.polygon([P(p) for p in out['area']], outline=(255, 0, 0))
    im.save(dest)


if __name__ == '__main__':
    main()
