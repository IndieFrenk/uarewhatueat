#!/usr/bin/env python3
"""v5: arredo di Canolo Nuova dalle foto di Viale Europa e Viale 4 Novembre (immagini canolo/piccole 03-06): recinzione a nido d'ape,
siepe di tuie, muretto a secco basso, cassonetti, transenna, utilitarie, palo di cemento. Importato da viale_europa_nuova.py (che li scrive).

Stesse convenzioni di viale_europa_nuova.py: si modella nel frame Python (fronte verso +z python = -z Unity, x invariata),
pivot al centro della base, y = 0 suolo, 1 unita = 1 m. Le auto hanno l'asse lungo su z e il muso verso -z Unity.
"""
import math
import random

from geo import Mod, _orienta, caja, cross, obliquo, prisma, sub, tubo


# --------------------------------------------------------------------------- helper
def cinta(L, R, z0, z1):
    """Nastro spesso z0..z1 tra due polilinee (x, y) L (sinistra) e R (destra) percorse dal basso all'alto, in 2D visto da +z.
    Solo facce (niente tappi alle estremita'): 4 tri per tratto + lati. Winding gia' corretto per costruzione."""
    n = len(L)
    v = [(x, y, z0) for x, y in L] + [(x, y, z0) for x, y in R] + [(x, y, z1) for x, y in L] + [(x, y, z1) for x, y in R]
    iL0, iR0, iL1, iR1 = 0, n, 2 * n, 3 * n
    t = []
    for i in range(n - 1):
        t += [(iL1 + i, iR1 + i, iR1 + i + 1), (iL1 + i, iR1 + i + 1, iL1 + i + 1)]           # fronte +z
        t += [(iL0 + i, iR0 + i + 1, iR0 + i), (iL0 + i, iL0 + i + 1, iR0 + i + 1)]           # retro
        t += [(iL0 + i, iL1 + i, iL1 + i + 1), (iL0 + i, iL1 + i + 1, iL0 + i + 1)]           # lato sinistro (-x)
        t += [(iR0 + i, iR1 + i + 1, iR1 + i), (iR0 + i, iR0 + i + 1, iR1 + i + 1)]           # lato destro (+x)
    t += [(iL0, iR0 + 0, iR1), (iL0, iR1, iL1), (iL0 + n - 1, iL1 + n - 1, iR1 + n - 1), (iL0 + n - 1, iR1 + n - 1, iR0 + n - 1)]  # estremi
    return v, t


def barra(p0, p1, w, z0, z1):
    """Asticella nel piano xy da p0 a p1, larga w, spessa z0..z1 (solo lati e due facce, nodi nascosti)."""
    dx, dy = p1[0] - p0[0], p1[1] - p0[1]
    ln = math.hypot(dx, dy) or 1.0
    px, py = -dy / ln * w / 2, dx / ln * w / 2   # a sinistra del verso di percorrenza
    return cinta([(p0[0] + px, p0[1] + py), (p1[0] + px, p1[1] + py)], [(p0[0] - px, p0[1] - py), (p1[0] - px, p1[1] - py)], z0, z1)


def ruota(m, cx, cy, cz, r=0.29, larg=0.2, lato=1, n=10):
    """Ruota con asse lungo x: gomma e coprimozzo. lato = +-1 (verso esterno)."""
    m.add('gomma', '#1c1c1e', *tubo((cx - larg / 2, cy, cz), (cx + larg / 2, cy, cz), r, r, n))
    m.add('metallo', '#9ea1a3', *tubo((cx + lato * larg / 2, cy, cz), (cx + lato * (larg / 2 + 0.015), cy, cz), r * 0.55, r * 0.5, 8))


# --------------------------------------------------------------------------- recinzione a nido d'ape (foto 05)
def recinzione_nido_ape():
    """Modulo 2.5 m su x (centrato), spessore 0.2: muretto a secco 0.5 m + lastra prefabbricata a nido d'ape in cemento fino a 1.55 m,
    con mezzi pilastri ai bordi (due moduli affiancati fanno un pilastro pieno). Pivot centro base (interrato di 0.2)."""
    m = Mod('recinzione_nido_ape')
    m.add('pietra', '#8a8579', *caja(-1.25, -0.2, -0.13, 1.25, 0.5, 0.13))
    m.add('cemento', '#a9a69d', *caja(-1.25, 0.5, -0.15, 1.25, 0.56, 0.15))      # cordolo di appoggio
    for sx in (-1, 1):                                                            # mezzi pilastri
        m.add('cemento', '#a29f96', *caja(min(sx * 1.25, sx * 1.16), 0.56, -0.1, max(sx * 1.25, sx * 1.16), 1.6, 0.1))
        m.add('cemento', '#8f8c84', *caja(min(sx * 1.25, sx * 1.16), 1.6, -0.12, max(sx * 1.25, sx * 1.16), 1.65, 0.12))
    xa, xb, ya, yb = -1.16, 1.16, 0.64, 1.5
    m.add('cemento', '#a9a69d', *caja(xa, ya - 0.06, -0.06, xb, ya, 0.06))          # traversa bassa
    m.add('cemento', '#a9a69d', *caja(xa, yb, -0.06, xb, yb + 0.1, 0.06))           # traversa alta
    a = 0.2                                                                         # lato dell'esagono (raggio): punte a sx e dx
    h = a * math.sqrt(3)
    viste = set()
    ncol = int((xb - xa) / (1.5 * a)) + 2
    for c in range(ncol):
        cx = xa + c * 1.5 * a
        for r in range(-1, 4):
            cy = ya + h / 2 + r * h + (h / 2 if c % 2 else 0)
            pts = [(cx + a * math.cos(math.radians(60 * k)), cy + a * math.sin(math.radians(60 * k))) for k in range(6)]
            for k in range(6):
                p, q = pts[k], pts[(k + 1) % 6]
                key = tuple(sorted(((round(p[0], 3), round(p[1], 3)), (round(q[0], 3), round(q[1], 3)))))
                if key in viste:
                    continue
                viste.add(key)
                if all(xa - 1e-6 <= u[0] <= xb + 1e-6 and ya - 1e-6 <= u[1] <= yb + 1e-6 for u in (p, q)):
                    m.add('cemento', '#b0ada4', *barra(p, q, 0.05, -0.04, 0.04))
    return m


# --------------------------------------------------------------------------- siepe di tuie (foto 03-04)
def _sotto(v, n):
    """Fondo piatto della fetta di siepe: i vertici 0, 1 (fronte basso) e n*2-2, n*2-1 (retro basso), visto da sotto."""
    a0, a1, b0, b1 = v[0], v[1], v[2 * n - 2], v[2 * n - 1]
    w = [a0, a1, b1, b0]
    return w, _orienta_giu(w)


def _orienta_giu(w):
    t = [(0, 1, 2), (0, 2, 3)]
    n = cross(sub(w[1], w[0]), sub(w[2], w[0]))
    return t if n[1] < 0 else [(0, 2, 1), (0, 3, 2)]



def siepe_tuia():
    """Modulo 3 m su x, ~2 m alta, profondita' 1.0: siepe di tuie potata a parete (come nella foto 03), con i fusti obliqui in basso.
    Le due estremita' non hanno scarto, cosi' i moduli si saldano. Pivot centro base."""
    m = Mod('siepe_tuia')
    rng = random.Random(41)
    prof = [(-0.46, 0.45), (-0.5, 1.0), (-0.48, 1.7), (-0.32, 2.0), (0.32, 2.0), (0.48, 1.7), (0.5, 1.0), (0.46, 0.45)]   # (z, y) fronte -> retro
    xs = [-1.5 + k * 0.5 for k in range(7)]
    anelli = []
    for i, x in enumerate(xs):
        f = 0.0 if i in (0, len(xs) - 1) else 1.0
        anelli.append([(x, y + f * rng.uniform(-0.05, 0.05), z * (1 + f * rng.uniform(-0.05, 0.07))) for z, y in prof])
    tinte = ['#3b6a38', '#34602f', '#44733d', '#2f5a33']
    np_ = len(prof)
    for i in range(len(xs) - 1):
        v, t = [], []
        for a, b in zip(anelli[i], anelli[i + 1]):
            v += [a, b]
        for k in range(np_):
            j = (k + 1) % np_
            ia, ib, ja, jb = 2 * k, 2 * k + 1, 2 * j, 2 * j + 1
            t += [(ia, ib, jb), (ia, jb, ja)]
        cx, cy = (xs[i] + xs[i + 1]) / 2, 1.2   # asse della siepe: le facce guardano via da qui (poi i vertici di una sezione sono quasi complanari)
        o = []
        for a, b, c in t:
            A, B, C = v[a], v[b], v[c]
            n = cross(sub(B, A), sub(C, A))
            mz, my = (A[2] + B[2] + C[2]) / 3, (A[1] + B[1] + C[1]) / 3
            o.append((a, b, c) if n[1] * (my - cy) + n[2] * mz >= 0 else (a, c, b))
        m.add('aghi', tinte[i % len(tinte)], v, o)
        m.add('aghi', tinte[i % len(tinte)], *_sotto(v, np_))
    for k in range(5):   # fusti obliqui sotto la siepe (si vedono in basso nelle foto)
        x = -1.2 + k * 0.6
        m.add('corteccia', '#5a4636', *tubo((x, 0.0, 0.55), (x + 0.1, 0.55, 0.25), 0.045, 0.035, 4))
    return m


# --------------------------------------------------------------------------- muretto a secco basso (foto 03-04)
def muretto_secco_basso():
    """Modulo 2 m su x, alto 0.8, spessore 0.5 alla base e 0.38 in cima (scarpa), pietre di calcare a corsi irregolari. Pivot centro base."""
    m = Mod('muretto_secco_basso')
    rng = random.Random(77)
    tinte = ['#a49f92', '#948f82', '#b0ab9d', '#8a8579', '#9d9889']
    corsi = [(-0.2, 0.12), (0.12, 0.32), (0.32, 0.5), (0.5, 0.66), (0.66, 0.78)]
    for k, (ya, yb) in enumerate(corsi):
        d = 0.25 - 0.015 * k
        x = -1.0
        while x < 1.0 - 1e-6:
            l = min(rng.uniform(0.45, 0.85), 1.0 - x)
            if 1.0 - (x + l) < 0.3:
                l = 1.0 - x
            m.add('pietra', rng.choice(tinte), *caja(x + 0.004, ya, -d, x + l - 0.004, yb + rng.uniform(-0.015, 0.02), d))
            x += l
    m.add('pietra', '#8a8579', *caja(-1.0, 0.78, -0.2, 1.0, 0.84, 0.2))   # lastre di cresta
    return m


# --------------------------------------------------------------------------- cassonetti (foto 05)
def _cassonetto(nome, corpo, scuro):
    """Cassonetto da 1100 l a 4 ruote (1.35 x 0.95 x 1.3): fronte verso +z python, bocca di conferimento sul fronte.
    Solo 4 materiali (corpo in metallo, plastica scura 'scuro' per nervature/coperchio, gomma nera, adesivo): i due cassonetti condividono gomma e adesivo."""
    m = Mod(nome)
    from geo import tronco
    NERO = '#1c1c1e'
    m.add('metallo', corpo, *tronco(0, 0, 0.14, 1.0, 1.28, 0.9, 1.36, 0.98))
    for y in (0.4, 0.75):   # nervature
        m.add('liscio', scuro, *caja(-0.69, y, -0.5, 0.69, y + 0.04, 0.5))
    m.add('liscio', scuro, *caja(-0.69, 0.12, -0.5, 0.69, 0.22, 0.5))   # zoccolo: 2 cm sotto il fondo del corpo
    m.add('liscio', scuro, *obliquo(-0.7, 1.0, -0.5, 0.7, 1.2, 0.5, 0, -0.34))    # coperchio spiovente verso il dietro
    m.add('liscio', scuro, *caja(-0.7, 1.0, 0.49, 0.7, 1.12, 0.53))              # fascia frontale
    m.add('gomma', NERO, *caja(-0.4, 0.86, 0.48, 0.4, 1.012, 0.52))                # bocca di conferimento
    m.add('liscio', scuro, *caja(-0.3, 1.0, 0.53, 0.3, 1.04, 0.62))               # maniglia
    for sx in (-1, 1):
        for z in (-0.33, 0.33):
            m.add('gomma', NERO, *tubo((sx * 0.55 - 0.03, 0.1, z), (sx * 0.55 + 0.03, 0.1, z), 0.1, 0.1, 8))
    m.add('liscio', '#d8d4c4', *caja(-0.25, 0.5, 0.485, 0.25, 0.7, 0.495))           # adesivo bianco (nessuna scritta)
    return m


def cassonetto_verde():
    return _cassonetto('cassonetto_verde', '#3f6b3b', '#2c4d2b')


def cassonetto_grigio():
    return _cassonetto('cassonetto_grigio', '#858889', '#6c7072')


# --------------------------------------------------------------------------- transenna stradale anni 90
def transenna():
    """Transenna bianco-rossa 1.8 x 1.1 m, due assi a strisce oblique su due cavalletti ad A, lampeggiante giallo spento. Fronte e retro uguali."""
    m = Mod('transenna')
    for y0 in (0.62, 0.9):
        for k in range(6):
            x = -0.9 + k * 0.3
            m.add('liscio', '#c9c6bc' if k % 2 == 0 else '#a8322c', *obliquo(x, y0, -0.02, x + 0.3, y0 + 0.2, 0.02, 0.1, 0))
        m.add('metallo', '#7a7a76', *caja(-0.92, y0 - 0.01, -0.025, -0.9, y0 + 0.21, 0.025))
        m.add('metallo', '#7a7a76', *caja(0.9, y0 - 0.01, -0.025, 0.92, y0 + 0.21, 0.025))
    for sx in (-0.75, 0.75):
        for sz in (-1, 1):
            m.add('metallo', '#8b8d8f', *tubo((sx, 1.12, 0.0), (sx, 0.0, sz * 0.4), 0.025, 0.025, 4))
        m.add('metallo', '#8b8d8f', *caja(sx - 0.03, 0.0, -0.42, sx + 0.03, 0.03, 0.42))
    m.add('vetro', '#b98a20', *prisma(0.75, 0.0, 1.12, 1.26, 0.07, 0.06, 6))         # lampeggiante (spento)
    m.add('metallo', '#2a2a2a', *prisma(0.75, 0.0, 1.10, 1.12, 0.08, 0.08, 6))
    return m


# --------------------------------------------------------------------------- utilitarie anni 90 (generiche, senza marchi)
def _anello(z, hb, yb, ys, yt):
    """Sezione trasversale del corpo: fondo, spalla (cintura) e cofano/ baule piatto. Punti (x, y, z), antiorari visti da +z."""
    return [(-hb, yb, z), (hb, yb, z), (hb, ys, z), (hb * 0.93, yt, z), (-hb * 0.93, yt, z), (-hb, ys, z)]


def _loft(anelli, tappi=True):
    n = len(anelli[0])
    v = [p for a in anelli for p in a]
    t = []
    for s in range(len(anelli) - 1):
        for k in range(n):
            j = (k + 1) % n
            a0, b0, a1, b1 = s * n + k, s * n + j, (s + 1) * n + k, (s + 1) * n + j
            t += [(a0, b0, b1), (a0, b1, a1)]
    if tappi:
        for s in (0, len(anelli) - 1):
            t += [(s * n, s * n + k, s * n + k + 1) for k in range(1, n - 1)]
    return v, _orienta(v, t)   # il corpo e' convesso sulla sezione e quasi sulla lunghezza


def _auto(nome, hb, corpo, stazioni, cabina, tetto_z, ruote_z, lung, fari, plate_h=0.9):
    m = Mod(nome)
    anelli = [_anello(z, hb * k, yb, ys, yt) for z, k, yb, ys, yt in stazioni]
    m.add('metallo', corpo, *_loft(anelli))
    # cabina: vetri come prisma scuro tra le stazioni, tetto e montanti in tinta
    cab = [[(-wb, y0, z), (wb, y0, z), (wt, y1, z), (-wt, y1, z)] for z, y0, y1, wb, wt in cabina]
    m.add('vetro', '#1b252b', *_loft(cab))
    z0, z1 = tetto_z
    ytop = max(c[2] for c in cabina)
    wt = max(c[4] for c in cabina)
    m.add('metallo', corpo, *caja(-wt - 0.01, ytop - 0.02, z0, wt + 0.01, ytop + 0.04, z1))
    zf, yf, wbf = cabina[0][0], cabina[0][1], cabina[0][3]
    zr, yr, wbr = cabina[-1][0], cabina[-1][1], cabina[-1][3]
    for s in (-1, 1):   # montanti A, B, C
        m.add('metallo', corpo, *tubo((s * wbf, yf, zf), (s * wt, ytop, z1), 0.032, 0.03, 4))
        zb = (z0 + z1) / 2 - 0.1
        m.add('metallo', corpo, *tubo((s * (wbf + 0.003), yf + 0.05, zb), (s * wt, ytop, zb), 0.03, 0.03, 4))
        m.add('metallo', corpo, *tubo((s * wbr, yr, z0 + 0.02), (s * wt, ytop, z0 + 0.02), 0.04, 0.036, 4))
        for zs in (zb, zf - 0.6, z0 + 0.3):   # fessure delle portiere
            m.add('liscio', '#3c4044', *caja(s * hb - 0.004, 0.4, zs - 0.006, s * hb + 0.007, 0.88, zs + 0.006))
        m.add('metallo', '#2a2c2e', *caja(s * (hb + 0.015) - 0.015, 0.78, zb + 0.12, s * (hb + 0.015) + 0.015, 0.83, zb + 0.3))   # maniglia
        m.add('metallo', '#2a2c2e', *caja(s * (wbf + 0.02), 0.93, zf - 0.12, s * (wbf + 0.1), 0.97, zf - 0.04))   # braccio
        m.add('metallo', '#2a2c2e', *caja(s * (wbf + 0.1) - 0.02, 0.9, zf - 0.2, s * (wbf + 0.1) + 0.04, 1.04, zf - 0.02))   # specchietto
    L2 = lung / 2
    for s in (-1, 1):   # ruote con passaruota scuro, fari, fanali
        for z in ruote_z:
            ruota(m, s * (hb - 0.07), 0.29, z, lato=s)
            m.add('gomma', '#232426', *tubo((s * (hb + 0.008), 0.3, z), (s * (hb + 0.016), 0.3, z), 0.34, 0.34, 10))
        m.add('vetro', fari[0], *caja(s * fari[1] - 0.14, fari[2], L2 - 0.02, s * fari[1] + 0.14, fari[2] + fari[3], L2 + 0.015))
        m.add('vetro', '#8a2a28', *caja(s * fari[4] - 0.08, 0.66, -L2 - 0.015, s * fari[4] + 0.08, 0.92, -L2 + 0.02))
    m.add('gomma', '#3a3c3e', *caja(-hb - 0.02, 0.27, L2 - 0.16, hb + 0.02, 0.5, L2 + 0.04))      # paraurti anteriore
    m.add('gomma', '#3a3c3e', *caja(-hb - 0.02, 0.27, -L2 - 0.04, hb + 0.02, 0.5, -L2 + 0.14))    # posteriore
    m.add('metallo', '#26282a', *caja(-0.3, 0.54, L2 - 0.03, 0.3, 0.64, L2 + 0.015))               # calandra
    m.add('liscio', '#d9d6cc', *caja(-0.22, 0.3, L2 + 0.04, 0.22, 0.4, L2 + 0.055))                # targhe senza numeri
    m.add('liscio', '#d9d6cc', *caja(-0.22, 0.3, -L2 - 0.055, 0.22, 0.4, -L2 - 0.04))
    return m


def auto_panda():
    """Utilitaria quadrata anni 90 (3.45 x 1.58 x 1.55). Muso verso -z Unity (z python +). Generica, senza marchi."""
    hb = 0.79
    st = [(-1.72, 0.97, 0.30, 0.62, 0.98), (-1.4, 1.0, 0.26, 0.62, 0.95), (-0.6, 1.0, 0.22, 0.62, 0.90), (0.6, 1.0, 0.22, 0.62, 0.88),
          (1.4, 1.0, 0.24, 0.62, 0.82), (1.72, 0.97, 0.32, 0.58, 0.70)]
    cab = [(0.66, 0.85, 0.92, 0.73, 0.66), (0.05, 0.87, 1.5, 0.73, 0.62), (-1.42, 0.91, 1.52, 0.73, 0.62), (-1.64, 0.94, 1.1, 0.72, 0.62)]
    return _auto('auto_panda', hb, '#8e9499', st, cab, (-1.45, 0.08), (1.08, -1.0), 3.45, ('#c9c6b4', 0.52, 0.62, 0.14, 0.6))


def auto_uno():
    """Utilitaria a cuneo anni 90 (3.69 x 1.55 x 1.42). Muso verso -z Unity. Generica, senza marchi."""
    hb = 0.775
    st = [(-1.85, 0.96, 0.30, 0.58, 0.95), (-1.5, 1.0, 0.27, 0.58, 0.93), (-0.6, 1.0, 0.23, 0.6, 0.88), (0.7, 1.0, 0.23, 0.6, 0.86),
          (1.45, 1.0, 0.26, 0.6, 0.78), (1.85, 0.96, 0.32, 0.56, 0.64)]
    cab = [(0.78, 0.82, 0.9, 0.72, 0.64), (0.2, 0.84, 1.4, 0.72, 0.62), (-1.2, 0.88, 1.42, 0.72, 0.62), (-1.7, 0.91, 1.02, 0.7, 0.6)]   # y0 3 cm sotto la linea del corpo
    return _auto('auto_uno', hb, '#7d4640', st, cab, (-1.25, 0.2), (1.12, -1.1), 3.69, ('#c9c6b4', 0.5, 0.6, 0.12, 0.58))


# --------------------------------------------------------------------------- palo di cemento (foto 06)
def palo_luce_cemento():
    """Palo di cemento 8.5 m (rastremato), traversa con tre isolatori e braccio corto con lampada piatta verso +z python (-z Unity)."""
    m = Mod('palo_luce_cemento')
    C = '#8d8a82'
    m.add('cemento', C, *prisma(0, 0, -0.2, 4.0, 0.17, 0.13, 8))
    m.add('cemento', '#85827b', *prisma(0, 0, 4.0, 8.5, 0.13, 0.085, 8))
    m.add('cemento', '#6e6b64', *prisma(0, 0, 0.0, 0.06, 0.18, 0.18, 8))
    m.add('metallo', '#3a3c3e', *caja(-0.6, 7.95, -0.04, 0.6, 8.02, 0.04))                         # traversa
    for x in (-0.5, 0.0, 0.5):
        m.add('liscio', '#c9c3b0', *prisma(x, 0, 8.02, 8.18, 0.035, 0.02, 6))                      # isolatori
    m.add('metallo', '#3a3c3e', *tubo((0, 7.2, 0.0), (0, 7.55, 0.45), 0.03, 0.03, 4))             # braccio corto
    m.add('metallo', '#3a3c3e', *tubo((0, 7.55, 0.45), (0, 7.5, 0.8), 0.03, 0.03, 4))
    m.add('metallo', '#55595c', *caja(-0.1, 7.38, 0.5, 0.1, 7.5, 1.05))
    m.add('vetro', '#fff1c4', *caja(-0.08, 7.365, 0.55, 0.08, 7.38, 1.0), e=1)
    return m


# --------------------------------------------------------------------------- parco giochi aperto (foto 01: niente recinto proprio)
def parco_giochi_aperto():
    """Come parco_giochi di viale_europa_nuova.py ma SENZA recinto ne' tappeto di gomma: nelle foto il parco e' aperto sul prato, chiuso solo dal muretto e dalla
    ringhiera del marciapiede. Altalena a 2 posti, scivolo giallo con scaletta e tettuccio blu, sabbiera. Ingombro 8 x 6 m, pivot al centro (stesse posizioni
    dei giochi del vecchio modello, quindi la stessa posa di parco_giochi va bene). Fronte (lato della scivolata) verso +z python = -z Unity."""
    m = Mod('parco_giochi_aperto')
    GRIGIO, BLU, ROSSO, GIALLO = '#5b6770', '#2b5d9b', '#b3262c', '#d9a516'
    sx0, sz = 0.5, -1.2                                  # altalena: telaio ad A, trave a 2.3 m, due seggiolini con catene
    for dx in (0.0, 3.0):
        for dz in (-0.9, 0.9):
            m.add('metallo', GRIGIO, *tubo((sx0 + dx, 2.3, sz), (sx0 + dx, 0.0, sz + dz), 0.045, 0.045, 6))
    m.add('metallo', GRIGIO, *tubo((sx0 - 0.1, 2.3, sz), (sx0 + 3.1, 2.3, sz), 0.05, 0.05, 6))
    for xc in (sx0 + 1.0, sx0 + 2.0):
        for dx in (-0.2, 0.2):
            m.add('metallo', GRIGIO, *tubo((xc + dx, 2.3, sz), (xc + dx, 0.55, sz), 0.02, 0.02, 4))
        m.add('gomma', '#1c1c1e', *caja(xc - 0.24, 0.48, sz - 0.11, xc + 0.24, 0.54, sz + 0.11))
    cx, cz0 = -2.6, -0.9                                 # scivolo: piattaforma a 1.3 m su 4 montanti, scaletta, tettuccio blu, scivolata verso +z
    for sx in (-0.42, 0.42):
        for sz2 in (-0.42, 0.42):
            m.add('metallo', BLU, *caja(cx + sx - 0.05, 0.0, cz0 + sz2 - 0.05, cx + sx + 0.05, 2.0 if sz2 < 0 else 1.9, cz0 + sz2 + 0.05))
    m.add('legno', '#7a5230', *caja(cx - 0.5, 1.25, cz0 - 0.5, cx + 0.5, 1.3, cz0 + 0.5))
    for sx in (-0.5, 0.5):
        m.add('metallo', BLU, *caja(cx + sx - 0.02, 1.3, cz0 - 0.5, cx + sx + 0.02, 1.85, cz0 + 0.0))
    m.add('metallo', BLU, *caja(cx - 0.5, 1.3, cz0 - 0.52, cx + 0.5, 1.85, cz0 - 0.48))
    m.add('metallo', BLU, *caja(cx - 0.5, 1.82, cz0 - 0.5, cx + 0.5, 1.88, cz0 + 0.5))
    for sx in (-0.3, 0.3):
        m.add('metallo', ROSSO, *tubo((cx + sx, 1.25, cz0 - 0.5), (cx + sx, 0.0, cz0 - 1.1), 0.03, 0.03, 4))
    for k in range(1, 6):
        t = k / 6
        m.add('metallo', ROSSO, *tubo((cx - 0.3, 1.25 - t * 1.25, cz0 - 0.5 - t * 0.6), (cx + 0.3, 1.25 - t * 1.25, cz0 - 0.5 - t * 0.6), 0.02, 0.02, 4))
    m.add('liscio', GIALLO, *_lastra(cx - 0.3, cx + 0.3, cz0 + 0.5, cz0 + 2.7, 1.3, 0.16, 0.05))
    for sx in (-0.3, 0.3):
        m.add('liscio', GIALLO, *_lastra(cx + sx - 0.025, cx + sx + 0.025, cz0 + 0.5, cz0 + 2.7, 1.45, 0.3, 0.05))
    bx, bz = 2.8, 1.5                                    # sabbiera 1.6 x 1.6 con bordo di legno
    m.add('terra', '#cdb27c', *caja(bx - 0.75, 0.0, bz - 0.75, bx + 0.75, 0.14, bz + 0.75))
    for (x0, z0, x1, z1) in ((-0.8, -0.8, 0.8, -0.72), (-0.8, 0.72, 0.8, 0.8), (-0.8, -0.72, -0.72, 0.72), (0.72, -0.72, 0.8, 0.72)):
        m.add('legno', '#7a5230', *caja(bx + x0, 0.0, bz + z0, bx + x1, 0.26, bz + z1))
    return m


def _lastra(x0, x1, z0, z1, ya, yb, t):
    """Lastra inclinata (spessore t) da quota superiore ya a z0 a yb a z1: scivolata dello scivolo."""
    v = [(x0, ya - t, z0), (x1, ya - t, z0), (x1, yb - t, z1), (x0, yb - t, z1), (x0, ya, z0), (x1, ya, z0), (x1, yb, z1), (x0, yb, z1)]
    q = [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]
    tri = []
    for a in q:
        tri += [(a[0], a[1], a[2]), (a[0], a[2], a[3])]
    return v, _orienta(v, tri)


MODELLI_ARREDO = [recinzione_nido_ape, siepe_tuia, muretto_secco_basso, cassonetto_verde, cassonetto_grigio, transenna, auto_panda, auto_uno,
                  palo_luce_cemento, parco_giochi_aperto]
