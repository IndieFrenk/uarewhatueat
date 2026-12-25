#!/usr/bin/env python3
"""v5: i mezzi del protagonista (scooter a scocca portante, motocarro a tre ruote 50) e il posto di blocco. Modelli originali, senza marchi.

Uso: python3 mezzi_nuova.py  ->  design/modelli-3d/obj_v5/mezzi/ e copia in Assets/Resources/Models/v5/mezzi (con i .meta, Read/Write attivo).

Coordinate come in Unity: +z avanti, y in su. Attenzione: x Unity = -x Python, quindi il lato SINISTRO del conducente e' +x Python.
Le parti mobili (sterzo, ruote, tergicristallo, lancetta) sono modelli a parte con il perno nell'origine: le posizioni dei perni
stanno in PERNI e devono coincidere con quelle di Assets/src/Game/Mezzi.cs.
"""
import math
import random
import re
import shutil
import uuid
from pathlib import Path

import canolo_v5 as c5
import edifici_v5 as ed5
import arredo_nuova as arredo
from geo import REG, Mod, caja, cross, sub, tubo, conta_tri

AQUI = Path(__file__).resolve().parent
RADICE = AQUI.parent
USCITA = RADICE / 'obj_v5' / 'mezzi'
V5 = RADICE.parent.parent / 'Assets' / 'Resources' / 'Models' / 'v5'
UNITY = V5 / 'mezzi'
TEX = RADICE / 'obj_v4' / 'texture'

ed5.FONT.update({'Z': '11111 00001 00010 00100 01000 10000 11111', 'G': '01110 10001 10000 10111 10001 10001 01110'})

RUGGINE, RUGGINE2, FONDO, FANGO = '#7b4526', '#56331f', '#a9a394', '#6b5a43'
NERO, GOMMA, CROMO, CROMO_S = '#222325', '#1d1d1f', '#b9bcbd', '#7d8082'
AZZURRO, AZZURRO2 = '#8fb3ad', '#739790'     # scooter: verde acqua pastello
CREMA, CARTA = '#d8cfae', '#e9e4d2'
APE, APE2 = '#c9b27c', '#a98f5e'             # motocarro: senape chiaro scolorito
LEGNO, LEGNO2, TELO = '#8a6a45', '#705436', '#5d6b52'
rng = random.Random(1987)

# perni delle parti mobili (stessi numeri in Mezzi.cs)
PERNI = dict(vespina_sterzo=(0.0, 0.62, 0.50), apecar_sterzo=(0.0, 0.62, 0.98))


# --------------------------------------------------------------------------- primitive (tutte chiuse: orientate dal volume)
def volume(v, t):
    s = 0.0
    for a, b, c in t:
        s += sum(x * y for x, y in zip(v[a], cross(v[b], v[c])))
    return s / 6


def solido(m, mat, tinta, v, t, e=0):
    if volume(v, t) < 0:
        t = [(a, c, b) for a, b, c in t]
    m.add(mat, tinta, v, t, e=e)
    return v, t


def scat(m, mat, tinta, x0, y0, z0, x1, y1, z1, e=0):
    v, t = caja(x0, y0, z0, x1, y1, z1)
    return solido(m, mat, tinta, v, t, e)


def barra(m, mat, tinta, a, b, r, n=6, r1=None):
    return solido(m, mat, tinta, *tubo(a, b, r, r if r1 is None else r1, n))


def curva(m, mat, tinta, punti, r, n=6):
    for a, b in zip(punti, punti[1:]):
        barra(m, mat, tinta, a, b, r, n)


def loft(m, mat, tinta, sezioni, e=0):
    """Sezioni con lo stesso numero di punti, chiuse agli estremi con un ventaglio sul baricentro."""
    n = len(sezioni[0])
    v = [p for s in sezioni for p in s]
    t = []
    for k in range(len(sezioni) - 1):
        for i in range(n):
            j = (i + 1) % n
            a0, b0, a1, b1 = k * n + i, k * n + j, (k + 1) * n + i, (k + 1) * n + j
            t += [(a0, b0, b1), (a0, b1, a1)]
    for k, verso in ((0, -1), (len(sezioni) - 1, 1)):
        c = tuple(sum(p[i] for p in sezioni[k]) / n for i in range(3))
        ci = len(v)
        v.append(c)
        for i in range(n):
            j = (i + 1) % n
            t.append((ci, k * n + i, k * n + j) if verso > 0 else (ci, k * n + j, k * n + i))
    return solido(m, mat, tinta, v, t, e)


def lastra(m, mat, tinta, griglia, off, e=0):
    """Guscio spesso: griglia di punti (righe x colonne) estrusa del vettore off."""
    R, C = len(griglia), len(griglia[0])
    v = [p for r in griglia for p in r]
    v += [(p[0] + off[0], p[1] + off[1], p[2] + off[2]) for p in v[:]]
    N = R * C
    t = []
    for i in range(R - 1):
        for j in range(C - 1):
            a, b, c, d = i * C + j, i * C + j + 1, (i + 1) * C + j + 1, (i + 1) * C + j
            t += [(a, b, c), (a, c, d), (N + a, N + c, N + b), (N + a, N + d, N + c)]
    bordo = [j for j in range(C)] + [i * C + C - 1 for i in range(1, R)] + [(R - 1) * C + j for j in range(C - 2, -1, -1)] + [i * C for i in range(R - 2, 0, -1)]
    for a, b in zip(bordo, bordo[1:] + bordo[:1]):
        t += [(b, a, N + a), (b, N + a, N + b)]
    return solido(m, mat, tinta, v, t, e)


def rivoluzione(m, mat, tinta, profilo, c, n=16, asse='x', chiuso=False, e=0):
    """Solido di rotazione. profilo = [(quota lungo l'asse, raggio)]; chiuso = profilo ad anello (gomme)."""
    k = len(profilo)
    v = []
    for i in range(n):
        g = 2 * math.pi * i / n
        cg, sg = math.cos(g), math.sin(g)
        for h, r in profilo:
            if asse == 'x':
                v.append((c[0] + h, c[1] + r * cg, c[2] + r * sg))
            elif asse == 'y':
                v.append((c[0] + r * sg, c[1] + h, c[2] + r * cg))
            else:
                v.append((c[0] + r * cg, c[1] + r * sg, c[2] + h))
    t = []
    for i in range(n):
        j = (i + 1) % n
        for a in range(k if chiuso else k - 1):
            b = (a + 1) % k
            for tri in ((i * k + a, j * k + a, j * k + b), (i * k + a, j * k + b, i * k + b)):
                p = [v[q] for q in tri]
                if sum(x * x for x in cross(sub(p[1], p[0]), sub(p[2], p[0]))) > 1e-14:
                    t.append(tri)
    return solido(m, mat, tinta, v, t, e)


def toppe(m, mat, tinta, parte, n, r, su=None):
    """Scrostature e fango: macchie piatte irregolari appoggiate (1,5 mm) sui triangoli di una parte."""
    v, t = parte
    aree, tri = [], []
    for a, b, c in t:
        nr = cross(sub(v[b], v[a]), sub(v[c], v[a]))
        ln = math.sqrt(sum(x * x for x in nr))
        if ln < 2 * r * r or (su and not su(tuple((v[a][i] + v[b][i] + v[c][i]) / 3 for i in range(3)), tuple(x / ln for x in nr))):
            continue
        aree.append(ln)
        tri.append((v[a], v[b], v[c], tuple(x / ln for x in nr)))
    if not tri:
        return
    for _ in range(n):
        a, b, c, nr = rng.choices(tri, aree)[0]
        u, w = rng.random() * .6 + .2, rng.random() * .6 + .2
        if u + w > 1:
            u, w = 1 - u, 1 - w
        p = tuple(a[i] + (b[i] - a[i]) * u * .9 + (c[i] - a[i]) * w * .9 + nr[i] * .0016 for i in range(3))
        ex = sub(b, a)
        le = math.sqrt(sum(x * x for x in ex))
        ex = tuple(x / le for x in ex)
        ey = cross(nr, ex)
        pts = [p]
        for k in range(6):
            g = math.pi * 2 * k / 6
            rr = r * rng.uniform(.35, 1.25)
            pts.append(tuple(p[i] + ex[i] * math.cos(g) * rr + ey[i] * math.sin(g) * rr for i in range(3)))
        m.add(mat, tinta, pts, [(0, 1 + k, 1 + (k + 1) % 6) for k in range(6)])


def usura(m, parte, n, r=.022):
    toppe(m, 'metallo', FONDO, parte, n // 2, r * 1.2)
    toppe(m, 'crosta', RUGGINE, parte, n, r)
    toppe(m, 'crosta', RUGGINE2, parte, n // 2, r * .6)


def disco(m, mat, tinta, c, r, sp, asse='z', n=14, e=0):
    return rivoluzione(m, mat, tinta, [(-sp / 2, 0), (-sp / 2, r), (sp / 2, r), (sp / 2, 0)], c, n, asse, e=e)


def ruota(nome, r, larg, n=20):
    """Ruota staccata con perno nell'origine, asse x: gomma bombata, cerchio in lamiera, mozzo e bulloni sui due lati."""
    m = Mod(nome)
    w = larg / 2
    g = rivoluzione(m, 'gomma', GOMMA, [(-w * .7, r * .62), (-w, r * .76), (-w * .92, r * .91), (-w * .55, r), (w * .55, r), (w * .92, r * .91), (w, r * .76), (w * .7, r * .62)], (0, 0, 0), n, chiuso=True)
    for k in range(n):   # tasselli del battistrada
        g_ = 2 * math.pi * (k + .5) / n
        p = lambda rr, h: (h, rr * math.cos(g_), rr * math.sin(g_))
        barra(m, 'gomma', NERO, p(r * 1.004, -w * .45), p(r * 1.004, w * .45), r * .035, 4)
    rivoluzione(m, 'metallo', CROMO_S, [(-w * .6, 0), (-w * .6, r * .3), (-w * .45, r * .42), (-w * .75, r * .6), (-w * .5, r * .66), (w * .5, r * .66), (w * .75, r * .6), (w * .45, r * .42), (w * .6, r * .3), (w * .6, 0)], (0, 0, 0), n)
    for s in (-1, 1):
        disco(m, 'metallo', CROMO, (s * w * .72, 0, 0), r * .17, w * .3, 'x', 10)
        for k in range(5):
            g_ = 2 * math.pi * k / 5
            disco(m, 'metallo', NERO, (s * w * .66, r * .28 * math.cos(g_), r * .28 * math.sin(g_)), r * .04, w * .16, 'x', 6)
    return m


def quadrante(m, c, r, verso):
    """Strumento tondo rivolto lungo -z (verso il conducente se verso=-1), con ghiera e tacche. La lancetta e' un modello a parte."""
    x, y, z = c
    disco(m, 'metallo', CROMO, (x, y, z), r * 1.14, .018)
    disco(m, 'liscio', CARTA, (x, y, z + verso * .0105), r, .004)
    for k in range(11):
        g = math.radians(-120 + 24 * k)
        for_r = .78 if k % 2 == 0 else .86
        barra(m, 'liscio', NERO, (x + math.sin(g) * r * for_r, y + math.cos(g) * r * for_r, z + verso * .0135),
              (x + math.sin(g) * r * .95, y + math.cos(g) * r * .95, z + verso * .0135), r * .025, 3)
    scat(m, 'liscio', NERO, x - r * .28, y - r * .42, min(z, z + verso * .0145), x + r * .28, y - r * .28, max(z, z + verso * .0145))


def lancetta():
    """Perno nell'origine, punta in alto, nel piano xy (spessa 2 mm)."""
    m = Mod('lancetta')
    loft(m, 'liscio', '#a8261f', [[(-.0035, -.008, z), (.0035, -.008, z), (.0006, .033, z), (-.0006, .033, z)] for z in (-.001, .001)])
    disco(m, 'metallo', NERO, (0, 0, -.002), .006, .004, 'z', 8)
    return m


def ellisse(cx, cy, cz, rx, ry, n=14, p=1.0, asse='z'):
    """Sezione a super-ellisse (p<1 = squadrata)."""
    out = []
    for i in range(n):
        g = 2 * math.pi * i / n
        a, b = math.cos(g), math.sin(g)
        a, b = math.copysign(abs(a) ** p, a) * rx, math.copysign(abs(b) ** p, b) * ry
        out.append((cx + a, cy + b, cz) if asse == 'z' else (cx + a, cy, cz + b))
    return out


# --------------------------------------------------------------------------- scooter
def vespina_corpo():
    m = Mod('vespina_corpo')
    # scocca posteriore: un solo guscio panciuto che porta sella, motore e portapacchi
    st = [(-.86, .50, .045, .05), (-.80, .50, .125, .115), (-.66, .48, .20, .18), (-.50, .46, .225, .21), (-.34, .46, .215, .215), (-.18, .46, .175, .205), (-.06, .43, .12, .17), (.02, .36, .08, .08)]
    scocca = loft(m, 'intonaco', AZZURRO, [ellisse(0, y, z, rx, ry, 18, .8) for z, y, rx, ry in st])
    usura(m, scocca, 26, .02)
    toppe(m, 'terra', FANGO, scocca, 40, .02, lambda c, n: c[1] < .34)
    # fiancate: cofani bombati con feritoie, ognuno con la sua maniglia
    for s in (-1, 1):
        cof = loft(m, 'intonaco', AZZURRO, [ellisse(s * x, .45, z, rx, ry, 14, .85) for z, x, rx, ry in ((-.76, .14, .02, .04), (-.64, .19, .06, .125), (-.48, .215, .075, .155), (-.32, .19, .055, .13), (-.22, .15, .02, .06))])
        usura(m, cof, 10, .016)
        if s < 0:
            for k in range(5):
                scat(m, 'liscio', NERO, -.2935, .40 + k * .026, -.55, -.2855, .411 + k * .026, -.40)
        barra(m, 'metallo', CROMO, (s * .292, .53, -.52), (s * .292, .53, -.40), .006, 5)
        curva(m, 'metallo', CROMO, [(s * .12, .56, -.82), (s * .23, .59, -.62), (s * .235, .60, -.42), (s * .18, .63, -.22)], .0065, 5)   # profilo cromato
    # tunnel centrale e pedana con listelli di gomma
    ped = scat(m, 'intonaco', AZZURRO2, -.17, .235, -.10, .17, .272, .34)
    usura(m, ped, 8, .016)
    loft(m, 'intonaco', AZZURRO, [ellisse(0, y, z, rx, ry, 12, .7) for z, y, rx, ry in ((-.10, .36, .075, .10), (.06, .31, .06, .055), (.24, .30, .055, .045), (.36, .33, .06, .06))])
    for s in (-1, 1):
        for x in (.075, .105, .135):
            barra(m, 'gomma', GOMMA, (s * x, .274, -.07), (s * x, .274, .31), .0065, 4)
        curva(m, 'metallo', CROMO_S, [(s * .175, .26, -.12), (s * .175, .26, .34), (s * .2, .4, .41)], .009, 5)
    # scudo: guscio curvo dalla pedana fin sotto il manubrio
    def scudo(y, z, w, curva_):
        return [(w * math.sin(a), y, z - curva_ * (1 - math.cos(a)) * 3) for a in [math.radians(-62 + 124 * k / 12) for k in range(13)]]
    gr = [scudo(.235, .34, .20, .03), scudo(.33, .40, .235, .045), scudo(.47, .435, .275, .058), scudo(.63, .445, .28, .06), scudo(.77, .43, .235, .052), scudo(.855, .415, .15, .035), scudo(.89, .41, .085, .02)]
    sc = lastra(m, 'intonaco', AZZURRO, gr, (0, 0, .022))
    usura(m, sc, 30, .017)
    toppe(m, 'terra', FANGO, sc, 26, .015, lambda c, n: c[1] < .4)
    for r in (gr[0], gr[-1]):
        curva(m, 'gomma', GOMMA, [(p[0], p[1], p[2] + .011) for p in r], .008, 4)
    for col in (0, 12):
        curva(m, 'gomma', GOMMA, [(r[col][0], r[col][1], r[col][2] + .011) for r in gr], .0095, 4)
    scat(m, 'intonaco', AZZURRO2, -.09, .50, .345, .09, .68, .36)          # cassettino
    disco(m, 'metallo', CROMO, (0, .65, .343), .011, .008)
    curva(m, 'metallo', CROMO_S, [(.0, .70, .34), (.0, .72, .30), (.0, .755, .31)], .007, 5)   # gancio per la borsa
    disco(m, 'metallo', CROMO_S, (0, .66, .46), .045, .022, 'z', 12)     # clacson
    # sterzo: cannotto fisso nello scudo
    barra(m, 'intonaco', AZZURRO2, (0, .60, .485), (0, .86, .43), .04, 10, .033)
    # sella lunga a due posti
    sella = loft(m, 'pelle', '#3a2a22', [ellisse(0, y, z, rx, ry, 14, .75) for z, y, rx, ry in ((-.56, .72, .06, .018), (-.48, .725, .125, .038), (-.33, .72, .125, .038), (-.20, .72, .10, .034), (-.08, .715, .068, .03), (-.02, .71, .03, .015))])
    toppe(m, 'tessuto', '#6b5443', sella, 8, .02, lambda c, n: n[1] > .7)
    curva(m, 'gomma', CREMA, [(.11, .70, -.50), (.125, .695, -.33), (.075, .69, -.08), (0, .69, -.02), (-.075, .69, -.08), (-.125, .695, -.33), (-.11, .70, -.50), (0, .70, -.565), (.11, .70, -.50)], .006, 4)   # cordoncino
    loft(m, 'intonaco', AZZURRO2, [ellisse(0, y, z, rx, .03, 10, .7) for z, y, rx in ((-.52, .675, .1), (-.2, .672, .09), (-.03, .665, .03))])
    # portapacchi cromato con la tavoletta d'appoggio
    for s in (-1, 1):
        curva(m, 'metallo', CROMO, [(s * .09, .63, -.55), (s * .11, .745, -.62), (s * .16, .745, -.64), (s * .16, .745, -.98), (s * .09, .745, -1.0)], .009, 6)
        barra(m, 'metallo', CROMO_S, (s * .16, .745, -.82), (s * .09, .58, -.78), .008, 5)
    for z in (-.66, -.77, -.88, -.99):
        barra(m, 'metallo', CROMO, (-.16 if z > -.99 else -.09, .745, z), (.16 if z > -.99 else .09, .745, z), .008, 6)
    # fanale posteriore, targa senza numeri, marmitta
    scat(m, 'metallo', CROMO_S, -.055, .52, -.885, .055, .60, -.845)
    scat(m, 'vetro', '#9a2620', -.042, .53, -.898, .042, .59, -.884)
    scat(m, 'liscio', CARTA, -.085, .37, -.88, .085, .47, -.866)
    scat(m, 'metallo', NERO, -.02, .45, -.868, .02, .53, -.84)
    mar = rivoluzione(m, 'metallo', '#4a4744', [(-.22, 0), (-.22, .035), (-.19, .055), (.10, .055), (.15, .03), (.15, 0)], (-.17, .25, -.52), 12, 'z')
    toppe(m, 'crosta', RUGGINE, mar, 30, .018)
    barra(m, 'metallo', '#3a3836', (-.17, .26, -.73), (-.17, .24, -.84), .018, 8)
    curva(m, 'metallo', '#3a3836', [(-.17, .26, -.37), (-.12, .28, -.22), (-.05, .30, -.15)], .016, 6)
    # motore e braccio posteriore (visibili da sotto e dal lato sinistro)
    disco(m, 'metallo', CROMO_S, (.06, .22, -.45), .085, .12, 'x', 16)
    for k in range(6):
        scat(m, 'metallo', '#55585a', -.04, .24 + k * .016, -.40, .09, .248 + k * .016, -.30)
    barra(m, 'metallo', CROMO_S, (.085, .2, -.6), (.07, .26, -.4), .022, 8)
    barra(m, 'metallo', CROMO_S, (.055, .2, -.6), (.14, .2, -.6), .017, 8)
    barra(m, 'metallo', NERO, (.06, .26, -.62), (.06, .42, -.56), .028, 8)     # ammortizzatore
    # cavalletto abbassato a due gambe
    barra(m, 'metallo', NERO, (-.11, .235, -.08), (.11, .235, -.08), .014, 6)
    for s in (-1, 1):
        barra(m, 'metallo', NERO, (s * .09, .235, -.08), (s * .17, .012, -.16), .012, 6)
        scat(m, 'gomma', GOMMA, s * .17 - .03, 0, -.19, s * .17 + .03, .016, -.13)
    barra(m, 'metallo', CROMO_S, (.12, .28, .02), (.19, .2, .03), .007, 5)     # pedale del freno / avviamento
    scat(m, 'gomma', GOMMA, .17, .185, .0, .215, .205, .06)
    return m


def vespina_sterzo():
    """Perno sul cannotto (PERNI): forcella, parafango, manubrio con faro, strumento, leve e specchietto."""
    px, py, pz = PERNI['vespina_sterzo']
    m = Mod('vespina_sterzo')
    P = lambda x, y, z: (x - px, y - py, z - pz)
    # parafango anteriore sopra la ruota (ruota a y .2, z .62)
    gr = []
    for k in range(11):
        a = math.radians(-55 + 135 * k / 10)
        cz, cy, sz, cs_ = .62, .2, math.sin(a), math.cos(a)
        gr.append([P(x, cy + cs_ * (.235 + dr), cz + sz * (.235 + dr)) for x, dr in ((-.078, -.028), (-.058, .012), (-.02, .032), (.02, .032), (.058, .012), (.078, -.028))])
    pf = lastra(m, 'intonaco', AZZURRO, gr, (0, .008, 0))
    usura(m, pf, 10, .013)
    barra(m, 'metallo', CROMO, P(0, .455, .60), P(0, .448, .70), .008, 6)      # fregio
    # forcella a braccio oscillante sul lato destro
    barra(m, 'intonaco', AZZURRO2, P(-.072, .44, .555), P(-.072, .24, .57), .024, 10)
    barra(m, 'metallo', CROMO_S, P(-.072, .24, .57), P(-.066, .2, .62), .02, 8)
    barra(m, 'metallo', CROMO_S, P(-.085, .2, .62), P(.052, .2, .62), .012, 8)
    barra(m, 'metallo', CROMO, P(-.072, .26, .60), P(-.072, .40, .60), .018, 8)
    barra(m, 'intonaco', AZZURRO2, P(0, .42, .555), P(0, .9, .425), .026, 10)
    barra(m, 'intonaco', AZZURRO2, P(-.072, .43, .555), P(0, .46, .545), .024, 8)
    # testa del manubrio: scocca che porta faro e strumento
    loft(m, 'intonaco', AZZURRO, [ellisse(0, y - py, z - pz, rx, ry, 16, .8) for z, y, rx, ry in ((.335, .965, .09, .045), (.38, .97, .14, .065), (.45, .965, .115, .072), (.50, .955, .085, .075))])
    rivoluzione(m, 'metallo', CROMO, [(0, 0), (0, .082), (.03, .086), (.048, .076), (.048, .068), (.015, .064), (.015, 0)], P(0, .955, .49), 20, 'z')
    disco(m, 'vetro', '#e6dfb8', P(0, .955, .522), .066, .012, 'z', 20, e=1)
    disco(m, 'vetro', '#f3eedb', P(0, .955, .531), .022, .006, 'z', 10, e=1)
    quadrante(m, P(0, 1.045, .40), .048, -1)
    barra(m, 'intonaco', AZZURRO2, P(0, 1.0, .41), P(0, 1.02, .405), .035, 10)
    for s in (-1, 1):
        barra(m, 'metallo', CROMO, P(s * .11, .97, .39), P(s * .29, .975, .37), .0135, 10)
        barra(m, 'gomma', GOMMA, P(s * .28, .975, .371), P(s * .385, .977, .36), .022, 12)
        for k in range(5):
            x = .29 + k * .018
            barra(m, 'gomma', NERO, P(s * x, .976, .37), P(s * (x + .006), .976, .37), .0245, 10)
        disco(m, 'metallo', CROMO, P(s * .39, .977, .359), .024, .012, 'x', 10)
        scat(m, 'metallo', CROMO_S, *P(s * .275 - .018, .958, .372), *P(s * .275 + .018, .995, .412))
        curva(m, 'metallo', CROMO, [P(s * .275, .98, .41), P(s * .29, .975, .445), P(s * .37, .965, .435), P(s * .40, .962, .42)], .006, 6)   # leve
        curva(m, 'gomma', NERO, [P(s * .265, .97, .41), P(s * .16, .93, .47), P(s * .05, .87, .475)], .005, 5)                             # cavi
    barra(m, 'metallo', CROMO_S, P(.27, .995, .375), P(.30, 1.10, .36), .006, 6)   # specchietto a sinistra
    rivoluzione(m, 'metallo', CROMO, [(-.012, 0), (-.012, .03), (.004, .048), (.012, .048), (.012, 0)], P(.305, 1.14, .36), 16, 'z')
    disco(m, 'vetro', '#9fb0b8', P(.305, 1.14, .346), .043, .004, 'z', 16)
    return m


# --------------------------------------------------------------------------- motocarro 50
def apecar_corpo():
    m = Mod('apecar_corpo')
    # telaio a due longheroni, assale e balestre
    for s in (-1, 1):
        scat(m, 'metallo', NERO, s * .30 - .025, .27, -1.15, s * .30 + .025, .34, .45)
        for k, (l, y) in enumerate(((.55, .235), (.42, .215), (.28, .195))):
            scat(m, 'metallo', '#343230', s * .40 - .02, y, -.78 - l / 2, s * .40 + .02, y + .018, -.78 + l / 2)
    barra(m, 'metallo', '#3b3936', (-.52, .2, -.78), (.52, .2, -.78), .032, 10)
    disco(m, 'metallo', '#3b3936', (0, .21, -.78), .085, .16, 'x', 14)
    loft(m, 'metallo', '#4a4744', [ellisse(0, .25, z, .11, .09, 10, .6) for z in (-.62, -.38)])      # motore sotto il cassone
    for k in range(7):
        scat(m, 'metallo', '#5a5d5f', -.09, .165 + k * .02, -.36, .09, .173 + k * .02, -.24)
    curva(m, 'metallo', '#3a3836', [(-.08, .2, -.62), (-.2, .19, -.95), (-.32, .2, -1.2)], .028, 8)
    # CABINA: pavimento, fiancate basse con portiere, montanti, tetto, muso
    pav = scat(m, 'metallo', '#4c4a44', -.50, .33, .16, .50, .36, 1.12)
    toppe(m, 'terra', FANGO, pav, 30, .03, lambda c, n: n[1] > .9)
    for k in range(6):
        scat(m, 'gomma', GOMMA, -.3, .361, .55 + k * .07, .3, .367, .575 + k * .07)
    for s in (-1, 1):
        fianco = lastra(m, 'intonaco', APE, [[(s * .50, .33, z) for z in (.16, .4, .7, .95, 1.12)], [(s * .515, .62, z) for z in (.16, .4, .7, .95, 1.14)], [(s * .50, .90, z) for z in (.16, .4, .7, .95, 1.10)]], (-s * .022, 0, 0))
        usura(m, fianco, 26, .022)
        toppe(m, 'terra', FANGO, fianco, 40, .022, lambda c, n: c[1] < .46)
        for zz in (.27, .93):                                                # fughe della portiera
            barra(m, 'liscio', '#5c4f35', (s * .5175, .37, zz), (s * .517, .87, zz), .004, 4)
        barra(m, 'liscio', '#5c4f35', (s * .517, .37, .27), (s * .517, .37, .93), .004, 4)
        scat(m, 'metallo', CROMO_S, s * .522 - .006, .74, .34, s * .522 + .006, .765, .44)   # maniglia
        curva(m, 'gomma', GOMMA, [(s * .495, .905, .17), (s * .495, .905, 1.10)], .012, 6)
        barra(m, 'intonaco', APE, (s * .485, .89, .185), (s * .46, 1.56, .22), .028, 8)        # montante posteriore
        barra(m, 'intonaco', APE, (s * .485, .89, 1.10), (s * .445, 1.54, .96), .026, 8)       # montante del parabrezza
        curva(m, 'gomma', GOMMA, [(s * .462, .94, 1.072), (s * .428, 1.48, .956)], .009, 5)
    # schienale della cabina con lunotto
    dietro = scat(m, 'intonaco', APE, -.50, .33, .14, .50, 1.02, .175)
    usura(m, dietro, 14)
    for x0, x1 in ((-.49, -.28), (.28, .49)):
        scat(m, 'intonaco', APE, x0, 1.02, .15, x1, 1.50, .175)
    scat(m, 'intonaco', APE, -.49, 1.36, .15, .49, 1.50, .175)
    curva(m, 'gomma', GOMMA, [(-.28, 1.02, .175), (.28, 1.02, .175), (.28, 1.36, .175), (-.28, 1.36, .175), (-.28, 1.02, .175)], .012, 6)
    for x in (-.09, .09):
        barra(m, 'metallo', CROMO_S, (x, 1.02, .16), (x, 1.36, .16), .006, 5)
    tetto = loft(m, 'intonaco', APE, [ellisse(0, y, z, rx, ry, 16, .45) for z, y, rx, ry in ((.13, 1.535, .46, .028), (.22, 1.55, .49, .045), (.60, 1.565, .495, .055), (.92, 1.55, .48, .048), (1.02, 1.525, .45, .025))])
    usura(m, tetto, 20, .024)
    for s in (-1, 1):
        barra(m, 'metallo', CROMO_S, (s * .47, 1.575, .22), (s * .47, 1.575, .9), .008, 5)
    # muso: lamiera bombata sotto il parabrezza, faro, frecce, targa senza numeri
    def muso(y, z, w):
        return [(x * w, y, z - x * x * .11) for x in (-1, -.8, -.55, -.28, 0, .28, .55, .8, 1)]
    gr = [muso(.34, 1.14, .30), muso(.44, 1.22, .40), muso(.62, 1.25, .49), muso(.80, 1.235, .50), muso(.90, 1.19, .50), muso(.945, 1.11, .49)]
    mu = lastra(m, 'intonaco', APE, gr, (0, 0, -.022))
    usura(m, mu, 30, .022)
    toppe(m, 'terra', FANGO, mu, 34, .02, lambda c, n: c[1] < .5)
    rivoluzione(m, 'metallo', CROMO, [(0, 0), (0, .095), (.035, .10), (.055, .088), (.055, .08), (.02, .075), (.02, 0)], (0, .70, 1.23), 22, 'z')
    disco(m, 'vetro', '#e6dfb8', (0, .70, 1.272), .078, .012, 'z', 22, e=1)
    for s in (-1, 1):
        disco(m, 'metallo', CROMO_S, (s * .36, .74, 1.195), .042, .03, 'z', 12)
        disco(m, 'vetro', '#c9821f', (s * .36, .74, 1.214), .032, .014, 'z', 12)
        for k in range(3):
            scat(m, 'liscio', '#4a3f2a', s * .2 - .09, .50 + k * .035, 1.235, s * .2 + .09, .512 + k * .035, 1.245)
    scat(m, 'liscio', CARTA, -.09, .37, 1.205, .09, .45, 1.225)
    curva(m, 'gomma', GOMMA, [(p[0], p[1], p[2] + .004) for p in gr[-1]], .012, 6)
    curva(m, 'metallo', CROMO_S, [(-.42, .40, 1.17), (-.3, .39, 1.27), (.3, .39, 1.27), (.42, .40, 1.17)], .016, 8)   # paraurti
    # parabrezza: solo la cornice (si guarda fuori), con guarnizione
    curva(m, 'gomma', GOMMA, [(-.47, .945, 1.085), (.47, .945, 1.085)], .013, 6)
    curva(m, 'gomma', GOMMA, [(-.44, 1.505, .965), (.44, 1.505, .965)], .016, 6)
    scat(m, 'intonaco', APE, -.47, 1.50, .93, .47, 1.535, .975)
    disco(m, 'metallo', NERO, (.14, .952, 1.08), .018, .03, 'y', 8)          # perno del tergicristallo
    # cruscotto con strumento, chiavi, leve, santino, rosario di legno
    crus = scat(m, 'intonaco', APE2, -.47, .865, 1.03, .47, .935, 1.10)
    toppe(m, 'crosta', RUGGINE, crus, 8, .012)
    scat(m, 'gomma', NERO, -.48, .935, 1.04, .48, .95, 1.09)
    quadrante(m, (0, .975, 1.04), .048, -1)
    for x, t in ((.16, '#9a2620'), (.21, '#c9821f'), (-.16, NERO)):
        disco(m, 'vetro', t, (x, .90, 1.026), .012, .012, 'z', 8)
    barra(m, 'metallo', CROMO, (-.24, .90, 1.03), (-.24, .885, 1.0), .006, 6)
    scat(m, 'metallo', CROMO_S, -.262, .852, .995, -.218, .888, 1.0)
    scat(m, 'legno', '#5a3d24', -.385, .952, 1.045, -.285, 1.085, 1.058)       # santino: cornice, cielo, figura generica con aureola
    scat(m, 'stampa_a', '#b9c4c9', -.374, .963, 1.041, -.296, 1.074, 1.045)
    disco(m, 'liscio', '#d6ad45', (-.335, 1.047, 1.040), .019, .002, 'z', 12)
    disco(m, 'liscio', '#c99b77', (-.335, 1.042, 1.0385), .010, .002, 'z', 8)
    loft(m, 'liscio', '#6d3a36', [[(-.358, .968, z), (-.312, .968, z), (-.324, 1.03, z), (-.346, 1.03, z)] for z in (1.037, 1.040)])
    curva(m, 'legno', '#4a2f1c', [(.02, 1.48, .93), (-.01, 1.41, .93), (.0, 1.375, .93), (.035, 1.40, .93), (.02, 1.48, .93)], .006, 5)
    # specchietto interno e quello sulla portiera sinistra
    barra(m, 'metallo', NERO, (0, 1.50, .95), (0, 1.45, .90), .006, 6)
    scat(m, 'metallo', NERO, -.085, 1.405, .885, .085, 1.455, .90)
    scat(m, 'vetro', '#9fb0b8', -.077, 1.412, .880, .077, 1.448, .885)
    curva(m, 'metallo', NERO, [(.50, .91, 1.02), (.60, 1.0, 1.04), (.60, 1.09, 1.04)], .009, 6)
    scat(m, 'metallo', NERO, .555, 1.07, 1.035, .655, 1.19, 1.065)
    scat(m, 'vetro', '#9fb0b8', .563, 1.078, 1.028, .647, 1.182, 1.035)
    # sedile a panchetta con cuciture
    scat(m, 'metallo', NERO, -.40, .36, .19, .40, .55, .46)
    sed = loft(m, 'pelle', '#4a342a', [ellisse(0, .59, z, .42, ry, 14, .4) for z, ry in ((.19, .035), (.26, .055), (.48, .05), (.53, .025))])
    loft(m, 'pelle', '#4a342a', [ellisse(0, .85, z, .40, .22, 14, .4) for z in (.18, .235)])
    for x in (-.14, .14):
        barra(m, 'liscio', '#2c1f18', (x, .66, .236), (x, 1.05, .236), .004, 4)
    toppe(m, 'tessuto', '#73594a', sed, 8, .035, lambda c, n: n[1] > .8)
    # CASSONE: pianale a doghe, sponde in legno su montanti di ferro, telone arrotolato dietro la cabina
    scat(m, 'metallo', '#4c4a44', -.62, .47, -1.27, .62, .50, .11)
    for k in range(8):
        x0 = -.60 + k * .15
        doga = scat(m, 'legno', LEGNO if k % 3 else LEGNO2, x0 + .004, .50, -1.25, x0 + .146, .53 + rng.uniform(-.003, .002), .09)
        toppe(m, 'terra', FANGO, doga, 3, .025, lambda c, n: n[1] > .9)
    for s in (-1, 1):
        for y0 in (.545, .70):
            asse = scat(m, 'legno', LEGNO, s * .615 - .018, y0, -1.25, s * .615 + .018, y0 + .13, .09)
            toppe(m, 'legno', LEGNO2, asse, 8, .02, lambda c, n: abs(n[0]) > .9)
        for z in (-1.24, -.57, .08):
            scat(m, 'metallo', '#55524c', s * .640 - .008, .48, z - .025, s * .640 + .008, .86, z + .025)
        for z in (-1.0, -.3):
            disco(m, 'metallo', CROMO_S, (s * .636, .53, z), .016, .012, 'x', 8)
        para = []                                                              # parafanghi posteriori
        for k in range(9):
            a = math.radians(-80 + 160 * k / 8)
            para.append([(x, .2 + math.cos(a) * .255, -.78 + math.sin(a) * .255) for x in (s * .47, s * .635)])
        pf = lastra(m, 'intonaco', APE, para, (0, .012, 0))
        usura(m, pf, 6, .018)
        scat(m, 'gomma', GOMMA, s * .555 - .07, .1, -1.075, s * .555 + .07, .36, -1.062)   # paraspruzzi
    for y0 in (.545, .70):
        dst = scat(m, 'legno', LEGNO, -.60, y0, -1.275, .60, y0 + .13, -1.24)
        toppe(m, 'legno', LEGNO2, dst, 8, .02)
        scat(m, 'legno', LEGNO, -.60, y0, .075, .60, y0 + .13, .11)
    for x in (-.45, .45):
        scat(m, 'metallo', CROMO_S, x - .05, .66, -1.29, x + .05, .69, -1.275)
        disco(m, 'vetro', '#9a2620', (x * 1.15, .40, -1.285), .04, .02, 'z', 12)
        scat(m, 'metallo', NERO, x * 1.15 - .05, .35, -1.275, x * 1.15 + .05, .47, -1.255)
    scat(m, 'liscio', CARTA, -.1, .36, -1.285, .1, .45, -1.27)
    telo = loft(m, 'tessuto', TELO, [[(x, .905 + math.cos(g) * r, .06 + math.sin(g) * r) for g in [2 * math.pi * i / 12 for i in range(12)]]
                                     for x, r in ((-.60, .035), (-.56, .062), (-.3, .055), (-.02, .068), (.3, .055), (.56, .064), (.60, .035))])
    for x in (-.38, .1, .42):
        rivoluzione(m, 'tessuto', '#a58d62', [(-.015, .066), (.015, .066), (.015, .073), (-.015, .073)], (x, .905, .06), 12, 'x', chiuso=True)
    toppe(m, 'terra', FANGO, telo, 12, .025)
    for s in (-1, 1):
        barra(m, 'metallo', '#55524c', (s * .58, .83, .09), (s * .58, .87, .06), .012, 6)
    return m


def apecar_sterzo():
    """Forcella, parafango anteriore e manubrio dentro la cabina; ruota a parte."""
    px, py, pz = PERNI['apecar_sterzo']
    m = Mod('apecar_sterzo')
    P = lambda x, y, z: (x - px, y - py + (.06 if y > .8 else 0), z - pz)   # manubrio alto: si vede da seduti
    gr = []
    for k in range(9):
        a = math.radians(-70 + 140 * k / 8)
        gr.append([P(x, .2 + math.cos(a) * (.245 + d), 1.05 + math.sin(a) * (.245 + d)) for x, d in ((-.085, -.025), (-.05, .012), (0, .022), (.05, .012), (.085, -.025))])
    pf = lastra(m, 'intonaco', APE2, gr, (0, .009, 0))
    usura(m, pf, 8, .016)
    for s in (-1, 1):
        barra(m, 'metallo', NERO, P(s * .085, .2, 1.05), P(s * .07, .46, 1.0), .018, 8)
    barra(m, 'metallo', NERO, P(-.09, .46, 1.0), P(.09, .46, 1.0), .022, 8)
    barra(m, 'metallo', NERO, P(-.095, .2, 1.05), P(.095, .2, 1.05), .012, 8)
    barra(m, 'metallo', '#3b3936', P(0, .46, 1.0), P(0, .82, .90), .024, 10)
    loft(m, 'intonaco', APE2, [ellisse(0, .895 - py, z - pz, .075, .035, 12, .6) for z in (.855, .935)])
    for s in (-1, 1):
        curva(m, 'metallo', CROMO, [P(s * .05, .84, .89), P(s * .17, .865, .86), P(s * .25, .87, .83)], .012, 8)
        barra(m, 'gomma', GOMMA, P(s * .24, .87, .835), P(s * .345, .872, .815), .021, 12)
        for k in range(5):
            x = .25 + k * .017
            barra(m, 'gomma', NERO, P(s * x, .871, .832 - k * .003), P(s * (x + .006), .871, .831 - k * .003), .0235, 10)
        scat(m, 'metallo', CROMO_S, *P(s * .23 - .016, .852, .83), *P(s * .23 + .016, .89, .868))
        curva(m, 'metallo', CROMO, [P(s * .23, .872, .87), P(s * .25, .865, .895), P(s * .33, .855, .875)], .0055, 6)
        curva(m, 'gomma', NERO, [P(s * .21, .86, .875), P(s * .1, .80, .945), P(s * .03, .70, .95)], .005, 5)
    return m


def apecar_tergi():
    """Perno nell'origine: braccio e spazzola del tergicristallo, a riposo disteso verso -x."""
    m = Mod('apecar_tergi')
    disco(m, 'metallo', NERO, (0, 0, 0), .012, .02, 'z', 8)
    barra(m, 'metallo', NERO, (0, 0, 0), (-.27, .05, -.012), .0045, 6)
    barra(m, 'gomma', GOMMA, (-.16, .035, -.016), (-.40, .042, -.016), .0065, 6)
    return m


# --------------------------------------------------------------------------- polizia e posto di blocco
def auto_polizia():
    """Utilitaria anni 90 generica (come auto_uno) in livrea azzurra e bianca, scritta POLIZIA, barra sul tetto."""
    hb = .775
    st = [(-1.85, .96, .30, .58, .95), (-1.5, 1.0, .27, .58, .93), (-0.6, 1.0, .23, .6, .88), (0.7, 1.0, .23, .6, .86), (1.45, 1.0, .26, .6, .78), (1.85, .96, .32, .56, .64)]
    cab = [(0.78, .82, .9, .72, .64), (0.2, .84, 1.4, .72, .62), (-1.2, .88, 1.42, .72, .62), (-1.7, .91, 1.02, .7, .6)]
    m = arredo._auto('auto_polizia', hb, '#2d5c8c', st, cab, (-1.25, 0.2), (1.12, -1.1), 3.69, ('#c9c6b4', 0.5, 0.6, 0.12, 0.58))
    for s in (-1, 1):
        scat(m, 'metallo', CARTA, s * hb - .002, .44, -1.65, s * hb + .009, .72, 1.45)       # fascia bianca
        t = Mod(f'pol_{s}')
        ed5.scritta(t, 'POLIZIA', 0, 0, 0, .15, '#1c3454', spessore=.012)
        m.ins(t, s * (hb + .01), .51, -.25, rot=90 * s)
    scat(m, 'metallo', CARTA, -.70, 1.455, -1.1, .70, 1.475, .05)
    scat(m, 'metallo', NERO, -.48, 1.475, -.62, .48, 1.51, -.42)
    for s in (-1, 1):
        rivoluzione(m, 'vetro', '#2f62c9', [(0, 0), (0, .085), (.06, .078), (.10, .05), (.115, 0)], (s * .34, 1.505, -.52), 14, 'y', e=1)
        disco(m, 'metallo', CROMO, (s * .34, 1.515, -.52), .092, .02, 'y', 14)
    disco(m, 'metallo', CROMO_S, (0, 1.55, -.52), .07, .07, 'y', 12)
    scat(m, 'metallo', CARTA, -.3, .755, 1.0, .3, .765, 1.5)
    return m


def cono():
    m = Mod('cono')
    scat(m, 'gomma', '#8c3a1e', -.17, 0, -.17, .17, .035, .17)
    for y0, y1, t in ((.035, .2, '#c9541f'), (.2, .29, CARTA), (.29, .42, '#c9541f'), (.42, .49, CARTA), (.49, .62, '#c9541f')):
        r = lambda y: .125 - (y - .035) * .17
        rivoluzione(m, 'liscio', t, [(y0, 0), (y0, r(y0)), (y1, r(y1)), (y1, 0)], (0, 0, 0), 14, 'y')
    return m


def chiodi():
    """Cavalletto chiodato: due aste a pantografo con punte, 2,4 m."""
    m = Mod('chiodi')
    for z in (-.14, .14):
        scat(m, 'metallo', '#4c4f50', -1.2, .02, z - .022, 1.2, .05, z + .022)
    for k in range(8):
        x = -1.2 + k * .3
        barra(m, 'metallo', '#6b6e70', (x, .03, -.14), (x + .3, .03, .14), .012, 5)
        barra(m, 'metallo', '#6b6e70', (x, .03, .14), (x + .3, .03, -.14), .012, 5)
    for k in range(25):
        x = -1.18 + k * .098
        for z in (-.14, .14):
            barra(m, 'metallo', CROMO, (x, .05, z), (x, .14, z), .012, 4, .001)
    toppe(m, 'crosta', RUGGINE, ([(-1.2, .051, -.162), (1.2, .051, -.162), (1.2, .051, -.118), (-1.2, .051, -.118)], [(0, 2, 1), (0, 3, 2)]), 14, .012)
    return m


def garitta():
    """Garitta di legno 1,4 x 1,4 x 2,4 aperta davanti (+z), con stufa a legna e tubo."""
    m = Mod('garitta')
    scat(m, 'legno', LEGNO2, -.72, 0, -.72, .72, .08, .72)
    for k in range(10):
        x0 = -.70 + k * .14
        scat(m, 'legno', '#5f6b4e' if k % 4 else '#55603f', x0 + .004, .08, -.70, x0 + .136, 2.12, -.66)
        for s in (-1, 1):
            if s < 0 or not 2 <= k <= 6:
                scat(m, 'legno', '#5f6b4e' if k % 3 else '#55603f', s * .70 - .02, .08, x0 + .004, s * .70 + .02, 2.12, x0 + .136)
    scat(m, 'legno', '#5f6b4e', .68, .08, -.42, .72, 1.0, .28)             # sotto il finestrino
    scat(m, 'legno', '#5f6b4e', .68, 1.72, -.42, .72, 2.12, .28)
    for x in (-.69, .69):
        scat(m, 'legno', LEGNO2, x - .04, .08, .66, x + .04, 2.14, .72)
    scat(m, 'legno', LEGNO2, -.72, 2.02, .66, .72, 2.14, .72)
    tetto = lastra(m, 'metallo', '#585a58', [[(-.84, 2.14, -.84), (.84, 2.14, -.84)], [(-.84, 2.38, 0), (.84, 2.38, 0)], [(-.84, 2.14, .84), (.84, 2.14, .84)]], (0, .03, 0))
    toppe(m, 'crosta', RUGGINE, tetto, 24, .05, lambda c, n: n[1] > .5)
    st = rivoluzione(m, 'metallo', '#2e2b29', [(0, 0), (0, .17), (.03, .2), (.45, .2), (.5, .17), (.5, 0)], (-.38, .2, -.38), 16, 'y')
    toppe(m, 'crosta', RUGGINE, st, 20, .025)
    for a in (-1, 1):
        for b in (-1, 1):
            barra(m, 'metallo', NERO, (-.38 + a * .12, .08, -.38 + b * .12), (-.38 + a * .1, .21, -.38 + b * .1), .018, 6)
    scat(m, 'metallo', NERO, -.46, .33, -.19, -.30, .50, -.175)
    scat(m, 'vetro', '#e0701d', -.435, .355, -.176, -.325, .43, -.17, e=1)
    curva(m, 'metallo', '#3a3634', [(-.38, .7, -.38), (-.38, 1.9, -.38), (-.38, 2.6, -.38)], .055, 10)
    disco(m, 'metallo', '#3a3634', (-.38, 2.63, -.38), .1, .03, 'y', 12)
    scat(m, 'legno', LEGNO, .2, .08, -.62, .62, .48, -.38)                   # panca
    scat(m, 'tessuto', '#32405c', .26, .48, -.6, .56, .53, -.42)
    return m


def cartello_zona():
    m = Mod('cartello_zona')
    for s in (-1, 1):
        barra(m, 'metallo', CROMO_S, (s * .62, 0, -.03), (s * .62, 1.95, -.03), .028, 8)
    lam = scat(m, 'metallo', CARTA, -.85, 1.08, -.02, .85, 2.02, .005)
    for x0, y0, x1, y1 in ((-.85, 1.08, .85, 1.12), (-.85, 1.98, .85, 2.02), (-.85, 1.12, -.81, 1.98), (.81, 1.12, .85, 1.98)):
        scat(m, 'liscio', '#a8261f', x0, y0, .005, x1, y1, .012)
    ed5.scritta(m, 'ZONA SANITARIA', 0, 1.75, .005, .128, NERO, spessore=.008)
    ed5.scritta(m, 'DIVIETO DI', 0, 1.47, .005, .17, '#a8261f', spessore=.008)
    ed5.scritta(m, 'TRANSITO', 0, 1.21, .005, .17, '#a8261f', spessore=.008)
    toppe(m, 'crosta', RUGGINE, lam, 8, .02, lambda c, n: abs(c[0]) > .7)
    return m


def faro_treppiede():
    m = Mod('faro_treppiede')
    for k in range(3):
        g = 2 * math.pi * k / 3
        barra(m, 'metallo', '#3d4042', (math.sin(g) * .42, 0, math.cos(g) * .42), (0, .75, 0), .018, 7)
        barra(m, 'metallo', '#3d4042', (math.sin(g) * .22, .36, math.cos(g) * .22), (0, .42, 0), .009, 5)
    barra(m, 'metallo', CROMO_S, (0, .7, 0), (0, 2.1, 0), .022, 8)
    rivoluzione(m, 'metallo', '#b9901f', [(-.14, 0), (-.14, .07), (-.02, .17), (.06, .19), (.06, .165), (.02, .155), (.02, 0)], (0, 2.22, .02), 18, 'z')
    disco(m, 'vetro', '#fff4cf', (0, 2.22, .05), .155, .012, 'z', 18, e=1)
    barra(m, 'metallo', '#3d4042', (-.21, 2.22, 0), (.21, 2.22, 0), .012, 6)
    for s in (-1, 1):
        barra(m, 'metallo', '#3d4042', (s * .21, 2.22, 0), (s * .18, 2.08, 0), .012, 6)
    barra(m, 'metallo', '#3d4042', (-.19, 2.08, 0), (.19, 2.08, 0), .012, 6)
    curva(m, 'gomma', NERO, [(.0, 2.12, -.12), (.06, 1.2, -.04), (.02, .7, -.05), (.3, .02, -.3), (.8, .02, -.45)], .008, 5)
    return m


def nastro():
    """Due paletti a 3 m e nastro a strisce (cadente al centro)."""
    m = Mod('nastro')
    for x in (-1.5, 1.5):
        barra(m, 'legno', LEGNO2, (x, 0, 0), (x, 1.05, 0), .035, 7)
    for k in range(20):
        x0, x1 = -1.5 + k * .15, -1.35 + k * .15
        y = lambda x: .98 - .09 * (1 - (x / 1.5) ** 2)
        lastra(m, 'liscio', '#a8261f' if k % 2 else CARTA, [[(x0, y(x0), 0), (x1, y(x1), 0)], [(x0, y(x0) + .075, 0), (x1, y(x1) + .075, 0)]], (0, 0, .004))
    return m


def megafono():
    m = Mod('megafono')
    barra(m, 'legno', '#5a4330', (0, 0, 0), (0, 3.2, 0), .065, 9, .05)
    for s in (-1, 1):
        rivoluzione(m, 'metallo', '#8c9088', [(0, 0), (0, .045), (.18, .07), (.34, .19), (.355, .185), (.21, .055), (.04, .03), (.04, 0)], (0, 3.02 + s * .03, s * .06) if s > 0 else (0, 2.9, -.06), 16, 'z') if s > 0 else \
            rivoluzione(m, 'metallo', '#8c9088', [(0, 0), (0, .045), (-.18, .07), (-.34, .19), (-.355, .185), (-.21, .055), (-.04, .03), (-.04, 0)], (0, 2.9, -.06), 16, 'z')
    scat(m, 'metallo', '#4d5048', -.11, 2.45, .05, .11, 2.72, .14)
    curva(m, 'gomma', NERO, [(0, 2.45, .1), (.08, 1.6, .08), (.06, .3, .07), (.4, .02, .2)], .009, 5)
    return m


def manifesto():
    """Foglio 50 x 70 incollato, fronte +z, centro nell'origine."""
    m = Mod('manifesto')
    foglio = scat(m, 'cartone', CARTA, -.25, -.35, -.004, .25, .35, .002)
    ed5.scritta(m, 'AVVISO', 0, .23, .002, .075, '#8f1f1a', spessore=.002)
    scat(m, 'liscio', NERO, -.2, .195, .002, .2, .204, .004)
    for k in range(13):
        w = rng.uniform(.14, .2)
        y = .15 - k * .032
        x = -.2
        while x < w:
            l = rng.uniform(.025, .07)
            scat(m, 'liscio', '#4a4640', x, y, .002, min(x + l, w), y + .011, .0035)
            x += l + .012
    disco(m, 'liscio', '#6d3a70', (.13, -.28, .003), .04, .002, 'z', 12)          # timbro
    loft(m, 'cartone', '#c9c2ac', [[(.25, .35, z), (.18, .35, z + .02), (.25, .28, z + .012)] for z in (.002, .004)])   # angolo staccato
    toppe(m, 'terra', '#b6a883', foglio, 6, .02, lambda c, n: n[2] > .9)
    return m


def cassa_consegna():
    m = Mod('cassa_consegna')
    scat(m, 'legno', LEGNO2, -.23, 0, -.16, .23, .025, .16)
    for y in (.05, .12, .19):
        for z in (-.16, .145):
            scat(m, 'legno', LEGNO, -.23, y, z, .23, y + .05, z + .015)
        for x in (-.23, .215):
            scat(m, 'legno', LEGNO, x, y, -.145, x + .015, y + .05, .145)
    for x in (-.225, .205):
        for z in (-.15, .13):
            scat(m, 'legno', LEGNO2, x, 0, z, x + .02, .25, z + .02)
    loft(m, 'tessuto', '#8a3a34', [ellisse(0, y, 0, rx, rz, 10, .5, 'y') for y, rx, rz in ((.03, .2, .13), (.09, .18, .12), (.12, .09, .07))])
    return m


def berretto():
    """Berretto con visiera per gli agenti: origine alla base, sopra i capelli, visiera verso +z."""
    m = Mod('berretto')
    loft(m, 'tessuto', '#232f4a', [ellisse(0, y, 0, r, r * .98, 16, 1, 'y') for y, r in ((-.015, .148), (.025, .152), (.055, .172), (.08, .165), (.09, .11))])
    rivoluzione(m, 'pelle', NERO, [(-.012, .150), (.02, .154), (.02, .160), (-.012, .156)], (0, 0, 0), 16, 'y', chiuso=True)
    gr = [[(math.sin(a) * r, -.012 - (r - .15) * .35, math.cos(a) * r) for a in [math.radians(-55 + 11 * k) for k in range(11)]] for r in (.15, .185, .215)]
    lastra(m, 'pelle', NERO, gr, (0, .008, 0))
    disco(m, 'metallo', '#c2a24a', (0, .045, .166), .019, .008, 'z', 10)
    return m


# --------------------------------------------------------------------------- uscita
def transenna_blocco():
    m = arredo.transenna()
    m.nome = 'transenna'
    return m


MODELLI = [vespina_corpo, vespina_sterzo, lambda: ruota('vespina_ruota', .2, .095), apecar_corpo, apecar_sterzo, lambda: ruota('apecar_ruota', .2, .12),
           apecar_tergi, lancetta, auto_polizia, transenna_blocco, cono, chiodi, garitta, cartello_zona, faro_treppiede, nastro, megafono, manifesto, cassa_consegna, berretto]


def meta(destinazione, modello):
    """Copia un .meta esistente dando un guid nuovo (se c'e' gia' si tiene: i riferimenti restano)."""
    if destinazione.exists():
        return
    t = Path(modello).read_text(encoding='utf-8')
    t = re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, t)
    destinazione.write_text(t.replace('isReadable: 0', 'isReadable: 1'), encoding='utf-8')


def main():
    USCITA.mkdir(parents=True, exist_ok=True)
    nomi = []
    for fn in MODELLI:
        m = fn()
        c5.scrivi(m.nome, USCITA, (0.0, 1.0, 0.0, 0.0, 0.0), dec=3)
        nomi.append(m.nome)
    usate = set()
    for n in nomi:
        usate |= {r.split('/')[-1] for r in (USCITA / (n + '.mtl')).read_text().split() if r.startswith('texture/')}
    (USCITA / 'texture').mkdir(exist_ok=True)
    (UNITY / 'texture').mkdir(parents=True, exist_ok=True)
    meta(V5 / 'mezzi.meta', V5 / 'nuova.meta')
    meta(UNITY / 'texture.meta', V5 / 'nuova.meta')
    for t in sorted(usate):
        shutil.copy(TEX / t, USCITA / 'texture' / t)
        shutil.copy(TEX / t, UNITY / 'texture' / t)
        meta(UNITY / 'texture' / (t + '.meta'), V5 / 'nuova' / 'texture' / 'metallo.png.meta')
    for n in nomi:
        for ext in ('.obj', '.mtl'):
            shutil.copy(USCITA / (n + ext), UNITY / (n + ext))
            meta(UNITY / (n + ext + '.meta'), V5 / 'nuova' / ('auto_uno' + ext + '.meta'))
    tri = {n: conta_tri(n) for n in nomi}
    for n in nomi:
        print(f'{n:18s} {tri[n]:6d} tri')
    g = lambda *a: sum(tri[x[0]] * x[1] for x in a)
    print('scooter', g(('vespina_corpo', 1), ('vespina_sterzo', 1), ('vespina_ruota', 2), ('lancetta', 1)))
    print('motocarro', g(('apecar_corpo', 1), ('apecar_sterzo', 1), ('apecar_ruota', 3), ('apecar_tergi', 1), ('lancetta', 1)))
    print('auto', tri['auto_polizia'])
    print('posto di blocco (auto compresa)', g(('auto_polizia', 1), ('transenna', 4), ('cono', 6), ('chiodi', 1), ('garitta', 1), ('cartello_zona', 1), ('faro_treppiede', 1), ('nastro', 2), ('megafono', 1)))


if __name__ == '__main__':
    main()
