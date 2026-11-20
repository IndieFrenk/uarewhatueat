#!/usr/bin/env python3
"""v5: case a schiera e arredo urbano di Viale Europa (Canolo Nuova), un .obj per modello.

Uso: python3 viale_europa_nuova.py  ->  design/modelli-3d/obj_v5/nuova/{*.obj,*.mtl,texture/}
                                       + copia in Assets/Resources/Models/v5/nuova (senza .meta: li crea l'editor)
Riferimenti: design/paese_canolo_nuova/paese_export (foto 01, 02, 05 di Viale Europa). Anni 90, un po' usurato.

Convenzioni (identiche a canolo_v5.py, importatore OBJ di Unity: x_unity = -x_obj, z_unity = z_obj):
  qui si modella nel "frame Python" dei v4/v5: fronte a z = 0 che guarda +z, profondita' verso -z.
  Il file scrive una rotazione di 180 gradi, quindi IN UNITY il modello risulta (x, y, -z_python):
  fronte verso -z Unity, profondita' verso +z Unity, x invariata. 1 unita = 1 m, pivot a y = 0.
  Nei commenti "Unity" indica gia' il verso finale.
Riusa: geo.py (primitive, Mod), canolo_v5.scrivi (obj compatto), edifici_v4/v5 (finestra con persiane, porta, tetto_a_falde,
comignolo, balcone, scritta a rilievo, vaso).
"""
import math
import random
import shutil
from pathlib import Path

import canolo_v5 as c5
import edifici_v5 as ed5
from edifici_v4 import comignolo, finestra, porta, tetto_a_falde
from edifici_v5 import balcone, scritta, vaso
from geo import REG, Mod, _orienta, caja, conta_tri, esfera, obliquo, prisma, tubo, tutte_le_parti

AQUI = Path(__file__).resolve().parent
RADICE = AQUI.parent
USCITA = RADICE / 'obj_v5' / 'nuova'
UNITY = RADICE.parent.parent / 'Assets' / 'Resources' / 'Models' / 'v5' / 'nuova'
TEX = RADICE / 'obj_v4' / 'texture'
ROT = (math.pi, 1.0, 0.0, 0.0, 0.0)   # come per gli edifici: vedi docstring

# cifre per i numeri civici (il font di edifici_v5 ha solo lettere)
ed5.FONT.update({
    '0': '01110 10001 10011 10101 11001 10001 01110', '1': '00100 01100 00100 00100 00100 00100 01110',
    '2': '01110 10001 00001 00010 00100 01000 11111', '3': '11110 00001 00001 01110 00001 00001 11110',
    '4': '00010 00110 01010 10010 11111 00010 00010', '5': '11111 10000 11110 00001 00001 10001 01110',
    '6': '00110 01000 10000 11110 10001 10001 01110', '7': '11111 00001 00010 00100 01000 01000 01000',
    '8': '01110 10001 10001 01110 10001 10001 01110', '9': '01110 10001 10001 01111 00001 00010 01100'})


# --------------------------------------------------------------------------- helper di geometria
def hexa(p):
    """Esaedro da 8 punti: base (0-3) e faccia alta (4-7) corrispondenti, come obliquo()."""
    p, t = list(p), []
    for q in [(0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)]:
        t += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
    return p, _orienta(p, t)


def falda(x0, x1, z0, z1, ya, yb, t):
    """Lastra inclinata spessa t: quota SUPERIORE ya a z0 e yb a z1 (pensiline, tettoie)."""
    return hexa([(x0, ya - t, z0), (x1, ya - t, z0), (x1, yb - t, z1), (x0, yb - t, z1),
                 (x0, ya, z0), (x1, ya, z0), (x1, yb, z1), (x0, yb, z1)])


def prisma_tri(cx, ytop, s, z0, z1):
    """Triangolo equilatero con la punta in basso (cartello di dare precedenza), spesso z0..z1. Il lato alto sta a ytop."""
    h = s * math.sqrt(3) / 2
    pts = [(cx - s / 2, ytop), (cx + s / 2, ytop), (cx, ytop - h)]
    v = [(x, y, z0) for x, y in pts] + [(x, y, z1) for x, y in pts]
    t = [(0, 1, 2), (3, 4, 5), (0, 1, 4), (0, 4, 3), (1, 2, 5), (1, 5, 4), (2, 0, 3), (2, 3, 5)]
    return v, _orienta(v, t)


def coppi(m, x0, x1, za, ya, zb, yb, tinte, passo=0.18, r=0.035, rng=None):
    """Coppi (canali) a rilievo: tubi a 4 lati lungo la falda da (za, ya) a (zb, yb), sopra la superficie."""
    rng = rng or random.Random(3)
    n = max(2, int((x1 - x0) / passo))
    for i in range(n):
        x = x0 + (i + 0.5) * (x1 - x0) / n
        m.add('tegole', tinte[(i + rng.randrange(len(tinte))) % len(tinte)], *tubo((x, ya + 0.02, za), (x, yb + 0.02, zb), r, r, 4))


def ringhiera(m, asse, a, b, c, y0, y1, tinta, passo=0.13, asta=0.022, montanti=(), mezzi=False):
    """Ringhiera in ferro: aste verticali tra a e b (lungo 'asse' x o z) alla coordinata c dell'altro asse, dal piede y0 alla cima y1.
    Due traverse (alta e bassa) e montanti quadri alle posizioni 'montanti'."""
    def bx(p0, p1, q0, q1, ya, yb):
        return caja(p0, ya, q0, p1, yb, q1) if asse == 'x' else caja(q0, ya, p0, q1, yb, p1)
    n = int((b - a) / passo)
    for i in range(n + 1):
        p = a + (b - a) * (i + 0.5) / (n + 1)
        m.add('metallo', tinta, *bx(p - asta / 2, p + asta / 2, c - asta / 2, c + asta / 2, y0, y1))
    for ya, yb in ((y1 - 0.045, y1), (y0 + 0.08, y0 + 0.11)):
        m.add('metallo', tinta, *bx(a, b, c - 0.02, c + 0.02, ya, yb))
    for p in montanti:
        m.add('metallo', tinta, *bx(p - 0.03, p + 0.03, c - 0.03, c + 0.03, y0, y1 + 0.03))


# --------------------------------------------------------------------------- case a schiera
# colore, persiane, tinta porta, ringhiera, civico, lato porta (-1 sinistra / +1 destra), balcone: lato, tenda, vasi
CASE = [
    dict(int='#cdae6c', band='#bfa05f', pers='#2f5b3a', porta='#5a3d2b', ferro='#2b2d2f', civico='22', lato=-1, bal=-1, tenda='#b59a6a', vasi=True, com=1.6),
    dict(int='#d29582', band='#c4857a', pers='#4a3326', porta='#3d2a20', ferro='#2d4a3a', civico='24', lato=1, bal=1, tenda=None, vasi=False, com=-1.5),
    dict(int='#aaa79b', band='#9a978c', pers='#2f5b3a', porta='#4a3326', ferro='#2b2d2f', civico='26', lato=-1, bal=1, tenda='#c9c0a0', vasi=True, com=1.0),
    dict(int='#a85a4a', band='#98503f', pers='#4a3326', porta='#2f4a3a', ferro='#2d4a3a', civico='28', lato=1, bal=-1, tenda=None, vasi=False, com=-1.8),
]
COPPI = ['#a9553a', '#b8654a', '#94472f']
LARG, PROF, ALT, RISALITA = 6.0, 9.0, 5.9, 1.8


def casa_schiera(i):
    c = CASE[i]
    rng = random.Random(900 + i)
    m = Mod('casa_schiera_%d' % i)
    hw, tinta = LARG / 2, c['int']
    # volume pieno: fianchi chiusi (a filo di x = +-3), si affiancano senza vuoti
    m.add('intonaco', tinta, *caja(-hw, 0, -PROF, hw, ALT, 0))
    # elementi del fronte tutti DAVANTI al muro (z >= 0): zoccolo, marcapiano, cornicione
    m.add('pietra', '#85807a', *caja(-hw, 0, 0, hw, 0.6, 0.04))
    m.add('pietra', '#9a948a', *caja(-hw, 0.6, 0, hw, 0.66, 0.06))
    m.add('intonaco', c['band'], *caja(-hw, 2.92, 0, hw, 3.1, 0.05))
    m.add('intonaco', c['band'], *caja(-hw, ALT - 0.4, 0, hw, ALT, 0.07))
    # tetto in coppi, colmo parallelo alla strada, gronda sporgente sul fronte (nessuno sporto laterale: si affiancano)
    y0 = ALT
    z0, z1 = -PROF - 0.3, 0.55
    tetto_a_falde(m, -hw, z0, hw, z1, y0, ALT + RISALITA, 'x', COPPI[0], COPPI[2])
    zm = (z0 + z1) / 2
    coppi(m, -hw + 0.05, hw - 0.05, z1, y0, zm, ALT + RISALITA, COPPI, rng=rng)
    coppi(m, -hw + 0.05, hw - 0.05, z0, y0, zm, ALT + RISALITA, COPPI, rng=rng)
    m.add('legno', '#4a3a30', *caja(-hw, y0 - 0.13, z1 - 0.06, hw, y0 + 0.02, z1 - 0.01))   # tavola di gronda
    comignolo(m, c['com'], ALT + RISALITA * 0.5, -3.2, 1.2)
    # pluviale scuro sul bordo del fronte (a filo con il vicino) con collare e gomito alla gronda
    px = -hw + 0.12 if c['lato'] > 0 else hw - 0.12
    m.add('metallo', '#3a2c26', *tubo((px, 0.0, 0.1), (px, y0 - 0.05, 0.1), 0.04, 0.04, 6))
    for yy in (0.8, 2.4, 4.0, 5.3):
        m.add('metallo', '#2a201c', *caja(px - 0.06, yy, 0.0, px + 0.06, yy + 0.05, 0.14))
    m.add('metallo', '#3a2c26', *tubo((px, 0.0, 0.1), (px + 0.0, 0.0, 0.5), 0.04, 0.05, 6))
    # porta, pensilina in coppi con mensole di legno, civico
    dx = c['lato'] * 1.75
    m.ins(porta('%s_porta' % m.nome, 1.0, 2.1, c['porta'], False), dx, 0, 0)
    ya, yb, d = 2.78, 2.46, 1.05
    m.add('tegole', COPPI[1], *falda(dx - 1.0, dx + 1.0, 0.0, d, ya, yb, 0.1))
    coppi(m, dx - 0.95, dx + 0.95, 0.0, ya, d, yb, COPPI, rng=rng)
    m.add('legno', '#4a3326', *caja(dx - 1.02, yb - 0.2, d - 0.03, dx + 1.02, yb - 0.04, d + 0.04))   # fascia
    for sx in (-0.82, 0.82):
        m.add('legno', '#5a3d2b', *tubo((dx + sx, 2.05, 0.04), (dx + sx, yb - 0.12, d - 0.1), 0.04, 0.04, 4))
        m.add('legno', '#5a3d2b', *caja(dx + sx - 0.04, yb - 0.18, 0.0, dx + sx + 0.04, yb - 0.1, d - 0.08))
    nx = dx - c['lato'] * 1.0
    m.add('liscio', '#e6e1d2', *caja(nx - 0.16, 1.55, 0.0, nx + 0.16, 1.77, 0.03))
    scritta(m, c['civico'], nx, 1.585, 0.03, 0.14, '#2a2a30', spessore=0.02)
    # contatore e cavi: tocchi da anni 90
    m.add('metallo', '#9b9a94', *caja(dx + c['lato'] * 1.0 - 0.17, 1.0, 0.0, dx + c['lato'] * 1.0 + 0.17, 1.35, 0.1))
    m.add('metallo', '#2a2a2a', *tubo((-hw, 5.2, 0.05), (dx, 2.9, 0.05), 0.02, 0.02, 4))
    # piano terra: finestra con persiane
    wx = -dx * 0.78
    buio = dict(luce='#2a3238', e=0)   # vetro spento di giorno; solo una finestra per casa e' accesa (acceso=True sul primo piano)
    m.ins(finestra('%s_f0' % m.nome, 1.3, 1.3, persiane=c['pers'], telaio='#d9d0b8', cassetta=bool(rng.randrange(2)), **buio), wx, 1.0, 0)
    # primo piano: portafinestra sul balcone e finestra
    bx = c['bal'] * 1.15
    m.ins(finestra('%s_f1' % m.nome, 1.0, 2.0, persiane=c['pers'], telaio='#d9d0b8', tenda=c['tenda'], **buio), bx, 3.22, 0)
    balcone(m, bx, 3.05, 2.7, 0.9, c['ferro'])
    ux = -c['bal'] * 1.8
    luce = dict(luce='#e8d2a0', e=1) if i in (1, 3) else buio
    m.ins(finestra('%s_f2' % m.nome, 1.0, 1.3, persiane=c['pers'], telaio='#d9d0b8', **luce), ux, 3.75, 0)
    if c['vasi']:
        vaso(m, bx - 0.75, 3.17, 0.7, 0.38)
        vaso(m, bx + 0.7, 3.17, 0.7, 0.34)
    # usura: macchie d'umidita' alla base, colature sotto il balcone, intonaco scrostato
    scuro = '#%02x%02x%02x' % tuple(int(int(tinta[k:k + 2], 16) * 0.72) for k in (1, 3, 5))
    for k in range(5):
        x = rng.uniform(-2.7, 2.2)
        m.add('intonaco', scuro, *caja(x, 0.66, 0.0, min(hw, x + rng.uniform(0.4, 1.1)), rng.uniform(0.8, 0.9), 0.012))
    for sx in (-1.3, 1.3):
        m.add('intonaco', scuro, *caja(bx + sx - 0.07, 2.55, 0.0, bx + sx + 0.07, 2.9, 0.012))
    m.add('intonaco', scuro, *caja(-hw, ALT - 0.55, 0.0, hw, ALT - 0.4, 0.012))
    return m


# --------------------------------------------------------------------------- arredo
def lampione_verde():
    """~7 m, palo verde-petrolio con un braccio curvo; Unity: il braccio sporge verso -z (python +z)."""
    m = Mod('lampione_verde')
    VERDE, SCURO = '#1f4f4c', '#17383a'
    m.add('metallo', SCURO, *prisma(0, 0, 0, 0.55, 0.15, 0.12, 8))
    m.add('metallo', VERDE, *prisma(0, 0, 0.55, 0.65, 0.16, 0.16, 8))
    m.add('metallo', VERDE, *prisma(0, 0, 0.65, 6.1, 0.1, 0.055, 8))
    m.add('metallo', SCURO, *caja(-0.07, 0.8, 0.07, 0.07, 1.4, 0.1))       # sportello della morsettiera
    m.add('metallo', SCURO, *prisma(0, 0, 3.0, 3.1, 0.085, 0.085, 8))      # fascetta
    # braccio: quarto di cerchio (raggio 0.9) che si piega verso +z python, poi un tratto dritto
    R, pts = 0.9, []
    for k in range(7):
        a = math.radians(90 * k / 6)
        pts.append((0.0, 6.1 + R * math.sin(a), R - R * math.cos(a)))
    pts.append((0.0, 7.0, 1.45))
    for k in range(len(pts) - 1):
        m.add('metallo', VERDE, *tubo(pts[k], pts[k + 1], 0.05 - 0.004 * k, 0.05 - 0.004 * (k + 1), 6))
    m.add('metallo', SCURO, *prisma(0, 1.45, 6.8, 7.0, 0.26, 0.12, 8))     # cappello della lampada
    m.add('metallo', SCURO, *prisma(0, 1.45, 6.74, 6.8, 0.27, 0.26, 8))
    m.add('vetro', '#fff1c4', *esfera(0, 6.73, 1.45, 0.2, 0.07, 0.2, 8, 3), e=1)
    return m


def muretto_ringhiera():
    """Modulo 2 m su x (centrato), spessore 0.42, muretto a secco 0.55 + ringhiera verde 0.95. Pivot centro base (interrato di 0.25)."""
    m = Mod('muretto_ringhiera')
    rng = random.Random(21)
    tinte = ['#9a9488', '#8a857a', '#a39d90', '#7f7a70', '#8d8576']
    corsi = [(-0.25, 0.08), (0.08, 0.28), (0.28, 0.43), (0.43, 0.53)]
    for k, (ya, yb) in enumerate(corsi):
        x = -1.0
        while x < 1.0 - 1e-6:
            l = min(rng.uniform(0.35, 0.75), 1.0 - x)
            if 1.0 - (x + l) < 0.25:
                l = 1.0 - x
            d = 0.21 + rng.uniform(-0.015, 0.015)
            m.add('pietra', rng.choice(tinte), *caja(x + 0.005, ya, -d, x + l - 0.005, yb + rng.uniform(-0.02, 0.02), d))
            x += l
    m.add('pietra', '#7a7468', *caja(-1.0, 0.53, -0.225, 1.0, 0.58, 0.225))   # cresta
    ringhiera(m, 'x', -0.97, 0.97, 0.0, 0.58, 1.5, '#27402f', montanti=(-0.985, 0.0, 0.985))
    return m


def cordolo_marciapiede():
    """Modulo 2 m su x. Unity: z = 0 filo del cordolo lato strada (quota strada y = 0), il marciapiede si sviluppa verso +z fino a 1.5 m
    (cordolo 0.18 + piastrelle 1.32), quota del piano 0.15. Python: z in [-1.5, 0] (specchio z)."""
    m = Mod('cordolo_marciapiede')
    rng = random.Random(8)
    for k, (xa, xb) in enumerate(((-1.0, 0.0), (0.0, 1.0))):
        m.add('pietra', '#4a4a4e' if k == 0 else '#424246', *caja(xa + 0.005, -0.2, -0.18, xb - 0.005, 0.15 + 0.01 * k, 0.0))
    m.add('cemento', '#6e6e6a', *caja(-1.0, -0.2, -1.5, 1.0, 0.13, -0.18))   # massetto: si vede come fuga tra le piastrelle
    n, righe = 6, 4
    s = 2.0 / n
    dz = 1.32 / righe
    for r in range(righe):
        for c in range(n):
            g = rng.randint(120, 150)
            m.add('piastrelle', '#%02x%02x%02x' % (g, g, g - 3), *caja(-1.0 + c * s + 0.012, 0.13, -0.18 - (r + 1) * dz + 0.012, -1.0 + (c + 1) * s - 0.012, 0.14 + 0.01 * (rng.random() < 0.3), -0.18 - r * dz - 0.012))
    return m


def panchina():
    """Panchina in listoni scuri con struttura in ghisa; 1.8 x 0.55 m, seduta a 0.45. Unity: la seduta guarda -z (python +z)."""
    m = Mod('panchina')
    FERRO, LEGNO = '#1c2420', '#3b2b20'
    for sx in (-0.82, 0.82):
        m.add('metallo', FERRO, *caja(sx - 0.03, 0, 0.14, sx + 0.03, 0.46, 0.2))
        m.add('metallo', FERRO, *obliquo(sx - 0.03, 0, -0.26, sx + 0.03, 0.9, -0.22, 0, -0.1))
        m.add('metallo', FERRO, *caja(sx - 0.03, 0.4, -0.26, sx + 0.03, 0.46, 0.2))
        m.add('metallo', FERRO, *caja(sx - 0.035, 0.6, -0.1, sx + 0.035, 0.66, 0.21))   # bracciolo
    for k in range(4):
        z = -0.2 + k * 0.12
        m.add('legno', LEGNO, *caja(-0.9, 0.46, z, 0.9, 0.5, z + 0.1))
    for k in range(3):
        y = 0.56 + k * 0.12
        m.add('legno', LEGNO, *obliquo(-0.9, y, -0.27 - 0.1 * (y - 0.5) / 0.4 + 0.02, 0.9, y + 0.09, -0.24 - 0.1 * (y - 0.5) / 0.4 + 0.02, 0, 0))
    return m


def cartello_precedenza():
    """Palo zincato 2.8 m con cartello triangolare 'dai la precedenza' (lato 0.9, punta in basso). Unity: faccia verso -z (python +z)."""
    m = Mod('cartello_precedenza')
    m.add('metallo', '#8e9296', *prisma(0, 0, 0, 2.8, 0.035, 0.035, 8))
    m.add('metallo', '#7a7e82', *prisma(0, 0, 2.8, 2.83, 0.04, 0.04, 8))
    yt = 2.65
    m.add('metallo', '#6e7276', *prisma_tri(0, yt, 0.92, 0.04, 0.05))
    m.add('liscio', '#b3262c', *prisma_tri(0, yt, 0.9, 0.05, 0.065))
    h = 0.9 * math.sqrt(3) / 2
    cy = yt - h / 3
    s2 = 0.58
    m.add('liscio', '#e9e6dc', *prisma_tri(0, cy + s2 * math.sqrt(3) / 6, s2, 0.065, 0.075))
    for y in (2.5, 2.0):
        m.add('metallo', '#5b5f63', *caja(-0.05, y, -0.05, 0.05, y + 0.05, 0.04))
    return m


def _pad(m, tinta, cx, cy, cz, rx, ry, rz, rng, droop):
    """Massa di rami piatta (esafoglio) con la punta esterna che cala: il piano di un cedro."""
    v, t = esfera(cx, cy, cz, rx, ry, rz, 6, 3)
    ln = math.hypot(cx, cz) or 1.0
    ux, uz = cx / ln, cz / ln
    out = []
    for x, y, z in v:
        k = 1 + rng.uniform(-0.1, 0.1)
        dx, dz = (x - cx) * k, (z - cz) * k
        out.append((cx + dx, y - droop * (dx * ux + dz * uz) + rng.uniform(-0.05, 0.05), cz + dz))
    m.add('aghi', tinta, out, t)


def cedro(nome, seed, alt, raggio, piani, base=3.4, pendenza=0.0):
    """Cedro del Libano/deodara: tronco massiccio nudo fino a ~3.4 m, poi piani orizzontali di rami che si stringono verso la cima."""
    m = Mod(nome)
    rng = random.Random(seed)
    lean = lambda y: (pendenza * y * 0.05, pendenza * y * 0.02)
    # tronco: leggermente sinuoso
    tr = [(0, 0), (0.1, 0.0), (-0.12, 0.08), (0.06, -0.05), (0.0, 0.0)]
    ys = [0, alt * 0.22, alt * 0.5, alt * 0.78, alt]
    rr = [0.8, 0.6, 0.4, 0.22, 0.05]
    cor = '#4a3a2e'
    m.add('corteccia', cor, *prisma(0, 0, 0, 0.5, 1.0, 0.8, 8))
    for k in range(4):
        a = tr[k], tr[k + 1]
        m.add('corteccia', cor, *tubo((a[0][0] + lean(ys[k])[0], ys[k], a[0][1] + lean(ys[k])[1]), (a[1][0] + lean(ys[k + 1])[0], ys[k + 1], a[1][1] + lean(ys[k + 1])[1]),
                                     rr[k] if k else 0.75, rr[k + 1], 8))
    verdi = ['#2d4d3a', '#34584a', '#294535', '#3a5e46']
    n = piani
    for k in range(n):
        f = k / (n - 1)
        y = base + (alt - 2.2 - base) * f
        R = raggio * (1 - f) ** 0.8 + 1.0
        npad = max(1, int(round(6 - 5 * f ** 0.9)))
        ox, oz = lean(y)
        if npad > 1:
            for j in range(npad):
                a = 2 * math.pi * (j + rng.random() * 0.35) / npad + k * 0.7
                rad = R * rng.uniform(0.5, 0.62)
                cx, cz = ox + rad * math.cos(a), oz + rad * math.sin(a)
                s = rng.uniform(0.85, 1.15)
                _pad(m, rng.choice(verdi), cx, y + rng.uniform(-0.2, 0.2), cz, R * 0.52 * s, 0.7 + 0.25 * (1 - f), R * 0.52 * s, rng, 0.22)
                m.add('corteccia', cor, *tubo((ox * 0.0, y - 0.9, 0.0), (cx * 0.55, y - 0.15, cz * 0.55), 0.09 * (1 - f) + 0.04, 0.04, 4)) if j < 2 else None
            _pad(m, rng.choice(verdi), ox, y + 0.35, oz, R * 0.42, 0.75, R * 0.42, rng, 0.0)
        else:
            _pad(m, rng.choice(verdi), ox, y, oz, R * 0.8, 0.9, R * 0.8, rng, 0.0)
    ox, oz = lean(alt)
    m.add('aghi', '#2d4d3a', *prisma(ox, oz, alt - 3.0, alt, 0.9, 0.0, 6))   # cima
    return m


def parco_giochi():
    """Recinto 8 x 6 m con cancelletto sul lato +z python, altalena a 2 posti, scivolo giallo con scaletta, sabbiera. Pivot al centro."""
    m = Mod('parco_giochi')
    VERDE, GIALLO, BLU, ROSSO = '#2d4a3a', '#d9a516', '#2b5d9b', '#b3262c'
    m.add('gomma', '#55604d', *caja(-3.9, 0, -2.9, 3.9, 0.04, 2.9))
    # recinto: 4 lati di ringhiera verde con montanti ogni 2 m, cancelletto sul lato +z
    ringhiera(m, 'x', -4.0, 4.0, -3.0, 0.04, 1.0, VERDE, passo=0.2, montanti=(-4.0, -2.0, 0.0, 2.0, 4.0))
    ringhiera(m, 'x', -4.0, -0.6, 3.0, 0.04, 1.0, VERDE, passo=0.2, montanti=(-4.0, -2.0, -0.6))
    ringhiera(m, 'x', 0.6, 4.0, 3.0, 0.04, 1.0, VERDE, passo=0.2, montanti=(0.6, 2.0, 4.0))
    ringhiera(m, 'z', -3.0, 3.0, -4.0, 0.04, 1.0, VERDE, passo=0.2, montanti=(-3.0, 0.0, 3.0))
    ringhiera(m, 'z', -3.0, 3.0, 4.0, 0.04, 1.0, VERDE, passo=0.2, montanti=(-3.0, 0.0, 3.0))
    # altalena: telaio ad A, trave a 2.3 m, due seggiolini con catene
    sx0, sz = 0.5, -1.2
    for dx in (0.0, 3.0):
        for dz in (-0.9, 0.9):
            m.add('metallo', '#5b6770', *tubo((sx0 + dx, 2.3, sz), (sx0 + dx, 0.04, sz + dz), 0.045, 0.045, 6))
    m.add('metallo', '#5b6770', *tubo((sx0 - 0.1, 2.3, sz), (sx0 + 3.1, 2.3, sz), 0.05, 0.05, 6))
    for xc in (sx0 + 1.0, sx0 + 2.0):
        for dx in (-0.2, 0.2):
            m.add('metallo', '#3a3d40', *tubo((xc + dx, 2.3, sz), (xc + dx, 0.55, sz), 0.02, 0.02, 4))
        m.add('gomma', '#1e1e1e', *caja(xc - 0.24, 0.48, sz - 0.11, xc + 0.24, 0.54, sz + 0.11))
    # scivolo: piattaforma a 1.3 m su 4 montanti, scaletta, scivolata verso +z python
    cx, cz0 = -2.6, -0.9
    for sx in (-0.42, 0.42):
        for sz2 in (-0.42, 0.42):
            m.add('metallo', BLU, *caja(cx + sx - 0.05, 0.04, cz0 + sz2 - 0.05, cx + sx + 0.05, 2.0 if sz2 < 0 else 1.9, cz0 + sz2 + 0.05))
    m.add('legno', '#8a6a44', *caja(cx - 0.5, 1.25, cz0 - 0.5, cx + 0.5, 1.3, cz0 + 0.5))
    for sx in (-0.5, 0.5):
        m.add('metallo', BLU, *caja(cx + sx - 0.02, 1.3, cz0 - 0.5, cx + sx + 0.02, 1.85, cz0 + 0.0))
    m.add('metallo', BLU, *caja(cx - 0.5, 1.3, cz0 - 0.52, cx + 0.5, 1.85, cz0 - 0.48))
    m.add('metallo', BLU, *caja(cx - 0.5, 1.82, cz0 - 0.5, cx + 0.5, 1.88, cz0 + 0.5))
    for sx in (-0.3, 0.3):   # scaletta sul lato -z
        m.add('metallo', ROSSO, *tubo((cx + sx, 1.25, cz0 - 0.5), (cx + sx, 0.04, cz0 - 1.1), 0.03, 0.03, 4))
    for k in range(1, 6):
        t = k / 6
        m.add('metallo', ROSSO, *tubo((cx - 0.3, 1.25 - t * 1.21, cz0 - 0.5 - t * 0.6), (cx + 0.3, 1.25 - t * 1.21, cz0 - 0.5 - t * 0.6), 0.02, 0.02, 4))
    m.add('liscio', GIALLO, *falda(cx - 0.3, cx + 0.3, cz0 + 0.5, cz0 + 2.7, 1.3, 0.2, 0.05))
    for sx in (-0.3, 0.3):
        m.add('liscio', GIALLO, *falda(cx + sx - 0.025, cx + sx + 0.025, cz0 + 0.5, cz0 + 2.7, 1.45, 0.34, 0.05))
    # sabbiera 1.6 x 1.6
    bx, bz = 2.8, 1.5
    m.add('terra', '#cdb27c', *caja(bx - 0.75, 0.04, bz - 0.75, bx + 0.75, 0.16, bz + 0.75))
    for (x0, z0, x1, z1) in ((-0.8, -0.8, 0.8, -0.72), (-0.8, 0.72, 0.8, 0.8), (-0.8, -0.72, -0.72, 0.72), (0.72, -0.72, 0.8, 0.72)):
        m.add('legno', '#7a5230', *caja(bx + x0, 0.04, bz + z0, bx + x1, 0.28, bz + z1))
    return m


def tettoia_tegole():
    """Tettoia a falda unica in coppi (foto 02) su pilastri di legno, 6.6 x 4.6 m: parapetto salmone con vetrate a sinistra, lato destro aperto.
    Unity: il fronte aperto guarda -z (python +z). Pivot centro base."""
    m = Mod('tettoia_tegole')
    LEGNO, SALMONE, ARANCIO = '#7a5230', '#d6957b', '#c4693f'
    zb, zf = -2.6, 2.9
    ya, yb, t = 3.62, 2.72, 0.14
    m.add('cemento', '#8d8a82', *caja(-3.4, 0, -2.4, 3.4, 0.1, 2.4))
    # muro di fondo e fianco sinistro (a falda)
    m.add('intonaco', SALMONE, *caja(-3.3, 0.1, -2.4, 3.3, 3.4, -2.2))
    m.add('legno', '#5a3d2b', *caja(1.2, 0.1, -2.2, 2.3, 2.15, -2.18))
    m.add('legno', '#4a3326', *caja(-2.5, 1.2, -2.2, -1.2, 2.3, -2.17))
    m.add('vetro', '#9fb0a8', *caja(-2.4, 1.3, -2.17, -1.3, 2.2, -2.16))
    u = lambda z: ya - t + (yb - ya) * (z - zb) / (zf - zb) - 0.03
    m.add('intonaco', SALMONE, *hexa([(-3.3, 0.1, -2.2), (-3.1, 0.1, -2.2), (-3.1, 0.1, 2.4), (-3.3, 0.1, 2.4),
                                      (-3.3, u(-2.2), -2.2), (-3.1, u(-2.2), -2.2), (-3.1, u(2.4), 2.4), (-3.3, u(2.4), 2.4)]))
    # parapetto davanti a sinistra con cappello arancio e vetrate
    m.add('intonaco', SALMONE, *caja(-3.1, 0.1, 1.95, 0.3, 1.0, 2.15))
    m.add('cemento', ARANCIO, *caja(-3.12, 1.0, 1.92, 0.32, 1.06, 2.18))
    for k in range(3):
        x0 = -3.0 + k * 1.1
        m.add('vetro', '#a9b8ae', *caja(x0 + 0.08, 1.12, 2.0, x0 + 1.0, 2.45, 2.03))
        m.add('legno', '#4a3326', *caja(x0 + 0.02, 1.06, 1.98, x0 + 0.08, 2.5, 2.06))
        m.add('legno', '#4a3326', *caja(x0 + 0.02, 2.44, 1.98, x0 + 1.1, 2.5, 2.06))
    # pilastri
    for x in (-3.0, -0.9, 1.2, 3.1):
        m.add('legno', LEGNO, *caja(x - 0.1, 0.1, 2.1, x + 0.1, u(2.15) + 0.0, 2.3))
        m.add('legno', '#5a3d2b', *caja(x - 0.14, 0.1, 2.06, x + 0.14, 0.25, 2.34))   # zoccolo
    # copertura: travetti sotto, lastra in coppi, fascia, gronda
    for x in [-3.5 + k * 0.7 for k in range(11)]:
        m.add('legno', '#6a4426', *falda(x - 0.05, x + 0.05, zb, zf, ya - t, yb - t, 0.13))
    m.add('tegole', '#b5573a', *falda(-3.7, 3.7, zb, zf, ya, yb, t))
    coppi(m, -3.65, 3.65, zb, ya, zf, yb, COPPI, passo=0.2, rng=random.Random(5))
    m.add('legno', '#4a3326', *caja(-3.7, yb - 0.3, zf - 0.05, 3.7, yb - 0.02, zf + 0.03))
    m.add('metallo', '#6a6e72', *tubo((-3.7, yb - 0.28, zf + 0.06), (3.7, yb - 0.28, zf + 0.06), 0.05, 0.05, 6))
    m.add('metallo', '#3a2c26', *tubo((3.3, 0.1, zf + 0.06), (3.3, yb - 0.28, zf + 0.06), 0.04, 0.04, 6))
    m.add('tegole', '#94472f', *caja(-3.72, ya - 0.0, zb - 0.02, 3.72, ya + 0.08, zb + 0.18))   # colmo contro il muro
    return m


MODELLI = [lambda: casa_schiera(0), lambda: casa_schiera(1), lambda: casa_schiera(2), lambda: casa_schiera(3), lampione_verde,
           muretto_ringhiera, cordolo_marciapiede, panchina, cartello_precedenza,
           lambda: cedro('cedro_0', 17, 18.0, 6.2, 8, base=4.0), lambda: cedro('cedro_1', 29, 20.0, 5.6, 9, base=3.8, pendenza=0.9),
           parco_giochi, tettoia_tegole]
SCRITTA = 'scritta_viale_europa'
SCRITTA_DIM = (6.0, 1.5)   # lunghezza (lungo z Unity, verso di lettura +z) x larghezza (x Unity)


def scritta_viale_europa():
    """Decal piatto: quad con texture RGBA (scritta bianca 'Viale Europa' + freccia). Unity: giace sul piano xz a y = 0.01,
    il testo si legge procedendo verso +z (i tetti delle lettere puntano a -x). Materiale 'scritta_viale_europa_ffffff' ->
    texture/scritta_viale_europa.png (l'importatore usa il nome). Il materiale va impostato in trasparenza / alpha clip dall'integratore."""
    from PIL import Image, ImageDraw, ImageFont
    W, H = 2048, 512
    img = Image.new('RGBA', (W, H), (255, 255, 255, 0))
    d = ImageDraw.Draw(img)
    for f in ('C:/Windows/Fonts/arialbd.ttf', '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf', 'DejaVuSans-Bold.ttf'):
        try:
            font = ImageFont.truetype(f, 300)
            break
        except OSError:
            font = ImageFont.load_default(300)
    d.text((40, H / 2 - 4), 'Viale Europa', font=font, fill=(255, 255, 255, 255), anchor='lm')
    # freccia di corsia dipinta davanti al testo (verso +z = destra nell'immagine): corpo + punta
    x0 = 1700
    d.rectangle([x0, H / 2 - 30, x0 + 190, H / 2 + 30], fill=(255, 255, 255, 255))
    d.polygon([(x0 + 160, H / 2 - 120), (x0 + 330, H / 2), (x0 + 160, H / 2 + 120)], fill=(255, 255, 255, 255))
    # usura: vernice scrostata (buchi nell'alfa) e velatura
    rng = random.Random(4)
    for _ in range(900):
        x, y, r = rng.randrange(W), rng.randrange(H), rng.randint(2, 9)
        d.ellipse([x - r, y - r, x + r, y + r], fill=(255, 255, 255, 0))
    px = img.load()
    for x in range(W):
        for y in range(H):
            r_, g_, b_, a_ = px[x, y]
            if a_:
                px[x, y] = (r_, g_, b_, int(a_ * rng.uniform(0.72, 1.0)))
    (USCITA / 'texture').mkdir(parents=True, exist_ok=True)
    img.save(USCITA / 'texture' / (SCRITTA + '.png'))
    L, Wd = SCRITTA_DIM
    # vertici obj: x_obj = -x_unity; testo letto verso +z con tetti verso -x unity (= +x obj): u lungo z, v lungo x_obj
    y = 0.01
    q = [(-Wd / 2, y, -L / 2, 0, 0), (Wd / 2, y, -L / 2, 0, 1), (Wd / 2, y, L / 2, 1, 1), (-Wd / 2, y, L / 2, 1, 0)]
    righe = ['# %s - v5, decal piatto 1 unita = 1 m' % SCRITTA, 'mtllib %s.mtl' % SCRITTA, 'o %s' % SCRITTA]
    righe += ['v {:g} {:g} {:g}'.format(a, b, c) for a, b, c, _, _ in q] + ['vt {:g} {:g}'.format(u, v) for _, _, _, u, v in q]
    A, B, C = [q[i][:3] for i in range(3)]
    n_y = (B[2] - A[2]) * (C[0] - A[0]) - (B[0] - A[0]) * (C[2] - A[2])   # componente y di (B-A)x(C-A)
    ordine = (1, 2, 3, 4) if n_y > 0 else (1, 4, 3, 2)
    righe += ['usemtl %s_ffffff' % SCRITTA, 'f {0}/{0} {1}/{1} {2}/{2} {3}/{3}'.format(*ordine)]
    (USCITA / (SCRITTA + '.obj')).write_text('\n'.join(righe) + '\n')
    (USCITA / (SCRITTA + '.mtl')).write_text('newmtl %s_ffffff\nKd 1.000 1.000 1.000\nmap_Kd texture/%s.png\nd 1.0\n' % (SCRITTA, SCRITTA))


def bbox(nome):
    """Ingombro in Unity (x, y, -z python) del modello."""
    xs, ys, zs = [], [], []
    for _, v, _ in tutte_le_parti(nome):
        for x, y, z in v:
            xs.append(x); ys.append(y); zs.append(-z)
    return [(min(a), max(a)) for a in (xs, ys, zs)]


def controlla_tutto():
    """python3 viale_europa_nuova.py --controlla: facce sovrapposte (strumenti/controlla_mesh.py) su ogni modello."""
    from controlla_mesh import controlla
    for fn in MODELLI:
        n = fn().nome
        nt, c = controlla(n)
        print('== {}: {} triangoli, {} coppie di parti con facce sovrapposte'.format(n, nt, len(c)))
        for (a, b), ar in c[:8]:
            print('   {:7.4f} m2  {}  <->  {}'.format(ar, a, b))


def main():
    USCITA.mkdir(parents=True, exist_ok=True)
    for f in list(USCITA.glob('*.obj')) + list(USCITA.glob('*.mtl')):
        f.unlink()
    rapporto = []
    for fn in MODELLI:
        m = fn()
        c5.scrivi(m.nome, USCITA, ROT)
        rapporto.append((m.nome, conta_tri(m.nome), bbox(m.nome)))
    scritta_viale_europa()
    rapporto.append((SCRITTA, 2, [(-SCRITTA_DIM[1] / 2, SCRITTA_DIM[1] / 2), (0.01, 0.01), (-SCRITTA_DIM[0] / 2, SCRITTA_DIM[0] / 2)]))
    tex = USCITA / 'texture'
    usate = set()
    for f in USCITA.glob('*.mtl'):
        usate |= {r.split('/')[-1] for r in f.read_text().split() if r.startswith('texture/')}
    for t in usate:
        if (TEX / t).exists():
            shutil.copy(TEX / t, tex / t)
    if UNITY.parent.exists():   # copia in Unity (i .meta li crea l'editor): sovrascrive, non cancella
        UNITY.mkdir(parents=True, exist_ok=True)
        shutil.copytree(USCITA, UNITY, dirs_exist_ok=True)
    for n, tri, bb in rapporto:
        print('{:22s} {:5d} tri   Unity x [{:6.2f},{:6.2f}]  y [{:6.2f},{:6.2f}]  z [{:6.2f},{:6.2f}]'.format(n, tri, *[v for r in bb for v in r]))
    print('texture:', ', '.join(sorted(usate)))


if __name__ == '__main__':
    import sys
    controlla_tutto() if '--controlla' in sys.argv else main()
