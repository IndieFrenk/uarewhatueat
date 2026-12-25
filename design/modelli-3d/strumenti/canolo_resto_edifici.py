#!/usr/bin/env python3
"""Gli edifici di Canolo che canolo_nuova_edifici.py non copre (Resources/Models/v5/canolo): stessa sagoma OSM, posa e pivot di canolo_v5.py,
ma con il dettaglio delle case nuove. Va lanciato DOPO canolo_v5.py (che resta la fonte di edifici.json) e sovrascrive b<id>/serra_<id>.

Uso: uv run --python 3.13 --with pillow --with shapely canolo_resto_edifici.py [--solo <id> ...]
poi blender_rifinitura.py su obj_v5/canolo (--solo b... serra_...) e copia in Assets (copia_in_unity() con --copia)."""
import json
import math
import random
import shutil
import sys
import uuid

import canolo_nuova_edifici as ce
_civ = ce.sm_civico
import canolo_nuova_edifici_extra as ex   # finestre/porte sbarrate
ce.sm_civico = _civ
import canolo_v4 as cn
import canolo_v5 as c5
import verifica_paese as vp
from edifici_v5 import scritta
from geo import REG, Mod, _orienta, caja, conta_tri, cross, piano, sub, tubo
from shapely.geometry import Polygon
from shapely.ops import unary_union

ROOT = ce.RADICE.parent.parent / 'Assets' / 'Resources'
USCITA = ce.RADICE / 'obj_v5' / 'canolo'
UNITY = ROOT / 'Models' / 'v5' / 'canolo'
ce.PALETTE['metallo'].append('#8a2a24')   # cassetta postale

# tipo per id OSM (dedotto da sagoma e posizione: l'OSM ha solo building=yes/house, il bar e la chiesa)
TIPI = {947602180: 'scuola', 947602167: 'posta', 253167686: 'pensione', 1085383211: 'capannone', 253167679: 'capannone', 1085400575: 'capannone',
        1088806821: 'stalla', 615534373: 'stalla', 1086637700: 'serra', 1086638928: 'bar'}
ABBANDONATE = 0.14   # quota di case lasciate andare


class Dati:
    def __init__(self):
        osm = json.loads((ROOT / 'canolo_osm.json').read_text())
        self.osm = {e['id']: e for e in osm['edifici'] + osm['serre']}
        T = cn.Terreno()
        self.T = T
        self.strade = []   # tutte le strade del gioco (anche quelle del layout), un punto ogni 2 m, nel frame OSM
        for _, hw, _, l in vp.strade(vp.layout):
            if hw != 'track':
                self.strade += [c5.da_unity(*l.interpolate(k).coords[0]) for k in range(0, int(l.length) + 1, 2)]
        self.feat = []
        for i, e in enumerate(osm['edifici'] + osm['serre']):
            pts = ce.pulisci([tuple(p) for p in e['pts']])
            if ce.area_s(pts) < 0:
                pts.reverse()
            self.feat.append(dict(idx=i, osm=e['id'], pts=pts, tags=e.get('tag', {}), seed=e['id']))
        self.per_id = {f['osm']: f for f in self.feat}

    occupato = ce.Dati.occupato


def elenco_da_fare():
    """Pose di edifici.json che il gioco disegna davvero (ne' sostituite ne' coperte dal generatore nuovo), con la distanza dalle strade."""
    poses = json.loads((UNITY / 'edifici.json').read_text())
    lay = vp.layout
    coperti = {e['osm'] for e in vp.edifici} | set(lay['sostituiti'])
    vie = unary_union([l for _, hw, _, l in vp.strade(lay) if hw != 'track'])
    da = []
    for p in poses['edifici']:
        if p['id'] not in coperti:
            da.append(p)
    return poses, da, vie


class Civici:
    """Numeri unici in tutto il resto del paese, sopra quelli (1..89) delle case nuove."""

    def __init__(self):
        self.n, self.dati = 90, {}

    def per(self, oid):
        def f(g):
            if (oid, g) not in self.dati:
                self.dati[(oid, g)] = str(self.n)
                self.n += 1
            return self.dati[(oid, g)]
        return f


# --------------------------------------------------------------------------- aggiunte per tipo
def insegna(m, testo, q, y, h=0.26):
    """Cartello con lettere sopra la porta q = ingresso (x, -z, nx, -nz) di costruisci."""
    n = 'ni_' + testo.replace(' ', '_')
    if n not in REG:
        s = Mod(n)
        larg = len(testo) * 6 * h / 7 + 0.2
        s.add('liscio', '#e6e1d2', *caja(-larg / 2, -0.07, 0.0, larg / 2, h + 0.07, 0.04))
        scritta(s, testo, 0.0, 0.0, 0.05, h, '#2a2a30')
    m.ins(REG[n], q[0], y, -q[1], rot=math.degrees(math.atan2(q[2], -q[3])))


def cassetta(m, q):
    if 'ncassetta' not in REG:
        s = Mod('ncassetta')
        s.add('metallo', '#8a2a24', *caja(-0.22, 0.0, 0.0, 0.22, 0.55, 0.22))
        s.add('metallo', '#1c1c1e', *caja(-0.13, 0.4, 0.22, 0.13, 0.44, 0.235))
    nx, nz = q[2], -q[3]
    m.ins(REG['ncassetta'], q[0] - nz * 1.15, 0.85, -q[1] + nx * 1.15, rot=math.degrees(math.atan2(nx, nz)))


def erbacce(m, info, seed):
    r = random.Random(seed)
    poly = info['poly']
    for i in range(len(poly)):
        a, b = poly[i], poly[(i + 1) % len(poly)]
        L = math.hypot(b[0] - a[0], b[1] - a[1]) or 1
        n = ((b[1] - a[1]) / L, -(b[0] - a[0]) / L)   # normale uscente (poligono CCW)
        for _ in range(int(L / 1.6)):
            t, o = r.random(), r.uniform(0.15, 0.6)
            x, z = a[0] + (b[0] - a[0]) * t + n[0] * o, a[1] + (b[1] - a[1]) * t + n[1] * o
            for _j in range(3):
                m.add('erba', '#5a6a32', *tubo((x, -0.3, z), (x + r.uniform(-0.25, 0.25), r.uniform(0.25, 0.7), z + r.uniform(-0.25, 0.25)), 0.02, 0.002, 3))


# --------------------------------------------------------------------------- capannoni, stalle, serra (non sono case)
def lati(poly, strade):
    """(origine, direzione, normale uscente, lunghezza, verso strada) per ogni lato di un poligono CCW."""
    out = []
    for i in range(len(poly)):
        p, q = poly[i], poly[(i + 1) % len(poly)]
        L = math.hypot(p[0] - q[0], p[1] - q[1])
        if L < 0.3:
            continue
        u = ((p[0] - q[0]) / L, (p[1] - q[1]) / L)
        n = (-u[1], u[0])
        mid = (q[0] + u[0] * L / 2, q[1] + u[1] * L / 2)
        near = min(strade, key=lambda s: math.hypot(s[0] - mid[0], s[1] - mid[1]))
        d = math.hypot(near[0] - mid[0], near[1] - mid[1]) or 1
        out.append(dict(O=q, u=u, n=n, L=L, punt=(n[0] * (near[0] - mid[0]) + n[1] * (near[1] - mid[1])) / d * L))
    return out


def pt(r, s, o=0.0):
    return (r['O'][0] + r['u'][0] * s + r['n'][0] * o, r['O'][1] + r['u'][1] * s + r['n'][1] * o)


def metti(m, mdl, r, s, y):
    p = pt(r, s)
    m.ins(mdl, p[0], y, p[1], rot=math.degrees(math.atan2(r['n'][0], r['n'][1])))


def sm_portone(w, h, mat, tinta, det):
    n = 'npo_%d_%d_%s_%d' % (w * 10, h * 10, tinta.strip('#'), det)
    if n not in REG:
        s = Mod(n)
        s.add(mat, tinta, *caja(-w / 2, 0, 0.055, w / 2, h, 0.085))   # davanti allo zoccolo
        if det <= 1:
            k = -w / 2 + 0.15
            while k < w / 2 - 0.1:   # nervature / assi
                s.add(mat, ce.scuro(tinta, 0.75), *caja(k, 0.05, 0.085, k + 0.05, h - 0.05, 0.11))
                k += 0.3
        s.add('metallo', '#3a2c26', *caja(-0.03, 0, 0.11, 0.03, h, 0.125))
        s.add('metallo', '#3a2c26', *caja(-w / 2 - 0.2, h, 0.0, w / 2 + 0.2, h + 0.12, 0.16))   # guida
        for sx in (-1, 1):
            s.add('cemento', '#6f6e69', *caja(sx * (w / 2) - 0.09, -0.1, -0.03, sx * (w / 2) + 0.09, h, 0.12))
    return REG[n]


def sm_grata(w, h, rotta, det):
    n = 'ngr_%d_%d_%d_%d' % (w * 10, h * 10, rotta, det)
    if n not in REG:
        s = Mod(n)
        s.add('cemento', '#8d8a82', *caja(-w / 2 - 0.1, -0.1, 0.0, w / 2 + 0.1, h + 0.1, 0.05))
        s.add('vetro', '#14181b' if rotta else '#2a3238', *caja(-w / 2, 0, 0.05, w / 2, h, 0.065))
        if det <= 1:
            for i in range(1, int(w / 0.3)):
                x = -w / 2 + i * w / int(w / 0.3)
                s.add('metallo', '#3a2c26', *caja(x - 0.012, 0.0, 0.085, x + 0.012, h, 0.11))
            s.add('metallo', '#3a2c26', *caja(-w / 2, h / 2 - 0.012, 0.066, w / 2, h / 2 + 0.012, 0.084))
    return REG[n]


def rustico(nome, poly, strade, det, tipo, seed, fondo):
    """Capannone (cemento e lamiera) o stalla (pietra e coppi) sulla sagoma vera."""
    r = random.Random(seed)
    m = Mod(nome)
    stalla = tipo == 'stalla'
    H = 3.4 if stalla else 5.2
    muro = ('pietra', '#9a9484') if stalla else ('intonaco_edif', '#aaa79b')
    ll = lati(poly, strade)
    fronte = max(ll, key=lambda l: l['punt'])
    for l in ll:
        def banda(sa, sb, ya, yb, o, mat, tinta, l=l):
            pa, pb = pt(l, sa), pt(l, sb)
            v = [(pa[0], ya, pa[1]), (pb[0], ya, pb[1]), (pb[0] + l['n'][0] * o, ya, pb[1] + l['n'][1] * o), (pa[0] + l['n'][0] * o, ya, pa[1] + l['n'][1] * o)]
            m.add(mat, tinta, *ce.hexa(v + [(x, yb, z) for x, _, z in v]))
        a, b = pt(l, 0), pt(l, l['L'])
        m.add(*muro, *piano((a[0], fondo, a[1]), (b[0], fondo, b[1]), (b[0], H, b[1]), (a[0], H, a[1]), (a[0] + l['n'][0] * 9, H / 2, a[1] + l['n'][1] * 9)))
        banda(0, l['L'], fondo, 0.6, 0.05, 'cemento', '#6f6e69')
        banda(0, l['L'], H - 0.22, H, 0.07, 'cemento', '#8d8a82')
        passo = 3.6 if stalla else 4.2
        k = int(l['L'] / passo)
        porta_s = l['L'] / 2
        if l is fronte:
            w = min(1.9 if stalla else 3.6, l['L'] - 0.8)
            metti(m, sm_portone(w, 2.3 if stalla else 3.4, 'legno' if stalla else 'metallo', '#4a3326' if stalla else '#5a5e62', det), l, porta_s, 0)
            if FONDO_BASSO(fondo):
                g = [(*pt(l, porta_s + sx * (w / 2 + 0.1), o), ) for sx, o in ((-1, 0.055), (1, 0.055), (1, 0.55), (-1, 0.55))]
                m.add('cemento', '#8d8a82', *ce.hexa([(x, y, z) for y in (fondo, 0.02) for x, z in g]))
            if stalla and det <= 1:   # bocca del fienile
                metti(m, sm_portone(1.0, 0.7, 'legno', '#2a1d16', det), l, porta_s, 2.5)
        for i in range(k):
            s = (i + 0.5) * l['L'] / k
            if l is fronte and abs(s - porta_s) < 2.8:
                continue
            if stalla:
                metti(m, sm_grata(0.7, 0.5, r.random() < 0.5, det), l, s, 1.9)
            else:
                metti(m, sm_grata(2.0, 0.9, r.random() < 0.3, det), l, s, 3.3)
            if not stalla and i % 2 == 0 and det <= 2:   # lesene
                banda(s - l['L'] / k / 2 - 0.15, s - l['L'] / k / 2 + 0.15, 0.6, H - 0.22, 0.1, 'cemento', '#8d8a82')
        if det <= 1:   # colature e pluviale
            occupate = [(porta_s - 2.6, porta_s + 2.6)] if l is fronte else []
            for _ in range(int(l['L'] / 2.5)):
                sa = r.uniform(0.2, max(0.21, l['L'] - 0.5))
                if any(sa < o1 and sa + 0.2 > o0 for o0, o1 in occupate):
                    continue
                p0, p1 = pt(l, sa, 0.015), pt(l, sa + r.uniform(0.08, 0.18), 0.015)
                yb = r.uniform(0.7, H - 1.0)
                m.add('muffa', '#a09e92', *piano((p0[0], yb, p0[1]), (p1[0], yb, p1[1]), (p1[0], yb + 0.7, p1[1]), (p0[0], yb + 0.7, p0[1]), (p0[0] + l['n'][0] * 9, yb, p0[1] + l['n'][1] * 9)))
        if l['L'] > 4 and det <= 2:
            p = pt(l, 0.25, 0.09)
            m.add('metallo', '#3a2c26', *tubo((p[0], 0, p[1]), (p[0], H - 0.05, p[1]), 0.05, 0.05, 5))
    # soletta e tetto a due falde per rettangolo
    for i0, i1, i2 in ce.orecchie(poly):
        v = [(poly[i][0], H, poly[i][1]) for i in (i0, i1, i2)]
        m.add('cemento', '#6f6e69', v, [(0, 1, 2)] if cross(sub(v[1], v[0]), sub(v[2], v[0]))[1] > 0 else [(0, 2, 1)])
    rects = [poly] if len(poly) == 4 else [[(a0, b0), (a1, b0), (a1, b1), (a0, b1)] for a0, a1, b0, b1 in ce.rettangoli(poly)] or [poly[:4]]
    mat, tinta = ('tegole', '#94472f') if stalla else ('metallo', '#5a5e62')
    alto = H
    for Q in rects:
        lens = [math.dist(Q[i], Q[(i + 1) % 4]) for i in range(4)]
        g = 0 if lens[0] + lens[2] <= lens[1] + lens[3] else 1
        rise = min(2.2, (lens[(g + 1) % 4] + lens[(g + 3) % 4]) / 4 * (0.3 if stalla else 0.2))
        ds = [0.25 if i in (g, (g + 2) % 4) else 0.35 for i in range(4)] if len(rects) == 1 else [0.0] * 4
        Qo = ce.offset_quad(Q, ds)
        A0, A1, A2, A3 = [Qo[(g + i) % 4] for i in range(4)]
        R1, R2, y0 = ce.lerp(A0, A1, 0.5), ce.lerp(A2, A3, 0.5), H
        v = [(q[0], y0, q[1]) for q in (A0, A1, A2, A3)] + [(R1[0], y0 + rise, R1[1]), (R2[0], y0 + rise, R2[1])]
        m.add(mat, tinta, v, _orienta(v, [(1, 2, 5), (1, 5, 4), (3, 0, 4), (3, 4, 5)]))
        m.add(*muro, v, _orienta(v, [(0, 1, 4), (2, 3, 5)]))
        m.add('legno', '#2a1d16', v, _orienta(v, [(0, 1, 2), (0, 2, 3)]))
        alto = max(alto, y0 + rise)
        for ea, eb, ra, rb in ((A1, A2, R1, R2), (A3, A0, R2, R1)):
            if det <= 2:
                m.add('metallo', '#8a8d8f', *tubo((ea[0], y0 - 0.05, ea[1]), (eb[0], y0 - 0.05, eb[1]), 0.05, 0.05, 5))
            if det <= 1:
                n = min(24, max(3, int(math.dist(ea, eb) / (0.55 if stalla else 1.1))))
                for j in range(n):
                    pe, pr = ce.lerp(ea, eb, (j + 0.5) / n), ce.lerp(ra, rb, (j + 0.5) / n)
                    t = '#7a5a4a' if not stalla and r.random() < 0.2 else (ce.COPPI[j % 4] if stalla else '#8a8d8f')
                    m.add(mat, t, *tubo((pe[0], y0 + 0.02, pe[1]), (pr[0], y0 + rise + 0.02, pr[1]), 0.035, 0.035, 4))
    return m, alto


def FONDO_BASSO(fondo):
    return fondo < -1.0


def serra(nome, w, d, det, fondo):
    """Serra di ferro e vetro su muretto, qualche lastra rotta, bancali e piante secche."""
    r = random.Random(7)
    m = Mod(nome)
    h, colmo = 2.3, 3.3
    ferro = '#8a8d8f'
    for z0, z1, asse_x in ((-d / 2, d / 2, True), (-w / 2, w / 2, False)):   # due coppie di pareti
        for lato in (-1, 1):
            off = (w / 2 if asse_x else d / 2) * lato
            def box(a0, a1, y0, y1, t, mat, tinta):
                if asse_x:
                    m.add(mat, tinta, *caja(off - t, y0, a0, off + t, y1, a1))
                else:
                    m.add(mat, tinta, *caja(a0, y0, off - t, a1, y1, off + t))
            n = max(2, round((z1 - z0) / 1.1))
            passo = (z1 - z0) / n
            for i in range(n):
                a = z0 + i * passo
                porta = not asse_x and lato == 1 and i == n // 2
                if not porta:
                    box(a + 0.04, a + passo - 0.04, fondo, 0.6, 0.09, 'mattone', '#a35d46')
                    if r.random() > 0.14:
                        box(a + 0.03, a + passo - 0.03, 0.66, h, 0.006, 'vetro', '#2a3238')
                box(a - 0.03, a + 0.03, fondo, h, 0.04, 'metallo', ferro)
            box(z0, z1, h, h + 0.07, 0.05, 'metallo', ferro)
            box(z0, z1, 0.6, 0.66, 0.1, 'pietra', '#9a9484')
            box(z1 - 0.03, z1 + 0.03, fondo, h, 0.04, 'metallo', ferro)
    n = max(3, round(d / 1.1))
    for i in range(n + 1):
        z = -d / 2 + i * d / n
        for sx in (-1, 1):
            m.add('metallo', ferro, *tubo((sx * w / 2, h + 0.05, z), (0, colmo, z), 0.03, 0.03, 4))
            if i < n and r.random() > 0.3:
                v = [(sx * w / 2, h + 0.07, z + 0.05), (sx * w / 2, h + 0.07, z + d / n - 0.05), (0, colmo + 0.01, z + d / n - 0.05), (0, colmo + 0.01, z + 0.05)]
                m.add('vetro', '#2a3238', *piano(*v, (sx * 9, 9, z)))
    m.add('metallo', ferro, *tubo((0, colmo, -d / 2), (0, colmo, d / 2), 0.045, 0.045, 5))
    for sx in (-1, 1):
        x = sx * (w / 2 - 0.65)
        m.add('legno', '#5a3d2b', *caja(x - 0.4, 0.55, -d / 2 + 0.4, x + 0.4, 0.62, d / 2 - 0.4))
        for k in range(int(d - 1)):
            z = -d / 2 + 0.8 + k
            m.add('legno', '#4a3326', *caja(x - 0.3, -0.1, z - 0.04, x - 0.24, 0.55, z + 0.04))
            m.add('mattone', '#a35d46', *caja(x - 0.14, 0.62, z - 0.14, x + 0.14, 0.86, z + 0.14))
            for _ in range(4 if det <= 1 else 2):
                m.add('erba', r.choice(['#5a6a32', '#7a6a3a']), *tubo((x, 0.86, z), (x + r.uniform(-0.3, 0.3), r.uniform(1.0, 1.7), z + r.uniform(-0.3, 0.3)), 0.015, 0.002, 3))
    return m, colmo


# --------------------------------------------------------------------------- un edificio
def costruisci(p, tipo, det, dati, civici):
    oid = p['id']
    f = dati.per_id[oid]
    cx, cz, th = p['cx'], p['cz'], math.radians(p['r'])
    c, s = math.cos(th), math.sin(th)
    loc = lambda q: ((q[0] - cx) * c - (q[1] - cz) * s, (q[0] - cx) * s + (q[1] - cz) * c)
    poly = [loc(q) for q in f['pts']]
    hs = [dati.T.quota(*q) for q in f['pts']]
    ce.FONDO = fondo = -round(max(1.0, sum(hs) / len(hs) - min(hs) + 1.2), 2)
    nome = 'r%d_%d' % (oid, det)
    if tipo == 'serra':
        return serra(nome, p['w'], p['d'], det, fondo)
    if tipo in ('capannone', 'stalla'):
        strade = [loc(q) for q in dati.strade if abs(q[0] - cx) < 90 and abs(q[1] - cz) < 90] or [loc(q) for q in dati.strade]
        return rustico(nome, poly, strade, det, tipo, oid, fondo)
    P = ce.Padre(f)
    P.acceso = P.acceso and tipo not in ('abbandonata', 'pensione')
    if P.tipo == 'incompiuto' and tipo != 'casa':
        P.tipo, P.piani = 'casa', 2
    colore = {'scuola': '#d6bd74', 'posta': '#d29582', 'pensione': '#aaa79b', 'bar': '#c99a8e'}.get(tipo)
    if colore:
        P.tipo, P.piani = 'casa', {'scuola': 2, 'posta': 2, 'pensione': 2, 'bar': 1}[tipo]
        u = P.unita_g(0)
        u.update(col=colore, band='#d8d2c2', pens=False, kind='legno', chiuse=tipo == 'pensione', bal=tipo == 'pensione')
        for g in range(1, 24):   # edificio unico: le ali della sagoma hanno lo stesso intonaco (non una fila di case diverse)
            P.unita[g] = dict(u)
    if tipo in ('abbandonata', 'pensione'):
        if P.tipo == 'incompiuto':
            P.tipo = 'casa'
        for g in range(P.n_tot + 1):
            P.unita_g(g).update(pens=False, bal=tipo == 'pensione', kind='legno', tenda=None, chiuse=True)
        ce.sm_finestra, ce.sm_porta = ex.finestra_sbarrata, ex.porta_sbarrata
    pezzo = dict(id=nome, pts=f['pts'], u0=0, k=P.n_tot, posa=dict(cx=cx, cz=cz, th=th, Lf=p['w'], Dd=p['d']), civico=civici.per(oid), sfrangiata=True)
    try:
        m, h, info = ce.costruisci(P, pezzo, det if det < 3 else 2, dati)
    finally:
        ce.sm_finestra, ce.sm_porta = ex._finestra, ex._porta
    porte = info['ingressi']
    if porte:
        q = porte[0]
        testo = {'scuola': 'SCUOLA', 'posta': 'POSTE', 'bar': 'BAR', 'pensione': 'PENSIONE'}.get(tipo)
        if testo:
            insegna(m, testo, q, 2.42, 0.3)
        if tipo == 'posta':
            cassetta(m, q)
    if tipo in ('abbandonata', 'pensione'):
        erbacce(m, info, oid)
    return m, h


def copia_in_unity(file_):
    """Copia obj/mtl in Assets; i .meta esistenti restano, per le texture nuove se ne clona uno con guid derivato dal nome."""
    for f in file_:
        shutil.copy(USCITA / f, UNITY / f)
    for t in ('intonaco_largo.png', 'muffa.png'):
        for dst, modello in ((UNITY / 'texture', 'intonaco.png'), (ce.UNITY / 'edifici' / 'texture', 'intonaco_edif.png')):
            shutil.copy(ce.TEX_SRC / t, dst / t)
            meta = dst / (t + '.meta')
            if not meta.exists():
                guid = uuid.uuid5(uuid.NAMESPACE_URL, str(dst.relative_to(ROOT).as_posix()) + '/' + t).hex
                meta.write_text('\n'.join('guid: ' + guid if r.startswith('guid: ') else r for r in (dst / (modello + '.meta')).read_text().split('\n')))
        for d in (USCITA / 'texture', ce.USCITA / 'texture'):
            d.mkdir(exist_ok=True)
            shutil.copy(ce.TEX_SRC / t, d / t)


def main():
    solo = [int(a) for a in sys.argv[sys.argv.index('--solo') + 1:]] if '--solo' in sys.argv else []
    dati, civici = Dati(), Civici()
    ce.INTONACO = 'intonaco_largo'
    ce.texture_intonaco_largo()
    poses, da, vie = elenco_da_fare()
    righe = []
    for p in da:
        oid = p['id']
        f = dati.per_id[oid]
        nome = ('serra_' if p.get('serra') else 'b') + str(oid)
        dist = Polygon([c5.a_unity(*q) for q in f['pts']]).distance(vie)
        play = math.hypot(*c5.a_unity(p['cx'], p['cz']))
        vicino = dist <= 30
        tipo = TIPI.get(oid) or ('abbandonata' if random.Random(oid * 3).random() < ABBANDONATE else 'casa')
        grande = abs(ce.area_s(f['pts'])) > 450
        budget = (9500 if grande else 6000) if vicino else 4000
        for det in ((0, 1, 2) if vicino else (1, 2)):
            m, h = costruisci(p, tipo, det, dati, civici)
            tri = conta_tri(m.nome)
            if tri <= budget:
                break
        p['lod'] = 2 if not vicino else 0 if play < 150 else 1
        if solo and oid not in solo:
            continue
        ce.snap_palette()
        c5.scrivi(m.nome, USCITA, ce.ROT, dec=3)
        for est in ('.obj', '.mtl'):
            (USCITA / (m.nome + est)).replace(USCITA / (nome + est))
        o = USCITA / (nome + '.obj')
        o.write_text(o.read_text().replace('mtllib ' + m.nome + '.mtl', 'mtllib ' + nome + '.mtl', 1).replace('o ' + m.nome + '\n', 'o ' + nome + '\n', 1))
        ce.sposta_uv(o, nome)
        p['h'] = round(h, 2)
        righe.append(dict(id=oid, nome=nome, tipo=tipo, det=det, tri=tri, strada=round(dist), osm=f['tags'].get('building', 'serra'), lod=p['lod']))
        print('{:18s} {:11s} {:5d} tri det {} strada {:3.0f} m'.format(nome, tipo, tri, det, dist))
    if not solo:
        testo = json.dumps(poses, separators=(',', ':'))
        (USCITA / 'edifici.json').write_text(testo)
        (UNITY / 'edifici.json').write_text(testo)
    (USCITA / 'resto.json').write_text(json.dumps(righe, separators=(',', ':')))
    print(len(righe), 'edifici,', sum(r['tri'] for r in righe), 'triangoli')


if __name__ == '__main__':
    main()
