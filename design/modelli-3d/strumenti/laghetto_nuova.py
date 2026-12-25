#!/usr/bin/env python3
"""Laghetto di Canolo Nuova (foto 06 di paese_canolo_nuova): chiosco-bar, fontanella, tettoia, scalinata, steccati a croce, pini laricio, latifoglie spoglie.

Uso: python3 laghetto_nuova.py  ->  design/modelli-3d/obj_v5/nuova/*.obj,.mtl,texture/  (+ copia in Assets/Resources/Models/v5/nuova, senza toccare i .meta)
Tocca solo i file dei propri modelli (gli altri modelli di obj_v5/nuova restano com'erano) e cancella quelli ritirati (scritte a terra: erano etichette di Street View).

Convenzioni = canolo_v5.scrivi / vegetazione_v5: 1 unita = 1 m, Y su, modello Python con FRONTE verso +z, scritto con rotazione di 180 gradi
(l'importatore OBJ di Unity specchia x: x_unity = x_python, z_unity = -z_python). Quindi in Unity il fronte guarda -z.
Pivot (a quota 0): chiosco_bar = centro della porta; fontana_tettoia, tettoia_legno, steccato_croce = centro base; scalinata_steccato = centro del gradino piu' basso
(la salita va verso +z Unity); pini = base del tronco.
IL CHIOSCO fa eccezione solo nel modo di costruirlo: come la bottega e' costruito direttamente in coordinate Unity (fronte sul piano z=0 che guarda -z, corpo verso +z,
porta in x=0) e scritto con bottega_nuova.scrivi_specchiato: il risultato in Unity e' identico al vecchio (stesso pivot, stesso orientamento).
Niente alpha: le chiome dei pini sono ciuffi a geometria (stelle a ombrello a due facce, materiale 'aghi').
"""
import math
import random
import shutil
from pathlib import Path

import bottega_nuova as bn
import canolo_v5 as c5
import edifici_v4 as ed4
import edifici_v5 as e5
from edifici_v4 import tetto_a_falde
from genera import _orienta, cross, sub, tetto
from geo import Mod, caja, esfera, obliquo, piano, prisma, tubo, tutte_le_parti

AQUI = Path(__file__).resolve().parent
RADICE = AQUI.parent
USCITA = RADICE / 'obj_v5' / 'nuova'
UNITY = RADICE.parent.parent / 'Assets' / 'Resources' / 'Models' / 'v5' / 'nuova'
ROT = (math.pi, 1.0, 0.0, 0.0, 0.0)
RITIRATI = ['piazzale_scritte', 'scritte_incrocio']   # etichette di Street View, non vernice vera
UNITY_DIRETTI = ['chiosco_bar']                       # costruiti in coordinate Unity e scritti con bn.scrivi_specchiato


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


def testo(m, t, cx, y0, zface, h, tinta, e=0, sp=0.02):
    """Scritta in rilievo sul piano zface (facciata che guarda -z, come nella bottega): lettere da zface - sp a zface."""
    return e5.scritta(m, t, cx, y0, zface - sp, h, tinta, e, sp)


# --------------------------------------------------------------------------- chiosco bar (coordinate Unity, fronte -z)
def cono_gelato(m, cx, cy, zf, k=1.0, pallini=('#e7b9a8', '#e8dfb8')):
    """Marchio di gelato sbiadito, piatto sul piano zf: cono + due palline (spessore 3 cm)."""
    m.add('liscio', '#c9a46a', *tubo((cx, cy + 0.28 * k, zf), (cx, cy, zf), 0.085 * k, 0.012, 6))
    for i, c in enumerate(pallini):
        m.add('liscio', c, *esfera(cx, cy + (0.32 + 0.14 * i) * k, zf, 0.1 * k, 0.085 * k, 0.025, 8, 4))
    m.add('liscio', '#b0584a', *esfera(cx, cy + 0.56 * k, zf, 0.03 * k, 0.03 * k, 0.025, 6, 3))


def tazzina(m, cx, cy, zf, k=1.0, c='#8a6a50'):
    """Marchio del caffe' sbiadito: tazzina con manico e due volute di vapore (piatta sul piano zf)."""
    m.add('liscio', c, *piano((cx - 0.09 * k, cy + 0.1 * k, zf - 0.004), (cx + 0.09 * k, cy + 0.1 * k, zf - 0.004),
                              (cx + 0.06 * k, cy, zf - 0.004), (cx - 0.06 * k, cy, zf - 0.004), (cx, cy, zf - 1)))
    m.add('liscio', c, *tubo((cx + 0.1 * k, cy + 0.07 * k, zf - 0.004), (cx + 0.13 * k, cy + 0.045 * k, zf - 0.004), 0.012 * k, 0.012 * k, 4))
    m.add('liscio', c, *caja(cx - 0.1 * k, cy - 0.015 * k, zf - 0.006, cx + 0.1 * k, cy, zf))
    for dx in (-0.03, 0.03):
        m.add('liscio', c, *caja(cx + dx * k - 0.005, cy + 0.13 * k, zf - 0.004, cx + dx * k + 0.005, cy + 0.2 * k, zf))


def tenda_sciupata(m, x0, x1, y, prof, c1, c2, n):
    """Tenda a strisce verde/panna da sistemare: colori sbiaditi, due strisce afflosciate sul davanti, mantovana strappata, un braccio piegato.
    prof < 0 = sporgenza verso l'esterno (-z); la tenda e' ancorata al muro (z=-0.02) a quota y + 0.5."""
    dw = (x1 - x0) / n
    za = prof
    for i in range(n):
        c = c1 if i % 2 == 0 else c2
        x = x0 + i * dw
        sag = 0.0
        if i in (4, 5):
            sag = 0.22 if i == 4 else 0.12          # striscia vinta: il bordo anteriore cala
        m.add('tessuto', c, *obliquo(x, y - sag, za, x + dw, y + 0.5, za + 0.03, 0, -0.02 - za))
        if i != 7:                                   # un pezzo di mantovana strappato via
            m.add('tessuto', c, *caja(x, y - 0.2 - sag, za, x + dw, y - sag + 0.01, za + 0.03))
            m.add('tessuto', c, *tubo((x + dw / 2, y - 0.2 - sag, za + 0.015), (x + dw / 2 + 0.001, y - 0.2 - sag, za + 0.015), dw / 2, dw / 2, 8))
    # macchie di ruggine / muffa sul telo
    m.add('crosta', '#4a4a38', *obliquo(x0 + 3 * dw + 0.02, y + 0.12, za * 0.55, x0 + 3 * dw + 0.2, y + 0.3, za * 0.55 + 0.03, 0, -0.02 - za * 0.55 - 0.0))
    # rullo sul muro e bracci: quello destro e' piegato a meta'
    m.add('metallo', '#3a3d40', *tubo((x0 - 0.03, y + 0.5, -0.03), (x1 + 0.03, y + 0.5, -0.03), 0.03, 0.03, 6))
    m.add('metallo', '#3a3d40', *tubo((x0, y - 0.2, za + 0.02), (x0, y + 0.5, -0.04), 0.012, 0.012, 5))
    xr = x1
    m.add('metallo', '#3a3d40', *tubo((xr, y - 0.2 - 0.05, za + 0.02), (xr, y + 0.02, za * 0.45), 0.012, 0.012, 5))
    m.add('metallo', '#3a3d40', *tubo((xr, y + 0.02, za * 0.45), (xr, y + 0.5, -0.04), 0.012, 0.012, 5))


def pluviale_gronda(m, x, zg, yg, tinta='#5a4a40'):
    """Pluviale che parte dal canale (z = zg, sporgente) e scende sulla parete (z=-0.07) con un gomito."""
    bn.catena(m, 'metallo', tinta, [(x, yg, zg), (x, yg - 0.2, zg * 0.4 - 0.05), (x, yg - 0.35, -0.07)], 0.04, 6)
    bn.pluviale(m, x, -0.07, 0.2, yg - 0.35, tinta)


def ritaglia(u0, y0, u1, y1, buchi):
    """Rettangolo di facciata meno le aperture (u0, y0, u1, y1): macchie e intonaco scrostato non passano su porte, vetrine e targhe."""
    pezzi = [(u0, y0, u1, y1)]
    for a, b, c, d in buchi:
        nuovi = []
        for p, q, r, s in pezzi:
            if r <= a or p >= c or s <= b or q >= d:
                nuovi.append((p, q, r, s))
                continue
            m0, m1 = max(p, a), min(r, c)
            nuovi += [t for t in ((p, q, a, s), (c, q, r, s), (m0, q, m1, b), (m0, d, m1, s)) if t[2] - t[0] > 0.01 and t[3] - t[1] > 0.01]
        pezzi = nuovi
    return pezzi


def chiosco_bar():
    """Chiosco-bar di Canolo, a livello di dettaglio della bottega: ~10 x 6 m, un piano, colmo ~3,5 m.
    Fronte (-z) sul piano z=0: a sinistra il banco di mescita con tenda a strisce da sistemare, al centro la porta a vetri (pivot x=0), a destra insegna BAR, frigo dei gelati,
    cassa del ghiaccio, bacheca e cartellone. Magazzino laterale in legno con porta di lamiera a destra, piccolo retro sul lato posteriore."""
    m = Mod('chiosco_bar')
    X0, X1, D, H = -4.6, 3.0, 4.2, 2.95
    CAV = 0.6                         # profondita' del vano del banco e della porta rientrata
    WIN = (-4.0, -0.9, 1.05, 2.2)     # x0, x1, davanzale, architrave
    PORTA = (-0.55, 0.55, 2.15)       # vano porta (x0, x1, h)
    MURO, GRIGIO = '#e6e3da', '#8a867a'   # bianco sporco (foto 06)
    COPPI, COLMO = '#a8523a', '#7a3a2c'
    VERDE = '#3f6a46'
    ZF, ZB = -0.85, D + 0.85          # gronde
    YE, YR, SP = H + 0.02, H + 0.6, 0.15

    # ---- muri: fronte con il vano del banco e il vano della porta, volume pieno dietro
    bn.muro_z(m, 'intonaco', MURO, X0, X1, 0, H, 0, CAV, [(WIN[0], WIN[1], WIN[2], WIN[3]), (PORTA[0], PORTA[1], 0, PORTA[2])])
    m.add('intonaco', MURO, *caja(X0, 0, CAV, X1, H, D))
    zm = bn.tetto_v(m, X0 - 0.8, X1 + 0.8, ZF, ZB, YE, YR, COPPI, COLMO, SP, fascia='#5a4636', grondaia='#6a5a50')
    for xa, xb in ((X0, X0 + 0.15), (X1 - 0.15, X1)):
        bn.timpano(m, 'intonaco', MURO, xa, xb, [(0, H), (D, H), (zm, YR - 0.2)])
    # travetti sotto la gronda anteriore e posteriore
    for k in range(11):
        x = X0 - 0.6 + k * 0.9
        for z0, z1 in ((ZF + 0.02, 0.0), (D, ZB - 0.02)):
            y0, y1 = bn.quota_tetto(z0, ZF, ZB, YE, YR, SP), bn.quota_tetto(z1, ZF, ZB, YE, YR, SP)
            bn.falda(m, 'legno', '#5a4636', x, x + 0.08, z0, y0 - 0.005, z1, y1 - 0.005, 0.1)
    # comignolo e antenna (anni 90)
    ed4.comignolo(m, -1.9, bn.quota_tetto(3.2, ZF, ZB, YE, YR, SP) + 0.1, 3.2, 1.2)
    m.add('metallo', '#52575c', *tubo((0.8, YR + 0.05, zm), (0.8, YR + 1.9, zm), 0.022, 0.018, 5))
    for i in range(3):
        m.add('metallo', '#52575c', *tubo((0.8, YR + 1.9 - i * 0.2, zm - 0.45 + i * 0.05), (0.8, YR + 1.9 - i * 0.2, zm + 0.45 - i * 0.05), 0.012, 0.012, 4))
    # pluviali: angolo anteriore sinistro e destro
    pluviale_gronda(m, X0 + 0.1, ZF - 0.07, YE - SP - 0.1)
    pluviale_gronda(m, X1 - 0.12, ZF - 0.07, YE - SP - 0.1)

    # ---- zoccolo sporco (a lastre, interrotto dalla porta), colature e macchie sotto la gronda
    for a, b in ((X0 - 0.03, PORTA[0] - 0.1), (PORTA[1] + 0.1, X1 + 0.03)):     # si ferma agli stipiti
        m.add('cemento', GRIGIO, *caja(a, 0, -0.03, b, 0.45, 0.0))
        m.add('cemento', '#a29e92', *caja(a, 0.45, -0.045, b, 0.5, 0.0))
    m.add('cemento', GRIGIO, *caja(X0 - 0.03, 0, 0, X0, 0.45, D))
    m.add('cemento', GRIGIO, *caja(X0 - 0.03, 0, D, X1 + 0.03, 0.45, D + 0.03))
    # aperture e targhe del fronte: porta con stipiti, banco, targa GELATI, civico, bacheca, cartellone, insegna BAR
    buchi = [(PORTA[0] - 0.1, 0, PORTA[1] + 0.1, PORTA[2] + 0.1), (WIN[0] - 0.08, WIN[2] - 0.12, WIN[1] + 0.08, WIN[3] + 0.08), (-4.5, 1.4, -4.1, 2.75),
             (0.66, 1.55, 0.9, 1.77), (1.0, 1.12, 1.75, 1.87), (2.2, 1.05, 2.85, 1.95), (0.9, 1.98, 2.95, 2.88)]

    def macchia(tinta, x0, y0, x1, y1, z):
        for a, b, c, d in ritaglia(x0, y0, x1, y1, buchi):
            m.add('crosta', tinta, *caja(a, b, z, c, d, 0.01))

    rng = random.Random(1994)
    for (x, w, h) in ((-4.45, 0.3, 1.2), (-0.8, 0.22, 0.9), (0.7, 0.2, 1.4), (2.55, 0.16, 0.8), (-2.2, 0.12, 0.5), (1.6, 0.14, 0.6)):
        macchia('#a8a28c', x, H - h, x + w, H, -0.01)
    for _ in range(8):
        x = rng.uniform(X0 + 0.1, X1 - 0.2)
        y0, x1, y1 = rng.uniform(0.5, 1.0), x + rng.uniform(0.04, 0.12), rng.uniform(0.9, 1.4)
        macchia('#9a9482', x, y0, x1, y1, -0.013)
    macchia('#8d8a78', X0 + 0.002, 0.5, X1 - 0.002, 0.9, -0.007)         # risalita dell'umidita'

    # ---- vano del banco: fondo scuro, ripiani con bottiglie, macchina del caffe', banco di legno che sporge, cornice
    xa, xb, ys, yt = WIN
    m.add('liscio', '#2b2622', *caja(xa, ys, CAV - 0.03, xb, yt, CAV - 0.005))
    for y in (1.5, 1.88):
        m.add('legno', '#6b4a2f', *caja(xa + 0.1, y, CAV - 0.3, xb - 0.1, y + 0.04, CAV - 0.03))
        for i in range(9):
            x = xa + 0.3 + i * 0.31 + rng.uniform(-0.05, 0.05)
            m.add('vetro', rng.choice(['#3f6a3a', '#7a4a22', '#c9b57a', '#9a3a2a']), *prisma(x, CAV - 0.17, y + 0.04, y + 0.04 + rng.uniform(0.22, 0.34), 0.045, 0.03, 5))
    for i in range(5):    # tazzine sul ripiano basso
        m.add('liscio', '#e8e6df', *prisma(xa + 0.3 + i * 0.15 + 2.0, CAV - 0.12, 1.54, 1.6, 0.03, 0.025, 6))
    m.add('metallo', '#a6acb0', *caja(xa + 0.35, 1.11, CAV - 0.6, xa + 0.95, 1.55, CAV - 0.1))     # macchina del caffe'
    m.add('liscio', '#2a2a2a', *caja(xa + 0.4, 1.4, CAV - 0.62, xa + 0.9, 1.5, CAV - 0.6))
    m.add('metallo', '#2a2a2a', *caja(xa + 0.45, 1.22, CAV - 0.64, xa + 0.5, 1.4, CAV - 0.6))
    m.add('metallo', '#2a2a2a', *caja(xa + 0.8, 1.22, CAV - 0.64, xa + 0.85, 1.4, CAV - 0.6))
    m.add('legno', '#7a5634', *caja(xa - 0.08, ys, -0.32, xb + 0.08, ys + 0.06, CAV - 0.03))       # piano del banco
    m.add('legno', '#5c3f25', *caja(xa - 0.08, ys - 0.12, -0.32, xb + 0.08, ys, 0.0))              # fascia sotto il piano
    m.add('cemento', GRIGIO, *caja(xa - 0.08, 0.0, -0.3, xb + 0.08, 0.08, -0.045))     # gradino di cemento sporco sotto il banco
    for a, b, c, d in ((xa - 0.08, ys + 0.06, xa + 0.02, yt + 0.08), (xb - 0.02, ys + 0.06, xb + 0.08, yt + 0.08), (xa - 0.08, yt - 0.02, xb + 0.08, yt + 0.08)):
        m.add('legno', '#5c3f25', *caja(a, b, -0.05, c, d, 0.0))      # cornice del vano
    # tendine a meta' vetrina, sui due lati (stoffa, con bacchetta)
    for a, b in ((xa + 0.02, xa + 0.45), (xb - 0.5, xb - 0.02)):
        m.add('tessuto', '#e6e0cc', *caja(a, 1.55, 0.05, b, 2.15, 0.075))
        m.add('metallo', '#3a3d40', *tubo((a - 0.02, 2.16, 0.06), (b + 0.02, 2.16, 0.06), 0.01, 0.01, 4))
    # tenda a strisce da sistemare
    tenda_sciupata(m, xa - 0.05, xb + 0.05, 1.95, -1.0, '#4f7a58', '#ddd7c0', 12)

    # ---- porta a vetri (rientrata) con maniglione, soglia, zerbino, lampada
    d0, d1, dh = PORTA
    zp = CAV - 0.05
    m.add('legno', '#3b2a20', *caja(d0, 0, zp - 0.04, d0 + 0.07, dh, CAV))
    m.add('legno', '#3b2a20', *caja(d1 - 0.07, 0, zp - 0.04, d1, dh, CAV))
    m.add('legno', '#3b2a20', *caja(d0, dh - 0.07, zp - 0.04, d1, dh, CAV))
    m.add('legno', '#3b2a20', *caja(d0 + 0.07, 0.0, zp - 0.04, d1 - 0.07, 0.3, zp))       # zoccolo della porta
    m.add('liscio', '#1c2428', *caja(d0 + 0.07, 0.3, zp - 0.02, d1 - 0.07, dh - 0.07, zp))   # vetro scuro (opaco)
    m.add('legno', '#3b2a20', *caja(-0.02, 0.3, zp - 0.04, 0.02, dh - 0.07, zp))             # montante centrale
    m.add('metallo', '#9ca1a4', *tubo((0.24, 0.9, zp - 0.12), (0.24, 1.35, zp - 0.12), 0.016, 0.016, 6))   # maniglione
    for y in (0.95, 1.3):
        m.add('metallo', '#9ca1a4', *tubo((0.24, y, zp - 0.12), (0.24, y, zp - 0.04), 0.01, 0.01, 4))
    m.add('metallo', '#9ca1a4', *tubo((-0.24, 0.9, zp - 0.12), (-0.24, 1.35, zp - 0.12), 0.016, 0.016, 6))
    for y in (0.95, 1.3):
        m.add('metallo', '#9ca1a4', *tubo((-0.24, y, zp - 0.12), (-0.24, y, zp - 0.04), 0.01, 0.01, 4))
    m.add('liscio', '#c9c4b0', *caja(-0.12, 1.6, zp - 0.025, 0.12, 1.66, zp - 0.02))   # cartellino APERTO (senza lettere: il lettering costa troppo)
    m.add('pietra', '#9a9484', *caja(d0 - 0.03, 0, 0.0, d1 + 0.03, 0.1, CAV))                # soglia
    m.add('pietra', '#aaa492', *caja(d0, 0.1, 0.0, d1, 0.15, 0.25))
    m.add('tessuto', '#5a4a40', *caja(-0.4, 0.0, -0.5, 0.4, 0.025, -0.1))                    # zerbino
    for a, b in ((d0 - 0.1, d0), (d1, d1 + 0.1)):
        m.add('legno', '#5c3f25', *caja(a, 0, -0.05, b, dh + 0.1, 0.0))
    m.add('legno', '#5c3f25', *caja(d0 - 0.1, dh, -0.05, d1 + 0.1, dh + 0.1, 0.0))
    # lampada sopra la porta: staffa, vetro emissivo, cappuccio
    m.add('metallo', '#3a3d40', *caja(-0.06, 2.3, -0.05, 0.06, 2.5, 0.0))
    m.add('metallo', '#3a3d40', *asta((0, 2.4, -0.04), (0, 2.4, -0.3), 0.018))
    m.add('vetro', '#ffd98a', *prisma(0, -0.32, 2.22, 2.46, 0.1, 0.1, 8), e=1)
    m.add('metallo', '#3a3d40', *prisma(0, -0.32, 2.46, 2.54, 0.13, 0.04, 8))
    m.add('metallo', '#3a3d40', *prisma(0, -0.32, 2.2, 2.22, 0.06, 0.06, 8))

    # ---- insegna BAR anni 90 (cassonetto spento) con i marchi sbiaditi di gelati e caffe'
    bx0, bx1, by0, by1, bz = 0.95, 2.9, 2.03, 2.83, -0.17
    m.add('metallo', '#3a3d40', *caja(bx0 - 0.05, by0 - 0.05, bz, bx1 + 0.05, by1 + 0.05, 0.0))
    m.add('liscio', '#cfc6aa', *caja(bx0, by0, bz - 0.015, bx1, by1, bz))   # tavola liscia: la texture 'insegna' (macchie) copriva la B
    testo(m, 'BAR', 1.45, by0 + 0.3, bz - 0.015, 0.38, '#8a3f38')
    testo(m, 'GELATI  CAFFE', 1.45, by0 + 0.1, bz - 0.015, 0.09, '#6d5a44')
    m.add('liscio', '#b9ad8c', *caja(bx0 + 0.05, by0 + 0.22, bz - 0.02, bx1 - 0.05, by0 + 0.235, bz - 0.015))
    cono_gelato(m, 2.28, by0 + 0.12, bz - 0.02, 0.95)
    tazzina(m, 2.68, by0 + 0.33, bz - 0.02, 1.2, '#8a6a50')
    # targa smaltata 'GELATI' sul fronte a sinistra del vano e bandiera di latta sullo spigolo
    bn.cartello(m, ['GELATI'], -4.3, 2.35, 0.065, 0.4, 0.0, '#6c8ab0', '#e0dcc8', cornice='#3a3d40', s=-1, mat='insegna', interlinea=1.5)
    cono_gelato(m, -4.3, 1.43, -0.125, 0.6)
    m.add('metallo', '#3a3d40', *caja(X0 + 0.02, 1.95, -0.35, X0 + 0.06, 2.45, -0.05))      # bandiera di latta perpendicolare al muro
    m.add('insegna', '#d8cfb4', *caja(X0 - 0.01, 1.95, -0.7, X0 + 0.03, 2.45, -0.35))
    m.add('insegna', '#d8cfb4', *caja(X0 + 0.05, 1.95, -0.7, X0 + 0.09, 2.45, -0.35))
    m.add('liscio', '#b0584a', *caja(X0 + 0.03, 2.2, -0.62, X0 + 0.05, 2.38, -0.42))
    # numero civico, bacheca con avvisi, cartellone pubblicitario
    m.add('legno', '#6a3f20', *caja(0.66, 1.55, -0.05, 0.9, 1.77, 0.0))
    testo(m, '14', 0.78, 1.6, -0.05, 0.12, '#e8c070')
    bk0, bk1 = 1.05, 1.7
    m.add('legno', '#3a2a1c', *caja(bk0 - 0.05, 1.12, -0.07, bk1 + 0.05, 1.87, 0.0))
    m.add('liscio', '#6b5a45', *caja(bk0, 1.17, -0.075, bk1, 1.82, -0.07))
    for k, (x, y, w, h, t) in enumerate(((bk0 + 0.05, 1.5, 0.2, 0.28, 'stampa_a'), (bk0 + 0.3, 1.25, 0.26, 0.2, 'stampa_b'), (bk0 + 0.32, 1.52, 0.22, 0.26, 'stampa_a'), (bk0 + 0.08, 1.2, 0.15, 0.2, 'stampa_b'))):
        m.add(t, '#efe8d0' if k % 2 == 0 else '#d6c8a0', *caja(x, y, -0.082, x + w, y + h, -0.075))
    m.add('liscio', '#1d2528', *caja(bk0, 1.17, -0.1, bk1, 1.82, -0.095))   # vetro scuro appena davanti agli avvisi (opaco): resta il bordo
    m.add('legno', '#3a2a1c', *caja(bk0 - 0.05, 1.12, -0.11, bk1 + 0.05, 1.17, -0.07))
    m.add('legno', '#2f2418', *caja(2.2, 1.05, -0.05, 2.85, 1.95, 0.0))                    # cartellone
    m.add('stampa_b', '#e6d8a8', *caja(2.24, 1.09, -0.065, 2.81, 1.91, -0.05))
    m.add('liscio', '#b0584a', *caja(2.24, 1.5, -0.067, 2.81, 1.58, -0.065))
    cono_gelato(m, 2.52, 1.12, -0.07, 0.9, ('#d9a2a0', '#e8dfb8'))

    # ---- frigo dei gelati e cassa del ghiaccio davanti al fronte, sul lato della porta
    f0, f1 = 0.75, 1.95
    m.add('liscio', '#e6e8e6', *caja(f0, 0.12, -0.65, f1, 0.9, -0.055))                       # cassone
    m.add('liscio', '#3a5a8a', *caja(f0 - 0.01, 0.55, -0.66, f1 + 0.01, 0.72, -0.65))         # fascia blu
    for x in (f0 + 0.1, f1 - 0.1):
        m.add('liscio', '#6d6d6a', *caja(x - 0.04, 0.0, -0.63, x + 0.04, 0.12, -0.53))          # piedini
        m.add('liscio', '#6d6d6a', *caja(x - 0.04, 0.0, -0.17, x + 0.04, 0.12, -0.07))
    m.add('liscio', '#c9ccca', *caja(f0 - 0.02, 0.9, -0.67, f1 + 0.02, 0.96, -0.05))              # cornice del coperchio
    for k in range(2):                                                                         # coperchi scorrevoli di vetro (scuri e opachi)
        a = f0 + 0.04 + k * 0.57
        m.add('liscio', '#2d3a40', *caja(a, 0.96, -0.63, a + 0.55, 0.985, -0.09))
    m.add('liscio', '#c9ccca', *caja(f0 + 0.57, 0.96, -0.63, f0 + 0.6, 1.0, -0.09))
    cono_gelato(m, f0 + 0.2, 0.2, -0.665, 0.6)
    m.add('metallo', '#2a2a2a', *tubo((f1 + 0.04, 0.05, -0.13), (f1 + 0.04, 0.05, -0.07), 0.02, 0.02, 5))
    i0, i1 = 2.03, 2.78
    m.add('liscio', '#3a6ea5', *caja(i0, 0.0, -0.53, i1, 0.62, -0.055))                       # cassa del ghiaccio
    m.add('liscio', '#e6e6e0', *caja(i0 - 0.02, 0.62, -0.55, i1 + 0.02, 0.69, -0.05))
    m.add('liscio', '#2c5688', *caja(i0 + 0.05, 0.62, -0.57, i1 - 0.05, 0.66, -0.55))
    testo(m, 'GHIACCIO', (i0 + i1) / 2, 0.28, -0.53, 0.075, '#e8e8e2')

    # ---- sedie e tavolini di plastica bianca sotto la tenda e vicino al banco
    m.ins(bn.tavolo(), -3.3, 0, -1.75, rot=8)
    m.ins(bn.sedia(), -3.3, 0, -2.52, rot=0)
    m.ins(bn.sedia(), -3.25, 0, -1.0, rot=185)
    m.ins(bn.tavolo(), -1.7, 0, -2.0, rot=-10)
    m.ins(bn.sedia(), -2.46, 0, -2.0, rot=90)
    m.ins(bn.sedia(), -.92, 0, -2.1, rot=-95)

    # ---- fianco sinistro: finestra con persiane e tin 'CAFFE'; retro: finestre e piccolo ripostiglio
    m.ins(bn.fin(0.9, 1.2, persiane=VERDE, luce='#1d2a26', e=0, lamelle=True), X0, 1.15, 2.4, rot=-90)
    for k in range(5):
        for a, b, c, d in ritaglia(0.8 + 0.35 * k, 0.9 + 0.2 * k, 0.86 + 0.35 * k, 1.6 + 0.15 * k, [(0.3, 1.4, 1.4, 2.15), (1.9, 1.1, 2.9, 2.4)]):   # targa e finestra del fianco
            m.add('crosta', '#a8a28c', *caja(X0 - 0.004, b, a, X0, d, c))
    c = Mod('chiosco_caffe')     # targa di latta sul fianco sinistro: costruita come una facciata (fuori = -z) e ruotata di 90 gradi
    c.add('legno', '#4a3a2c', *caja(-0.5, -0.05, -0.05, 0.5, 0.6, 0.0))
    c.add('insegna', '#a84a38', *caja(-0.46, -0.01, -0.065, 0.46, 0.56, -0.05))
    testo(c, 'CAFFE', -0.08, 0.22, -0.065, 0.11, '#e0d4b8')
    tazzina(c, 0.32, 0.12, -0.075, 1.1, '#e0d4b8')
    m.ins(c, X0, 1.5, 0.85, rot=90)
    m.ins(bn.fin(0.8, 1.1, persiane=VERDE, luce='#1d2a26', e=0, lamelle=False), -4.0, 1.25, D, rot=0)
    m.ins(bn.fin(0.8, 1.1, persiane=VERDE, luce='#1d2a26', e=0, lamelle=False), 1.4, 1.25, D, rot=0)
    # retro: ripostiglio con tetto a una falda e porta
    m.add('intonaco', MURO, *caja(-3.5, 0, D, -0.5, 2.5, D + 1.6))
    bn.falda(m, 'tegole', COPPI, -3.65, -0.35, D - 0.02, 2.68, D + 1.8, 2.4, 0.08)
    m.add('legno', '#5a4636', *caja(-3.65, 2.28, D + 1.8, -0.35, 2.4, D + 1.84))
    m.add('metallo', '#6a5a50', *tubo((-3.6, 2.28, D + 1.88), (-0.4, 2.28, D + 1.88), 0.04, 0.04, 6))
    m.ins(ed4.porta('chiosco_porta_retro', 0.85, 2.0, '#4b3a2c', soglia=False), -2.0, 0, D + 1.6, rot=0)
    for a, b in ((-3.53, -2.5), (-1.5, -0.47)):       # zoccolo del ripostiglio interrotto alla porta
        m.add('cemento', GRIGIO, *caja(a, 0, D, b, 0.4, D + 1.63))
    # un bidone del gas e qualche cassetta dietro
    m.add('metallo', '#b8412e', *prisma(-0.2, D + 0.7, 0, 0.7, 0.17, 0.17, 10))

    # ---- magazzino laterale a destra: assi di legno, tetto di lamiera a una falda, porta di lamiera con catenaccio
    mx0, mx1, mz0, mz1 = X1, X1 + 1.9, 0.5, 3.6
    m.add('legno', '#4a3828', *caja(mx0, 0, mz0, mx1, 2.1, mz1))
    for k in range(int((mx1 - mx0) / 0.32)):      # assi verticali sul fronte e sul fianco destro
        x = mx0 + 0.16 + k * 0.32
        m.add('legno', '#3a2c20', *caja(x - 0.012, 0, mz0 - 0.012, x + 0.012, 2.1, mz0))
    for k in range(int((mz1 - mz0) / 0.32)):
        z = mz0 + 0.16 + k * 0.32
        m.add('legno', '#3a2c20', *caja(mx1, 0, z - 0.012, mx1 + 0.012, 2.1, z + 0.012))
    px0, px1 = 3.3, 4.55
    m.add('metallo', '#4a4e50', *caja(px0 - 0.06, 0, mz0 - 0.05, px1 + 0.06, 2.0, mz0))       # telaio
    m.add('metallo', '#7e8688', *caja(px0, 0, mz0 - 0.06, px1, 1.94, mz0 - 0.05))              # anta di lamiera
    for k in range(int((px1 - px0) / 0.1) + 1):                                                 # onde della lamiera
        x = px0 + k * 0.1
        m.add('metallo', '#6e7678', *caja(x, 0, mz0 - 0.075, x + 0.04, 1.94, mz0 - 0.06))
    m.add('crosta', '#8a4a30', *caja(px0, 0, mz0 - 0.077, px1, 0.3, mz0 - 0.075))              # ruggine in basso
    m.add('metallo', '#2a2a2a', *caja(px1 - 0.3, 0.98, mz0 - 0.09, px1 - 0.05, 1.04, mz0 - 0.075))   # chiavistello
    m.add('metallo', '#c9a227', *prisma(px1 - 0.12, mz0 - 0.1, 0.9, 0.98, 0.03, 0.03, 8))     # lucchetto
    bn.falda(m, 'metallo', '#8a8f91', mx0 - 0.05, mx1 + 0.2, mz0 - 0.25, 2.42, mz1 + 0.2, 2.18, 0.04)
    for k in range(int((mx1 + 0.2 - mx0 + 0.05) / 0.12)):
        x = mx0 - 0.05 + k * 0.12 + 0.04
        bn.falda(m, 'metallo', '#777d80', x, x + 0.045, mz0 - 0.25, 2.445, mz1 + 0.2, 2.205, 0.02)
    m.add('metallo', '#5a4a40', *tubo((mx0 - 0.03, 2.38, mz0 - 0.3), (mx1 + 0.17, 2.38, mz0 - 0.3), 0.04, 0.04, 6))
    # bidone blu, cassette di bottiglie e pila di casse davanti al magazzino
    m.add('gomma', '#2f64b0', *prisma(X1 + 0.35, -0.2, 0, 0.85, 0.26, 0.26, 10))
    m.add('gomma', '#2a5aa0', *prisma(X1 + 0.35, -0.2, 0.85, 0.9, 0.28, 0.28, 10))
    m.add('legno', '#8a6a44', *caja(X1 + 0.9, 0, -0.5, X1 + 1.5, 0.35, -0.1))
    m.add('legno', '#7a5a38', *caja(X1 + 0.95, 0.35, -0.46, X1 + 1.45, 0.65, -0.12))
    m.add('liscio', '#b02a2a', *caja(X1 + 1.5, 0, -0.45, X1 + 1.85, 0.3, -0.15))
    m.add('liscio', '#2f5fa8', *caja(X1 + 1.5, 0.3, -0.43, X1 + 1.85, 0.6, -0.17))
    return m


# --------------------------------------------------------------------------- fontana a muro (piccola, non a pozzo)
def fontana_tettoia():
    """Fontanella bassa in muratura intonacata grigia con tettuccio a due falde in cemento, vasca davanti, cippo chiaro con la testa rossa (foto 06):
    1,9 m di larghezza (tetto), colmo 1,85 m. Fronte (vasca) verso +z Python. Centro base."""
    m = Mod('fontana_tettoia')
    g1, g2, g3 = '#a8a49a', '#9a968c', '#b4b0a4'
    m.add('cemento', '#8f8b80', *caja(-0.95, 0, -0.5, 0.95, 0.08, 0.85))                      # platea
    m.add('cemento', g1, *caja(-0.62, 0.08, -0.38, 0.62, 1.4, 0.2))                            # corpo intonacato
    m.add('cemento', g2, *caja(-0.66, 0.08, -0.4, -0.62, 0.9, 0.22))                           # spalle in rilievo
    m.add('cemento', g2, *caja(0.62, 0.08, -0.4, 0.66, 0.9, 0.22))
    m.add('liscio', '#3a3834', *caja(-0.3, 0.7, 0.19, 0.3, 1.22, 0.21))                       # nicchia scura
    m.add('metallo', '#8a7a58', *asta((0, 1.0, 0.2), (0, 1.0, 0.36), 0.03))                    # bocca
    m.add('metallo', '#8a7a58', *asta((0, 1.0, 0.36), (0, 0.84, 0.36), 0.028))
    m.add('cemento', g3, *caja(-0.5, 0.08, 0.2, 0.5, 0.46, 0.62))                               # vasca bassa
    m.add('acqua', '#4f7f8f', *caja(-0.4, 0.44, 0.28, 0.4, 0.5, 0.54))
    for a, b, c, d in ((-0.56, 0.18, 0.56, 0.28), (-0.56, 0.54, 0.56, 0.66), (-0.56, 0.28, -0.4, 0.54), (0.4, 0.28, 0.56, 0.54)):
        m.add('cemento', g3, *caja(a, 0.46, b, c, 0.56, d))                                      # bordo a cornice: l'acqua resta in vista
    # tettuccio a due falde in cemento (colmo lungo x), fascia sottile
    m.add('cemento', g3, *tetto(-0.95, -0.55, 0.95, 0.5, 1.4, 1.85, 'x'))
    m.add('cemento', '#8c887c', *caja(-0.97, 1.36, -0.57, 0.97, 1.42, 0.52))
    for x in (-0.55, 0.0, 0.55):
        m.add('crosta', '#7a766c', *caja(x - 0.04, 0.5, 0.2, x + 0.04, 1.35, 0.22))           # colature sul fronte
    # cippo chiaro con la testa rossa, 1,2 m davanti a destra
    m.add('cemento', '#d8d4c8', *caja(0.78, 0, 1.08, 1.02, 0.9, 1.32))
    m.add('cemento', '#c8c4b8', *caja(0.74, 0.9, 1.04, 1.06, 0.96, 1.36))
    m.add('liscio', '#b03a2a', *esfera(0.9, 1.04, 1.2, 0.14, 0.1, 0.14, 8, 5))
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


# --------------------------------------------------------------------------- steccati a croce di Sant'Andrea
def steccato_campata(m, x0, x1, quota=lambda x: 0.0, legno='#7a5a38', tr='#86694a'):
    """Una campata tra due pali: pali 0,12 x 0,12 alti 1,05 (interrati 0,15), due traverse, due diagonali incrociate."""
    ya, yb = quota(x0), quota(x1)
    for x, y in ((x0, ya), (x1, yb)):
        m.add('legno', legno, *caja(x - 0.06, y - 0.15, -0.06, x + 0.06, y + 1.05, 0.06))
    for dy in (0.9, 0.4):
        m.add('legno', tr, *asta((x0, ya + dy, 0.0), (x1, yb + dy, 0.0), 0.035))
    m.add('legno', tr, *asta((x0, ya + 0.4, 0.07), (x1, yb + 0.9, 0.07), 0.03))
    m.add('legno', tr, *asta((x0, ya + 0.9, 0.07), (x1, yb + 0.4, 0.07), 0.03))


def steccato_croce():
    """Modulo di steccato a croce lungo il piazzale e il prato: 2,5 m su x, pali ai due estremi (x = -1,25 e +1,25: due moduli affiancati a 2,5 m
    condividono il palo), pivot al centro della base, simmetrico (nessun fronte)."""
    m = Mod('steccato_croce')
    steccato_campata(m, -1.25, 1.25)
    return m


# --------------------------------------------------------------------------- scalinata con steccati
def scalinata_steccato():
    """7 gradini larghi 2,4 m (alzata 1,2/7 = 0,171 m, pedata 0,34) che finiscono su un pianerottolo pieno e pavimentato 2,8 x 1,4 m a quota 1,2 (coincide con la scarpata
    di +1,2 m aggiunta al terreno), steccati a croce di Sant'Andrea sui due lati e attorno al pianerottolo.
    Salita verso -z Python (= +z Unity). Pivot: centro del primo gradino."""
    m = Mod('scalinata_steccato')
    N, PED, W = 7, 0.34, 2.4
    ALZ = 1.2 / N
    for i in range(N):
        z1, z0 = PED / 2 - i * PED, PED / 2 - (i + 1) * PED
        m.add('selciato', '#b2ada0', *caja(-W / 2, 0, z0, W / 2, (i + 1) * ALZ, z1))
        for s in (-1, 1):
            m.add('pietra', '#8a857a', *caja(min(s * W / 2, s * (W / 2 + 0.2)), 0, z0, max(s * W / 2, s * (W / 2 + 0.2)), (i + 1) * ALZ + 0.04, z1))
    zt = PED / 2 - N * PED
    top = N * ALZ
    m.add('selciato', '#aaa598', *caja(-W / 2, 0, zt - 1.4, W / 2, top, zt))                       # pianerottolo
    for s in (-1, 1):
        m.add('pietra', '#8a857a', *caja(min(s * W / 2, s * (W / 2 + 0.2)), 0, zt - 1.4, max(s * W / 2, s * (W / 2 + 0.2)), top + 0.04, zt))
    m.add('pietra', '#8a857a', *caja(-W / 2 - 0.2, 0, zt - 1.6, W / 2 + 0.2, top + 0.04, zt - 1.4))   # cordolo in testa al pianerottolo

    def quota(z):
        return min(max((PED / 2 - z) * ALZ / PED, 0.0), top)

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
FOGLIA = '#2a4a2c'   # UNA sola tinta (verde bottiglia scuro): la variazione la da' la texture 'aghi', non 5 materiali diversi


def ciuffo(m, cx, cy, cz, R, droop, rise, punte, rng, tinta, tilt=0.0, corte=(0.35, 0.5)):
    """Ciuffo di aghi: stella a ombrello a due facce (sopra e sotto), 4*punte triangoli. Punte alternate lunghe/corte per un profilo sfrangiato."""
    ring = []
    for i in range(2 * punte):
        a = 2 * math.pi * i / (2 * punte) + rng.uniform(-0.12, 0.12)
        if i % 2 == 0:
            r, y = R * rng.uniform(0.85, 1.1), -droop * rng.uniform(0.9, 1.2)
        else:
            r, y = R * rng.uniform(*corte), -droop * 0.35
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
    anelli = [(0.0, r0, 0, 0), (0.34 * H, r0 * 0.78, rng.uniform(-0.12, 0.12), rng.uniform(-0.12, 0.12)),
              (0.68 * H, r0 * 0.58, rng.uniform(-0.15, 0.15), rng.uniform(-0.15, 0.15)), (H - 0.2, 0.05, 0, 0)]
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


FUSTO = '#6b5f52'   # grigio-bruno (la corteccia vera e' grigia, non rossa)


def pino_laricio(nome, H, seed, base=0.45, bordo=False):
    """Fusto dritto (H m, diametro ~0,4 m) e chioma dal palco `base`*H a H. Interni: base 0,45 (chiome alte, fusti nudi sotto). Bordo: base 0,2, palchi ogni ~1,4 m
    e ciuffi bassi molto larghi (R fino a 2,3 m): fanno il muro scuro e continuo verso il piazzale e verso la strada."""
    rng = random.Random(seed)
    m = Mod(nome)
    fusto(m, H, 0.2 * (H / 22.0), FUSTO, rng)
    y0 = base * H
    cima = H - 0.9
    kR = 1.45 if bordo else 1.12
    livelli = max(6, int(round((cima - y0) / 1.4)))
    for k in range(livelli):
        y = y0 + (cima - y0) * k / (livelli - 1) * 0.94 + rng.uniform(-0.5, 0.5)     # palchi sfalsati
        f = 1.0 - k / livelli                       # 1 in basso, ~0.15 in cima
        n = 4 if (bordo and f > 0.55) else 3
        a0 = rng.uniform(0, 6.28)
        L, R = (0.55 + 0.45 * f) * kR, (1.25 + 0.25 * f) * kR        # raggio quasi costante: chioma colonnare, non un cono
        ciuffo(m, 0, y + 0.5, 0, R * 0.85, 0.6, 0.5, 5, rng, FOGLIA, corte=(0.7, 0.9))     # ciuffo centrale: copre il fusto
        for i in range(n):
            if rng.random() < 0.2:                  # qualche vuoto fra i ciuffi
                continue
            a = a0 + i * 2 * math.pi / n + rng.uniform(-0.3, 0.3)
            ciuffo(m, L * math.cos(a), y + 0.25, L * math.sin(a), R * rng.uniform(0.7, 1.3) * 0.9, 0.9 * (0.6 + 0.4 * f), 0.5, 4, rng, FOGLIA, tilt=0.12, corte=(0.7, 0.9))
    ciuffo(m, 0, cima - 0.2, 0, 1.1, 0.5, 0.4, 5, rng, FOGLIA, corte=(0.7, 0.9))        # cima arrotondata, niente spillo
    return m


def pino_lod(nome, base, kR):
    """< 90 triangoli: fusto a 6 lati e due prismi quasi cilindrici a 6 lati (chioma colonnare); chioma da `base`*H (H = 20)."""
    m = Mod(nome)
    H = 20.0
    y0 = base * H
    m.add('corteccia', FUSTO, *prisma(0, 0, 0, H - 1.0, 0.2, 0.05, 6))
    sp = H - y0
    for i, (a, b, r, t) in enumerate([(0.0, 0.6, 2.0 * kR, 1.9 * kR), (0.45, 1.0, 1.7 * kR, 0.9 * kR)]):
        m.add('aghi', FOGLIA, *prisma(0, 0, y0 + a * sp, y0 + b * sp, r, t, 6, i * 0.5))
    return m


def pino_laricio_lod():
    """LOD dei pini interni (chioma da 0,45 H)."""
    return pino_lod('pino_laricio_lod', 0.45, 1.0)


def pino_laricio_bordo_lod():
    """LOD dei pini di bordo (chioma da 0,2 H, coni larghi): da usare oltre 30 m per non perdere il muro scuro verso il piazzale."""
    return pino_lod('pino_laricio_bordo_lod', 0.2, 1.3)


# --------------------------------------------------------------------------- latifoglia spoglia (rovere/faggio senza foglie tra i pini, foto 03/04)
def latifoglia_spoglia(nome, H, seed):
    """Albero spoglio: tronco chiaro che si sdoppia in rami e ramoscelli (tubi a 5-4 lati), chioma raggio ~3 m."""
    rng = random.Random(seed)
    m = Mod(nome)
    col = '#74695e'

    def ramo(p, d, lung, r, liv):
        q = tuple(p[i] + d[i] * lung for i in range(3))
        m.add('corteccia', col, *tubo(p, q, r, r * 0.62, 5 if liv < 2 else 4))
        if liv >= 3:
            return
        for k in range(3 if liv == 0 else 2):
            a = rng.uniform(0, 6.28)
            incl = rng.uniform(0.45, 0.85)
            dd = (math.sin(incl) * math.cos(a) + d[0] * 0.6, math.cos(incl) * 0.8 + d[1] * 0.5, math.sin(incl) * math.sin(a) + d[2] * 0.6)
            ln = math.sqrt(sum(c * c for c in dd))
            dd = tuple(c / ln for c in dd)
            ramo(q, dd, lung * rng.uniform(0.62, 0.78), r * 0.62, liv + 1)

    q = (rng.uniform(-0.3, 0.3), 0.45 * H, rng.uniform(-0.3, 0.3))
    m.add('corteccia', col, *tubo((0.0, 0.0, 0.0), q, 0.2, 0.12, 6))
    for k in range(5):
        a = k * 2 * math.pi / 5 + rng.uniform(-0.3, 0.3)
        d = (math.sin(0.5) * math.cos(a), math.cos(0.5), math.sin(0.5) * math.sin(a))
        ramo(q, d, 0.34 * H, 0.1, 1)
    return m


# --------------------------------------------------------------------------- uscita
def main():
    pini = [pino_laricio('pino_laricio_0', 18.0, 101), pino_laricio('pino_laricio_1', 20.0, 202), pino_laricio('pino_laricio_2', 22.0, 303),
            pino_laricio('pino_laricio_bordo_0', 18.5, 404, base=0.2, bordo=True), pino_laricio('pino_laricio_bordo_1', 21.0, 505, base=0.2, bordo=True)]
    mods = [chiosco_bar(), fontana_tettoia(), tettoia_legno(), scalinata_steccato(), steccato_croce()] + pini
    mods += [pino_laricio_lod(), pino_laricio_bordo_lod(), latifoglia_spoglia('latifoglia_spoglia_0', 15.0, 11), latifoglia_spoglia('latifoglia_spoglia_1', 17.0, 22)]
    USCITA.mkdir(parents=True, exist_ok=True)
    mie = {m.nome for m in mods}
    for n in list(mie) + RITIRATI:    # solo i propri file: gli altri modelli di obj_v5/nuova non si toccano
        for ext in ('.obj', '.mtl'):
            (USCITA / (n + ext)).unlink(missing_ok=True)
    if UNITY.exists():
        for n in RITIRATI:
            for ext in ('.obj', '.mtl', '.obj.meta', '.mtl.meta'):
                (UNITY / (n + ext)).unlink(missing_ok=True)
    for n, tetto in (('chiosco_bar', 24), ('fontana_tettoia', 12)):
        prima, dopo = bn.riduci_tinte(n, tetto, proteggi=('#8a3f38', '#6c8ab0', '#d8cfb4'))     # scritta BAR e targa GELATI tengono il colore
        print('{:22s} tinte {} -> {}'.format(n, prima, dopo))
    for m in mods:
        if m.nome in UNITY_DIRETTI:
            bn.scrivi_specchiato(m.nome, USCITA)
        else:
            c5.scrivi(m.nome, USCITA, ROT)
    tex = USCITA / 'texture'
    tex.mkdir(exist_ok=True)
    usate = set()
    for n in mie:
        usate |= {r.split('/')[-1] for r in (USCITA / (n + '.mtl')).read_text().split() if r.startswith('texture/')}
    for t in sorted(usate):
        if t == 'muffa.png':
            bn.texture_muffa(tex / t)
        else:
            shutil.copy(RADICE / 'obj_v3' / 'texture' / t, tex / t)
    for m in mods:
        tri = sum(len(t) for _, _, t in tutte_le_parti(m.nome))
        # dimensioni in metri nel sistema Unity (x_unity = x_python, z_unity = -z_python; il chiosco e' gia' in Unity), dal modello non ruotato
        pts = [p for _, v, _ in tutte_le_parti(m.nome) for p in v]
        xs, ys, zs = zip(*pts)
        z0, z1 = (min(zs), max(zs)) if m.nome in UNITY_DIRETTI else (-max(zs), -min(zs))
        print('{:22s} {:5d} tri   {:5.1f} x {:5.1f} x {:5.1f} m (x,y,z)   x [{:.1f}, {:.1f}]  z_unity [{:.1f}, {:.1f}]'.format(
            m.nome, tri, max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs), min(xs), max(xs), z0, z1))
    if UNITY.parent.exists():   # i .meta li crea l'editor
        UNITY.mkdir(exist_ok=True)
        (UNITY / 'texture').mkdir(exist_ok=True)
        for n in mie:
            for ext in ('.obj', '.mtl'):
                shutil.copy(USCITA / (n + ext), UNITY / (n + ext))
        for t in usate:
            shutil.copy(tex / t, UNITY / 'texture' / t)
    print('texture:', ', '.join(sorted(usate)))


if __name__ == '__main__':
    main()
