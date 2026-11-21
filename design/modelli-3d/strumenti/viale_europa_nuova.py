#!/usr/bin/env python3
"""v5: case a schiera e arredo urbano di Viale Europa (Canolo Nuova), un .obj per modello (piu' arredo_nuova.py: recinzione, siepe, cassonetti, auto...).

Dopo la generazione: blender_rifinitura.py (pulizia, normali, controlli, copia in Assets) e blender_render.py (contact sheet); vedi i loro docstring.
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
from arredo_nuova import MODELLI_ARREDO, barra, cinta
from geo import REG, Mod, _orienta, caja, conta_tri, cross, esfera, obliquo, prisma, sub, tubo, tutte_le_parti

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

def senza_retri(m):
    """Toglie le facce che guardano verso -z (dentro il muro) e stanno sul piano z = 0 del muro o fino a 5 cm dentro: porta, toppe, zoccolo,
    cornici e gli elementi inseriti (finestre, porta) hanno il retro li', invisibile ma coplanare fra parti diverse (z-fighting nei controlli)."""
    for v, t in m.parti.values():
        t[:] = [f for f in t if not (-0.05 < v[f[0]][2] < 1e-9 and all(abs(v[i][2] - v[f[0]][2]) < 1e-9 for i in f)
                                     and cross(sub(v[f[1]], v[f[0]]), sub(v[f[2]], v[f[0]]))[2] < 0)]
    for f in m.figli:
        if f[3] == 0 and f[4] == 0:
            senza_retri(REG[f[0]])
    return m


# --------------------------------------------------------------------------- case a schiera
# Sequenza verso est dalla bottega (28, rossa): 26 ocra con balcone curvo, 24 gialla, 22 ocra con tenda, 20 salmone; poi 18 e 16 grigie (foto 05 nuova).
# colore (spento, anni 90), persiane, tinta porta, ringhiera, civico, lato porta (-1 sinistra / +1 destra), balcone: lato, tenda, vasi, curvo
CASE = [
    dict(int='#c2aa78', band='#b39b6a', pers='#3f5a3f', porta='#5a3d2b', ferro='#3a3f3c', civico='26', lato=-1, bal=-1, tenda='#b59a6a', vasi=True, com=1.6, curvo=True),
    dict(int='#c9b676', band='#b9a665', pers='#4a3326', porta='#3d2a20', ferro='#3a3f3c', civico='24', lato=1, bal=1, tenda=None, vasi=False, com=-1.5, curvo=False),
    dict(int='#b9a06f', band='#a99060', pers='#3f5a3f', porta='#4a3326', ferro='#3a3f3c', civico='22', lato=-1, bal=1, tenda='#c9c0a0', vasi=True, com=1.0, curvo=False),
    dict(int='#c49a8c', band='#b38a7e', pers='#4a3326', porta='#2f4a3a', ferro='#3a403c', civico='20', lato=1, bal=-1, tenda=None, vasi=False, com=-1.8, curvo=False),
]
# case grigie a due piani (foto 05 nuova): intonaco grigio macchiato, balcone lungo con balaustra curva in ferro, portone in ferro battuto
GRIGIE = [
    dict(int='#a8a59b', band='#908d84', civico='18', lato=1, pers='#6a4a36', avv='#9a6a58', com=-1.4),
    dict(int='#9c9a92', band='#86847c', civico='16', lato=-1, pers='#5b4030', avv='#8f6552', com=1.5),
]
COPPI = ['#a9553a', '#b8654a', '#94472f']
LARG, PROF, ALT, RISALITA = 6.0, 9.0, 5.9, 1.8


def balcone_ferro(m, x, y, larg, prof, tinta, curvo=False, passo=0.14):
    """Balcone con soletta in pietra e balaustra in ferro (aste dritte o a pancia, passo 0.14), corrimano e sbarre laterali."""
    m.add('pietra', '#a8a290', *caja(x - larg / 2, y, 0.0, x + larg / 2, y + 0.12, prof))
    n = int(larg / passo)
    for i in range(n + 1):
        px = x - larg / 2 + 0.05 + i * (larg - 0.1) / n
        if curvo:
            s = 1 if i % 2 == 0 else -1
            ts = [k / 3 for k in range(4)]
            L = [(px - 0.016 + s * 0.045 * math.sin(math.pi * t), y + 0.12 + 0.88 * t) for t in ts]
            R = [(px + 0.016 + s * 0.045 * math.sin(math.pi * t), y + 0.12 + 0.88 * t) for t in ts]
            m.add('metallo', tinta, *cinta(L, R, prof - 0.04, prof - 0.012))
        else:
            m.add('metallo', tinta, *caja(px - 0.012, y + 0.12, prof - 0.04, px + 0.012, y + 1.0, prof - 0.016))
    m.add('metallo', tinta, *caja(x - larg / 2, y + 1.0, prof - 0.05, x + larg / 2, y + 1.05, prof))
    for sx in (-1, 1):
        m.add('metallo', tinta, *caja(x + sx * (larg / 2 - 0.025) - 0.0125, y + 0.12, 0.0, x + sx * (larg / 2 - 0.025) + 0.0125, y + 1.0, prof))


def _tetto_e_pluviale(m, c_com, px, ALTE, ris, z0, z1, rng, tegole=COPPI):
    tetto_a_falde(m, -LARG / 2, z0, LARG / 2, z1, ALTE, ALTE + ris, 'x', tegole[0], tegole[2])
    zm = (z0 + z1) / 2
    coppi(m, -LARG / 2 + 0.05, LARG / 2 - 0.05, z1, ALTE, zm, ALTE + ris, tegole, rng=rng)
    coppi(m, -LARG / 2 + 0.05, LARG / 2 - 0.05, z0, ALTE, zm, ALTE + ris, tegole, rng=rng)
    m.add('legno', '#4a3a30', *caja(-LARG / 2, ALTE - 0.13, z1 - 0.06, LARG / 2, ALTE + 0.02, z1 - 0.01))   # tavola di gronda
    comignolo(m, c_com, ALTE + ris * 0.5, -3.2, 1.2)
    m.add('metallo', '#3a2c26', *tubo((px, 0.0, 0.1), (px, ALTE - 0.05, 0.1), 0.04, 0.04, 6))
    for yy in (0.8, 2.4, 4.0, 5.3):
        m.add('metallo', '#2a201c', *caja(px - 0.06, yy, 0.0, px + 0.06, yy + 0.05, 0.14))
    m.add('metallo', '#3a2c26', *tubo((px, 0.0, 0.1), (px, 0.0, 0.5), 0.04, 0.05, 6))


def casa_schiera(i, civico_override=None, nome_override=None):
    if i >= 4:
        return casa_grigia(i, civico_override=civico_override, nome_override=nome_override)
    c = CASE[i].copy()
    if civico_override is not None:
        c['civico'] = civico_override
    rng = random.Random(900 + i)
    m = Mod(nome_override or 'casa_schiera_%d' % i)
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
    px = -hw + 0.12 if c['lato'] > 0 else hw - 0.12
    _tetto_e_pluviale(m, c['com'], px, y0, RISALITA, -PROF - 0.3, 0.55, rng)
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
    balcone_ferro(m, bx, 3.05, 2.7, 0.9, c['ferro'], curvo=c['curvo'])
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
        m.add('intonaco', scuro, *caja(x, 0.66, 0.0, min(hw, x + rng.uniform(0.4, 1.1)), rng.uniform(0.8, 0.9), 0.007))
    for sx in (-1.3, 1.3):
        m.add('intonaco', scuro, *caja(bx + sx - 0.07, 2.55, 0.0, bx + sx + 0.07, 2.9, 0.007))
    m.add('intonaco', scuro, *caja(-hw, ALT - 0.55, 0.0, hw, ALT - 0.4, 0.007))
    return senza_retri(m)


def casa_grigia(i, civico_override=None, nome_override=None):
    """Casa a schiera grigia a 2 piani (foto 05 nuova): intonaco grigio macchiato, balcone lungo con balaustra curva, portone in ferro battuto,
    persiana di legno, avvolgibili, gronda larga, antenna. Stessa larghezza (6 m) e profondita' delle altre; fronte a z = 0."""
    c = GRIGIE[i - 4].copy()
    if civico_override is not None:
        c['civico'] = civico_override
    rng = random.Random(950 + i)
    m = Mod(nome_override or 'casa_schiera_%d' % i)
    hw, tinta, lato = LARG / 2, c['int'], c['lato']
    m.add('intonaco', tinta, *caja(-hw, 0, -PROF, hw, ALT, 0))
    m.add('cemento', '#76736c', *caja(-hw, 0, 0, hw, 0.55, 0.04))                  # zoccolo
    m.add('intonaco', c['band'], *caja(-hw, ALT - 0.4, 0, hw, ALT, 0.07))          # cornicione
    ris = 1.4
    px = -hw + 0.12 if lato > 0 else hw - 0.12
    grigio_tetto = ['#8c5f4a', '#9a6c56', '#7d5242']
    _tetto_e_pluviale(m, c['com'], px, ALT, ris, -PROF - 0.3, 0.85, rng, tegole=grigio_tetto)
    m.add('legno', '#4a3a30', *caja(-hw, ALT - 0.3, 0.8, hw, ALT - 0.12, 0.88))   # fascia di gronda larga
    # piano terra: portone in ferro battuto (a due battenti) e porta a persiana
    dx = lato * 1.55
    m.add('pietra', '#8a867c', *caja(dx - 0.88, 0.0, 0.0, dx - 0.76, 2.5, 0.1))
    m.add('pietra', '#8a867c', *caja(dx + 0.76, 0.0, 0.0, dx + 0.88, 2.5, 0.1))
    m.add('pietra', '#8a867c', *caja(dx - 0.88, 2.5, 0.0, dx + 0.88, 2.63, 0.1))
    m.add('metallo', '#2c2a24', *caja(dx - 0.76, 0.0, 0.0, dx + 0.76, 2.5, 0.05))
    ORO = '#7a6a40'
    for s in (-1, 1):                                                               # due battenti con grata a losanghe e riquadri
        cx = dx + s * 0.38
        m.add('metallo', ORO, *caja(cx - 0.34, 0.28, 0.05, cx + 0.34, 0.31, 0.065))
        m.add('metallo', ORO, *caja(cx - 0.34, 2.15, 0.05, cx + 0.34, 2.18, 0.065))
        for p0, p1 in (((cx - 0.33, 0.35), (cx + 0.33, 1.25)), ((cx + 0.33, 0.35), (cx - 0.33, 1.25)),
                       ((cx - 0.33, 1.25), (cx + 0.33, 2.1)), ((cx + 0.33, 1.25), (cx - 0.33, 2.1))):
            m.add('metallo', ORO, *barra(p0, p1, 0.028, 0.05, 0.068))
        m.add('metallo', ORO, *caja(cx - 0.02, 1.0, 0.05, cx + 0.02, 1.5, 0.07))
    m.add('cemento', '#9a978c', *caja(dx - 1.0, 0.0, 0.0, dx + 1.0, 0.13, 0.5))     # gradino
    px2 = -dx * 0.82
    m.add('legno', c['pers'], *caja(px2 - 0.5, 0.0, 0.0, px2 + 0.5, 2.2, 0.045))     # porta a persiana
    for k in range(8):
        m.add('legno', '#3e2c20', *caja(px2 - 0.45, 0.25 + k * 0.23, 0.045, px2 + 0.45, 0.29 + k * 0.23, 0.062))
    nx = dx + lato * 1.1
    m.add('liscio', '#e6e1d2', *caja(nx - 0.16, 1.55, 0.0, nx + 0.16, 1.77, 0.03))
    scritta(m, c['civico'], nx, 1.585, 0.03, 0.14, '#2a2a30', spessore=0.02)
    m.add('metallo', '#9b9a94', *caja(nx - 0.17, 0.95, 0.0, nx + 0.17, 1.3, 0.1))     # contatore
    # primo piano: balcone lungo con soletta di cemento e balaustra curva, portafinestra con avvolgibile e finestra
    m.add('cemento', '#9b988f', *caja(-hw, 2.85, 0.0, hw, 3.05, 1.12))
    m.add('cemento', '#8d8a82', *caja(-hw, 2.78, 0.0, hw, 2.85, 1.08))
    n = int((LARG - 0.2) / 0.15)
    for k in range(n + 1):
        x = -hw + 0.1 + k * (LARG - 0.2) / n
        s = 1 if k % 2 == 0 else -1
        ts = [j / 3 for j in range(4)]
        L = [(x - 0.018 + s * 0.05 * math.sin(math.pi * t), 3.05 + 0.9 * t) for t in ts]
        R = [(x + 0.018 + s * 0.05 * math.sin(math.pi * t), 3.05 + 0.9 * t) for t in ts]
        m.add('metallo', '#3a3f3c', *cinta(L, R, 1.06, 1.1))
    m.add('metallo', '#3a3f3c', *caja(-hw, 3.95, 1.05, hw, 4.01, 1.12))
    for sx in (-1, 1):                                                              # sbarre laterali del balcone
        for zz in (0.3, 0.6, 0.9):
            m.add('metallo', '#3a3f3c', *caja(sx * (hw - 0.02) - 0.012, 3.05, zz - 0.012, sx * (hw - 0.02) + 0.012, 3.95, zz + 0.012))
    buio = dict(luce='#2a3238', e=0)
    m.ins(finestra('%s_f1' % m.nome, 1.0, 2.0, persiane=c['avv'], telaio='#cfc8b4', **buio), -lato * 1.5, 3.22, 0)
    m.ins(finestra('%s_f2' % m.nome, 1.0, 1.3, persiane=c['avv'], telaio='#cfc8b4', **buio), lato * 1.4, 3.7, 0)
    # usura: macchie scure di umidita', colature dalle ringhiere e dalla gronda, intonaco scrostato
    scuro = '#%02x%02x%02x' % tuple(int(int(tinta[k:k + 2], 16) * 0.74) for k in (1, 3, 5))
    for k in range(7):
        x = rng.uniform(-2.9, 2.0)
        m.add('intonaco', scuro, *caja(x, 0.55, 0.0, min(hw, x + rng.uniform(0.4, 1.3)), rng.uniform(0.9, 1.5), 0.007))
    for k in range(5):
        x = rng.uniform(-2.8, 2.7)
        m.add('intonaco', scuro, *caja(x, rng.uniform(1.6, 2.2), 0.0, x + rng.uniform(0.1, 0.18), 2.76, 0.007))
    for k in range(4):
        x = rng.uniform(-2.8, 2.7)
        m.add('intonaco', scuro, *caja(x, rng.uniform(4.4, 4.9), 0.0, x + rng.uniform(0.1, 0.2), ALT - 0.4, 0.007))
    # antenna TV sul colmo
    ax = hw - 0.9 if lato < 0 else -hw + 0.9
    ym = ALT + ris * 0.5
    m.add('metallo', '#8a8d8f', *tubo((ax, ym, -4.2), (ax, ym + 2.0, -4.2), 0.02, 0.016, 4))
    for k in range(3):
        m.add('metallo', '#8a8d8f', *tubo((ax - 0.4, ym + 1.0 + 0.35 * k, -4.2), (ax + 0.4, ym + 1.0 + 0.35 * k, -4.2), 0.012, 0.012, 4))
    return senza_retri(m)


# --------------------------------------------------------------------------- arredo
def lampione_verde():
    """~7.4 m, palo verde-petrolio con braccio corto (foto 01/02/05) e lampada piatta a 'cobra' lunga 0.5 m; Unity: il braccio sporge verso -z (python +z).
    La luce va a (0, 7.2, -0.75) in Unity."""
    m = Mod('lampione_verde')
    VERDE, SCURO = '#1f4f4c', '#17383a'
    m.add('metallo', SCURO, *prisma(0, 0, 0, 0.55, 0.15, 0.12, 8))
    m.add('metallo', VERDE, *prisma(0, 0, 0.55, 0.65, 0.16, 0.16, 8))
    m.add('metallo', VERDE, *prisma(0, 0, 0.65, 7.4, 0.1, 0.06, 8))
    m.add('metallo', SCURO, *caja(-0.07, 0.8, 0.07, 0.07, 1.4, 0.1))       # sportello della morsettiera
    m.add('metallo', SCURO, *prisma(0, 0, 3.0, 3.1, 0.085, 0.085, 8))      # fascetta
    # braccio: quarto di cerchio (raggio 0.5) che si piega verso +z python, poi un tratto dritto fino a z 0.7
    R, pts = 0.5, []
    for k in range(5):
        a = math.radians(90 * k / 4)
        pts.append((0.0, 6.86 + R * math.sin(a), R - R * math.cos(a)))
    pts.append((0.0, 7.36, 0.7))
    for k in range(len(pts) - 1):
        m.add('metallo', VERDE, *tubo(pts[k], pts[k + 1], 0.045 - 0.004 * k, 0.045 - 0.004 * (k + 1), 6))
    # corpo lampada piatto 0.5 x 0.22 x 0.08, inclinato di 10 gradi verso la punta, vetro sotto
    za, zb, dy = 0.5, 1.0, 0.088
    m.add('metallo', SCURO, *hexa([(-0.11, 7.28, za), (0.11, 7.28, za), (0.11, 7.28 - dy, zb), (-0.11, 7.28 - dy, zb),
                                   (-0.11, 7.36, za), (0.11, 7.36, za), (0.11, 7.36 - dy, zb), (-0.11, 7.36 - dy, zb)]))
    m.add('vetro', '#fff1c4', *hexa([(-0.09, 7.265, za + 0.03), (0.09, 7.265, za + 0.03), (0.09, 7.265 - dy, zb - 0.03), (-0.09, 7.265 - dy, zb - 0.03),
                                     (-0.09, 7.28, za + 0.03), (0.09, 7.28, za + 0.03), (0.09, 7.28 - dy, zb - 0.03), (-0.09, 7.28 - dy, zb - 0.03)]), e=1)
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


def _cordolo(nome, prof):
    """Modulo 2 m su x. Unity: z = 0 filo del cordolo lato strada (quota strada y = 0), il marciapiede si sviluppa verso +z fino a 'prof' m
    (cordolo 0.18 + piastrelle), quota del piano 0.14. Le piastrelle sono TEXTURE (materiale 'piastrelle', 0.6 m per ripetizione), non geometria. Python: z in [-prof, 0]."""
    m = Mod(nome)
    for k, (xa, xb) in enumerate(((-1.0, 0.0), (0.0, 1.0))):
        m.add('pietra', '#4a4a4e' if k == 0 else '#424246', *caja(xa + 0.005, -0.2, -0.18, xb - 0.005, 0.15 + 0.01 * k, 0.0))
    m.add('piastrelle', '#8a7f78', *caja(-1.0, -0.2, -prof, 1.0, 0.14, -0.18))
    return m


def cordolo_marciapiede():
    return _cordolo('cordolo_marciapiede', 1.5)


def cordolo_marciapiede_largo():
    return _cordolo('cordolo_marciapiede_largo', 2.3)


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


def _pad(m, tinta, cx, cy, cz, rx, ry, rz, rng, droop, rot=0.0, sl=(0.0, 0.0)):
    """Massa di rami piatta (esafoglio) con la punta esterna che cala: il piano di un cedro. rot = rotazione attorno a y (l'ellisse non guarda sempre
    nella stessa direzione), sl = pendenza (x, z) del palco: un lato sta piu' alto dell'altro."""
    v, t = esfera(cx, cy, cz, rx, ry, rz, 6, 3)
    ln = math.hypot(cx, cz) or 1.0
    ux, uz = cx / ln, cz / ln
    cr, sr = math.cos(rot), math.sin(rot)
    out = []
    for x, y, z in v:
        k = 1 + rng.uniform(-0.1, 0.1)
        dx, dz = (x - cx) * k, (z - cz) * k
        dx, dz = dx * cr - dz * sr, dx * sr + dz * cr
        out.append((cx + dx, y - droop * (dx * ux + dz * uz) + sl[0] * dx + sl[1] * dz + rng.uniform(-0.05, 0.05), cz + dz))
    m.add('aghi', tinta, out, t)


def cedro(nome, seed, alt, raggio, piani, base=4.5, pendenza=0.0):
    """Cedro dell'Atlante (foto 05 nuova e 02): tronco robusto e dritto, palchi PIATTI e orizzontali con il cielo fra l'uno e l'altro, larghi quasi quanto alti
    in basso (raggio nominale 'raggio', con i cuscini fino a ~1,15 R), asimmetrici (2-4 direzioni preferite per palco), cima arrotondata a due cuscini. Una sola tinta
    per gli aghi (la variazione la da' la texture). Palchi irregolari: distanza verticale, raggio, numero e rotazione dei cuscini e inclinazione variano da un palco all'altro."""
    m = Mod(nome)
    rng = random.Random(seed)
    lean = lambda y: (pendenza * y * 0.05, pendenza * y * 0.02)
    ys = [0, alt * 0.22, alt * 0.5, alt * 0.78, alt - 1.0]
    tr = [(0, 0), (0.12, 0.0), (-0.12, 0.08), (0.06, -0.05), (0.0, 0.0)]
    rr = [0.75, 0.62, 0.5, 0.36, 0.2]
    cor, verde = '#4a3a2e', '#2b4a37'
    m.add('corteccia', cor, *prisma(0, 0, 0, 0.5, 0.95, 0.75, 8))     # allargamento alla base
    for k in range(4):
        a, b = tr[k], tr[k + 1]
        m.add('corteccia', cor, *tubo((a[0] + lean(ys[k])[0], ys[k], a[1] + lean(ys[k])[1]), (b[0] + lean(ys[k + 1])[0], ys[k + 1], b[1] + lean(ys[k + 1])[1]),
                                     rr[k], rr[k + 1], 8))
    n = piani
    fs = sorted(min(1.0, max(0.0, (k + rng.uniform(-0.3, 0.3)) / (n - 1))) for k in range(n))   # quote dei palchi: spaziatura irregolare
    for k, f in enumerate(fs):
        y = base + (alt - 3.4 - base) * f + rng.uniform(-0.3, 0.3)
        R = raggio * (1 - 0.72 * f ** 1.1) * rng.uniform(0.86, 1.1)
        ox, oz = lean(y)
        ox, oz = ox + rng.uniform(-0.1, 0.1) * R, oz + rng.uniform(-0.1, 0.1) * R
        ta, ps = rng.uniform(0, 2 * math.pi), rng.uniform(-0.09, 0.09)           # inclinazione del palco: direzione e pendenza
        sl = (ps * math.cos(ta), ps * math.sin(ta))
        _pad(m, verde, ox, y + 0.15, oz, R * 0.5, 0.45, R * 0.5, rng, 0.0, rot=rng.uniform(0, math.pi), sl=sl)   # centro: copre il tronco
        nd = rng.choice((2, 3, 3, 4)) if f < 0.6 else rng.choice((2, 2, 3))
        a0 = rng.uniform(0, 2 * math.pi)
        for j in range(nd):
            a = a0 + j * 2 * math.pi / nd + rng.uniform(-0.6, 0.6)
            r = R * rng.uniform(0.45, 0.65)
            cx, cz = ox + r * math.cos(a), oz + r * math.sin(a)
            rot = a + rng.uniform(-0.7, 0.7)                                       # cuscino piu' lungo lungo il ramo, ma non sempre
            _pad(m, verde, cx, y + rng.uniform(-0.2, 0.2) + sl[0] * (cx - ox) + sl[1] * (cz - oz), cz, R * rng.uniform(0.5, 0.72), 0.4, R * rng.uniform(0.38, 0.62),
                 rng, 0.3, rot=rot)       # cuscino piatto, punta che cala
            if j < 2:   # ramo grosso dal tronco al cuscino
                m.add('corteccia', cor, *tubo((ox, y - 0.2, oz), (cx * 0.85 + ox * 0.15, y - 0.45, cz * 0.85 + oz * 0.15), 0.12 * (1 - f) + 0.05, 0.05, 5))
            if j == 0:  # prolungamento sfrangiato della punta
                _pad(m, verde, ox + 0.95 * R * math.cos(a), y - 0.3, oz + 0.95 * R * math.sin(a), R * 0.32, 0.3, R * 0.32, rng, 0.3, rot=rot)
    ox, oz = lean(alt - 2.2)
    _pad(m, verde, ox, alt - 1.8, oz, 1.5, 0.55, 1.5, rng, 0.0)     # cima: due cuscini arrotondati
    _pad(m, verde, ox, alt - 0.75, oz, 0.9, 0.5, 0.9, rng, 0.0)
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
    m.add('terra', '#cdb27c', *caja(bx - 0.75, 0.06, bz - 0.75, bx + 0.75, 0.16, bz + 0.75))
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
    m.add('legno', '#5a3d2b', *caja(1.2, 0.1, -2.21, 2.3, 2.15, -2.18))
    m.add('legno', '#4a3326', *caja(-2.5, 1.2, -2.21, -1.2, 2.3, -2.17))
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
    for x in (-2.95, -0.9, 1.2, 3.1):
        m.add('legno', LEGNO, *caja(x - 0.1, 0.12, 2.1, x + 0.1, u(2.15) + 0.0, 2.3))
        m.add('legno', '#5a3d2b', *caja(x - 0.14, 0.11, 2.06, x + 0.14, 0.25, 2.34))   # zoccolo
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


MODELLI = ([lambda i=i: casa_schiera(i) for i in range(6)]
           + [lambda: casa_schiera(1, civico_override='34', nome_override='casa_schiera_1_34'),
              lambda: casa_schiera(2, civico_override='36', nome_override='casa_schiera_2_36'),
              lambda: casa_schiera(3, civico_override='38', nome_override='casa_schiera_3_38'),
              lambda: casa_schiera(4, civico_override='30', nome_override='casa_schiera_4_30'),
              lambda: casa_schiera(5, civico_override='32', nome_override='casa_schiera_5_32')]
           + [lampione_verde, muretto_ringhiera, cordolo_marciapiede, cordolo_marciapiede_largo, panchina, cartello_precedenza,
              lambda: cedro('cedro_0', 17, 19.0, 5.0, 6, base=4.5), lambda: cedro('cedro_1', 29, 21.0, 5.2, 7, base=4.8, pendenza=0.9),
              parco_giochi, tettoia_tegole]
           + MODELLI_ARREDO)
RITIRATI = ['scritta_viale_europa']   # tolto (era l'etichetta di Street View, non vernice): si cancella da obj_v5/nuova e da Resources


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
    rapporto, nomi = [], []
    for fn in MODELLI:
        m = fn()
        for ext in ('.obj', '.mtl'):   # solo i miei: nella cartella ci sono anche bottega e laghetto (altri script)
            (USCITA / (m.nome + ext)).unlink(missing_ok=True)
        c5.scrivi(m.nome, USCITA, ROT, dec=3)
        nomi.append(m.nome)
        rapporto.append((m.nome, conta_tri(m.nome), bbox(m.nome)))
    for n in RITIRATI:
        for d in (USCITA, UNITY):
            for f in list(d.glob(n + '.*')) + list((d / 'texture').glob(n + '.*')):
                f.unlink()
    tex = USCITA / 'texture'
    tex.mkdir(exist_ok=True)
    usate = set()
    for n in nomi:
        usate |= {r.split('/')[-1] for r in (USCITA / (n + '.mtl')).read_text().split() if r.startswith('texture/')}
    for t in usate:
        if (TEX / t).exists():
            shutil.copy(TEX / t, tex / t)
    if UNITY.parent.exists():   # copia in Unity (i .meta li crea l'editor): sovrascrive, non cancella
        UNITY.mkdir(parents=True, exist_ok=True)
        (UNITY / 'texture').mkdir(exist_ok=True)
        for n in nomi:
            for ext in ('.obj', '.mtl'):
                shutil.copy(USCITA / (n + ext), UNITY / (n + ext))
        for t in usate:
            if (tex / t).exists() and not (UNITY / 'texture' / t).exists():
                shutil.copy(tex / t, UNITY / 'texture' / t)
    for n, tri, bb in rapporto:
        print('{:26s} {:5d} tri   Unity x [{:6.2f},{:6.2f}]  y [{:6.2f},{:6.2f}]  z [{:6.2f},{:6.2f}]'.format(n, tri, *[v for r in bb for v in r]))
    print('texture:', ', '.join(sorted(usate)))


if __name__ == '__main__':
    import sys
    controlla_tutto() if '--controlla' in sys.argv else main()
