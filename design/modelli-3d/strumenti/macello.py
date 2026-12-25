"""La «macelleria aliena» del finale 2 (stanza macello_interno, 9 x 14 x 5 m): la macelleria di Rocco, ma sbagliata.
Niente sangue ne' corpi: l'orrore e' nell'ordine e nella pulizia. La genera interni_paese.py (costruisci) con lo stesso formato.
Punti: risveglio (= spawn), banco, lista, foto_1..12, luce, gancio_1..6 (ganci vuoti), uscita.
"""
import math
import random

import interni_v5 as iv
from genera import _orienta
from geo import Mod
from interni_v5 import B, Cil, Qd, Sf, Tu

# Stessi segni di Assets/src/Game/InscriptionGlyphs.cs (griglia 5x7), una runa per lettera di "NOCMESTIBL".
LETTERE = 'NOCMESTIBL'
RUNE = [
    "01110/10001/10101/00100/00100/00000/00100",
    "00100/01010/10001/10101/10001/01010/00100",
    "10001/10001/01110/00100/01110/00000/00100",
    "01010/10101/10101/10001/01110/00000/01010",
    "00100/00000/01110/10001/10101/10001/00000",
    "10001/01010/00100/00000/00100/01010/10001",
    "01110/10001/00000/01110/10001/00000/00100",
    "00100/00100/00000/01010/00000/00100/00100",
    "01110/10101/01110/00000/01110/10001/01110",
    "10001/11011/01010/01010/00100/00100/00100",
]
MARCHIO = '#410d11'


def glifi(m, testo, cx, y0, z, px, tinta=MARCHIO):
    """Scritta in glifi centrata in cx, base y0, sul piano z, letta da chi guarda verso +z."""
    larg = len(testo) * 6 * px - px
    for i, ch in enumerate(testo):
        for r, riga in enumerate(RUNE[LETTERE.index(ch)].split('/')):
            c = 0
            while c < 5:
                if riga[c] != '1':
                    c += 1
                    continue
                f = c
                while f < 5 and riga[f] == '1':
                    f += 1
                u0, u1 = cx - larg / 2 + (i * 6 + c) * px, cx - larg / 2 + (i * 6 + f) * px
                v0, v1 = y0 + (6 - r) * px, y0 + (7 - r) * px
                m.add('liscio', tinta, [(u0, v0, z), (u0, v1, z), (u1, v1, z), (u1, v0, z)], [(0, 1, 2), (0, 2, 3)])
                c = f


def appendi_quad(cartella, nome, quads, tinta=(.35, .33, .31)):
    """Aggiunge all'obj un oggetto separato per ogni quad foto (UV 0..1, materiale proprio). quads = [(nome, [bl, br, tr, tl])]
    in coordinate del modello, bl/br = in basso a sinistra/destra per chi guarda la foto."""
    obj, mtl = cartella / (nome + '.obj'), cartella / (nome + '.mtl')
    testo, mt = obj.read_text(), mtl.read_text()
    nv = sum(1 for r in testo.splitlines() if r.startswith('v '))
    nt = sum(1 for r in testo.splitlines() if r.startswith('vt '))
    for q, pts in quads:
        testo += 'o {}\n'.format(q) + ''.join('v {:g} {:g} {:g}\n'.format(-round(p[0], 4), round(p[1], 4), round(p[2], 4)) for p in pts)
        testo += 'vt 0 0\nvt 1 0\nvt 1 1\nvt 0 1\nusemtl {}\nf {}\n'.format(q, ' '.join('{}/{}'.format(nv + i + 1, nt + i + 1) for i in range(4)))
        mt += 'newmtl {}\nKd {:.3f} {:.3f} {:.3f}\n'.format(q, *tinta)
        nv, nt = nv + 4, nt + 4
    obj.write_text(testo)
    mtl.write_text(mt)


def solido(m, mat, tinta, v, e=0):
    """Esaedro da 8 vertici (4 di una faccia, poi i 4 della faccia opposta nello stesso ordine)."""
    tri = []
    for q in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        tri += [(q[0], q[1], q[2]), (q[0], q[2], q[3])]
    m.add(mat, tinta, v, _orienta(v, tri), e=e)


# ----------------------------------------------------------------- pareti
def dolce(t):
    t = min(max(t, 0.0), 1.0)
    return t * t * (3 - 2 * t)


def passi(a0, a1, passo, extra=()):
    n = max(1, int(round((a1 - a0) / passo)))
    out = []
    for x in sorted([a0 + i * (a1 - a0) / n for i in range(n + 1)] + list(extra)):
        if not out or x - out[-1] > .04:
            out.append(x)
        elif any(abs(x - e) < 1e-6 for e in extra):
            out[-1] = x
    return out


def parete_organica(m, asse, c, s, L, H, fase, vani=(), lisce=()):
    """Piastrelle bianche in basso che diventano una superficie levigata e gonfia. vani = (a0,a1,y0,y1) tagliati;
    lisce = stesse quaterne ma solo piatte (dietro lista e grembiuli)."""
    xa = passi(0, L, .3, [v for h in vani for v in h[:2]])
    ya = passi(0, H, .28, [v for h in vani for v in h[2:]])

    def sporge(a, y):
        e = dolce(a / .7) * dolce((L - a) / .7) * dolce((y - 1.95) / 1.0) * dolce((H - y) / .6)
        for a0, a1, y0, y1 in list(vani) + list(lisce):
            e *= dolce(math.hypot(max(a0 - a, 0, a - a1), max(y0 - y, 0, y - y1)) / .55)
        onda = .19 + .14 * math.sin(a * 2.1 + y * 1.3 + fase) + .08 * math.sin(a * 4.3 - y * 2.7 + 2 * fase)
        return e * max(onda, 0)

    p = lambda a, y: iv.P(asse, c, a, y, -s * sporge(a, y))
    for u0, u1 in zip(xa, xa[1:]):
        for y0, y1 in zip(ya, ya[1:]):
            am, ym = (u0 + u1) / 2, (y0 + y1) / 2
            if any(a0 < am < a1 and b0 < ym < b1 for a0, a1, b0, b1 in vani):
                continue
            soglia = 2.25 + .3 * math.sin(am * 1.7 + fase) + .14 * math.sin(am * 4.1)
            if ym < soglia:
                mat, t = 'piastrelle_muro', '#e6ebe8'
            else:
                mat, t = 'liscio', '#d2cabd' if ym < soglia + .3 else '#bcb1a6'
            Qd(m, mat, t, p(u0, y0), p(u1, y0), p(u1, y1), p(u0, y1), iv.P(asse, c, am, ym, -s * 9))


# ----------------------------------------------------------------- arredi
def gancio(nome, binario_y):
    """Carrello sul binario, asta e gancio a J fuori misura. Origine sul pavimento sotto il binario; gola a y=3,35."""
    m = Mod(nome)
    B(m, 'metallo', '#8d9499', -.07, binario_y - .09, -.11, .07, binario_y - .001, .11)
    for z in (-.07, .07):
        Tu(m, 'metallo', '#4a4d50', (-.09, binario_y - .02, z), (-.075, binario_y - .02, z), .045, 10)
    Tu(m, 'metallo', '#b9bec2', (0, binario_y - .09, 0), (0, 3.72, 0), .026, 7)
    pts = [(0, 3.72, 0)] + [(.17 - .17 * math.cos(a), 3.52 - .17 * math.sin(a), 0) for a in (i * math.pi / 8 for i in range(9))] + [(.34, 3.66, 0)]
    for a, b in zip(pts, pts[1:]):
        Tu(m, 'metallo', '#b9bec2', a, b, .03, 7)
    Sf(m, 'metallo', '#b9bec2', 0, 3.72, 0, .04, .04, .04, 7, 4)
    Tu(m, 'metallo', '#d8dde0', (.34, 3.66, 0), (.34, 3.8, 0), .028, 7, r1=.003)
    return m


def involucro(nome, k):
    """Fagotto di carta cerata legato, appeso: forma indistinta. Origine nel punto di appoggio del gancio (y=0), pende in giu'."""
    m, rng = Mod(nome), random.Random(100 + k)
    h = (1.05, 1.3, .9, 1.2, 1.0, 1.35)[k % 6]
    r = (.3, .27, .34, .29, .32, .26)[k % 6]
    carta = ('#b9ae97', '#c4bba6', '#ad9f86')[k % 3]
    Tu(m, 'tessuto', '#8a7a58', (0, .005, 0), (0, -.2, 0), .016, 6)
    quote = [(-.2, .06), (-.34, r * .8), (-.34 - h * .3, r), (-.34 - h * .7, r * .93), (-.34 - h, r * .72), (-.39 - h, r * .25)]
    for (y1, r1), (y0, r0) in zip(quote, quote[1:]):
        Cil(m, 'intonaco', carta, 0, 0, y0, y1, r0, 9, r1=r1)
    for y in (-.34 - h * .22, -.34 - h * .72):
        Cil(m, 'tessuto', '#5a4a30', 0, 0, y - .015, y + .015, r * 1.02, 9)
    zf = -r - .03                                                    # cartellino rivolto a sud
    Tu(m, 'tessuto', '#5a4a30', (0, -.34 - h * .22, -r * .97), (0, -.34 - h * .34, zf + .006), .004, 3)
    B(m, 'liscio', '#efe9d8', -.14, -.34 - h * .52, zf, .14, -.34 - h * .34, zf + .008)
    glifi(m, ('COM', 'EST', 'IBI', 'MES', 'TIB', 'ILE')[rng.randrange(6)], 0, -.34 - h * .47, zf - .002, .013)
    return m, h + .39


def banco():
    """Banco vetrina lungo 5,4 e troppo alto: vassoi d'acciaio vuoti, cartellini con glifi, luce sotto il profilo. Fronte -z (sud)."""
    m = Mod('mcl_banco')
    L = 2.7
    B(m, 'gomma', '#2a2c2e', -L, 0, -.36, L, .1, .4)
    B(m, 'piastrelle_muro', '#e6ebe8', -L, .1, -.42, L, 1.0, .45)
    B(m, 'metallo', '#c8cdd0', -L - .02, .72, -.432, L + .02, .8, -.42)
    B(m, 'metallo', '#b9bec2', -L - .03, 1.0, -.48, L + .03, 1.06, .48)
    for x in (-L, -L / 3, L / 3, L):
        B(m, 'metallo', '#c8cdd0', x - .02, 1.06, -.45, x + .02, 1.52, -.41)
        B(m, 'metallo', '#c8cdd0', x - .02, 1.06, .41, x + .02, 1.52, .45)
        B(m, 'metallo', '#c8cdd0', x - .02, 1.52, -.45, x + .02, 1.55, .45)
    for z0, z1 in ((-.45, -.41), (.41, .45)):
        B(m, 'metallo', '#c8cdd0', -L - .03, 1.55, z0, L + .03, 1.59, z1)
    B(m, 'liscio', '#dcecff', -L + .1, 1.535, -.405, L - .1, 1.549, -.36, e=1)
    B(m, 'liscio', '#dcecff', -L + .1, 1.061, .34, L - .1, 1.075, .39, e=1)
    for i in range(6):
        x = -L + .45 + i * .9
        B(m, 'metallo', '#dde1e4', x - .36, 1.06, -.3, x + .36, 1.075, .3)
        for a, b, c, d in ((-.36, -.3, -.34, .3), (.34, -.3, .36, .3), (-.34, -.3, .34, -.28), (-.34, .28, .34, .3)):
            B(m, 'metallo', '#c8cdd0', x + a, 1.075, b, x + c, 1.11, d)
        B(m, 'metallo', '#8d9499', x - .012, 1.06, -.405, x + .012, 1.14, -.385)
        B(m, 'liscio', '#f4f0e2', x - .15, 1.12, -.412, x + .15, 1.28, -.398)
        glifi(m, ('MES', 'TIB', 'COM', 'ILE', 'EST', 'NON')[i], x, 1.155, -.414, .014)
    return m


def bilancione():
    """Bilancia a pedana enorme: piatto 1,3 m, colonna e quadrante alto 3,2, rivolto a -z."""
    m = Mod('mcl_bilancia')
    B(m, 'metallo', '#6a6e72', -.65, 0, -.65, .65, .1, .65)
    B(m, 'metallo', '#c8cdd0', -.6, .1, -.6, .6, .14, .6)
    B(m, 'metallo', '#d8d6cc', -.16, .14, .36, .16, 2.05, .56)
    yc = 2.6
    Tu(m, 'metallo', '#d8d6cc', (0, yc, .34), (0, yc, .58), .6, 28)
    Tu(m, 'liscio', '#f4f2e8', (0, yc, .325), (0, yc, .34), .52, 28)
    for i in range(24):
        a = i * math.tau / 24
        r0 = .44 if i % 4 == 0 else .47
        Tu(m, 'liscio', '#22242a', (r0 * math.sin(a), yc + r0 * math.cos(a), .32), (.505 * math.sin(a), yc + .505 * math.cos(a), .32), .006, 4)
    for i, t in enumerate(('N', 'O', 'C', 'M', 'E', 'S')):
        a = i * math.tau / 6 + .26
        glifi(m, t, .33 * math.sin(a), yc + .33 * math.cos(a) - .05, .323, .015, '#22242a')
    Tu(m, 'liscio', MARCHIO, (0, yc, .31), (-.3, yc + .26, .31), .012, 5, r1=.002)
    Sf(m, 'metallo', '#4a4d50', 0, yc, .312, .045, .045, .025, 8, 4)
    return m


def grembiule():
    """Grembiule di misura non umana: lungo 2,8, con sei lacci. Appeso, retro a z=0, davanti -z."""
    m = Mod('mcl_grembiule')
    for y0, y1, w0, w1 in ((.55, 2.4, .55, .42), (2.4, 3.3, .24, .17)):
        solido(m, 'tessuto', '#b9bdb0', [(-w0, y0, -.07), (w0, y0, -.07), (w1, y1, -.07), (-w1, y1, -.07),
                                         (-w0, y0, -.04), (w0, y0, -.04), (w1, y1, -.04), (-w1, y1, -.04)])
    for sx in (-1, 1):
        for x0, y0, dx, dy in ((.17, 3.3, .12, .35), (.42, 2.4, .38, -.75), (.46, 1.8, .3, -.9)):
            Tu(m, 'tessuto', '#8d9084', (sx * x0, y0, -.055), (sx * (x0 + dx), y0 + dy, -.05), .018, 4)
    Tu(m, 'metallo', '#b9bec2', (0, 3.66, 0), (0, 3.66, -.12), .025, 8)
    Tu(m, 'tessuto', '#8d9084', (-.13, 3.65, -.06), (.13, 3.65, -.06), .016, 4)
    return m


def tavolo():
    """Piano d'acciaio dove ci si risveglia: basso, lungo 2,4, pulitissimo, con quattro fasce aperte."""
    m = Mod('mcl_tavolo')
    for x in (-.45, .45):
        for z in (-1.05, 1.05):
            Cil(m, 'metallo', '#8d9499', x, z, 0, .5, .035, 8)
    B(m, 'metallo', '#c8cdd0', -.55, .5, -1.2, .55, .56, 1.2)
    for x0, x1 in ((-.55, -.51), (.51, .55)):
        B(m, 'metallo', '#dde1e4', x0, .56, -1.2, x1, .59, 1.2)
    for z in (-.6, .6):
        for x in (-.42, .42):
            B(m, 'pelle', '#d8d4c8', x - .09, .561, z - .05, x + .09, .575, z + .05)
    return m


def macello(ip):
    st = ip.Stanza('macello_interno', 9.0, 14.0, 5.0, 4.5, 1.2, 3.7)
    m, W, D, H = st.m, st.W, st.D, st.H
    ip.pavimento(m, W, D, .6, '#a9605a', '#e2ded0')
    # ---- pareti: porta a sud, fessura a est, lista a nord, grembiuli a ovest
    porta = (3.9, 5.1, 0, 3.7)
    fessura = (7.0, 7.22, .5, 4.3)
    aprons = (3.0, 6.1, 9.1)
    parete_organica(m, 'z', 0, -1, W, H, .3, vani=[porta])
    parete_organica(m, 'z', D, 1, W, H, 1.9, lisce=[(2.6, 6.4, .6, 4.45)])
    parete_organica(m, 'x', 0, -1, D, H, 3.1, lisce=[(z - .7, z + .7, 0, 3.8) for z in aprons])
    parete_organica(m, 'x', W, 1, D, H, 4.4, vani=[fessura])
    for asse, c, L, s, vuoti in (('z', 0, W, -1, [(3.8, 5.2)]), ('z', D, W, 1, [(2.66, 6.34)]),
                                 ('x', 0, D, -1, [(z - .62, z + .62) for z in aprons]), ('x', W, D, 1, [(6.95, 7.27)])):
        for a0, a1 in iv.tagli(.009, L - .009, vuoti):                                       # la fascia rossa di Rocco, troppo in alto
            iv.bx(m, 'piastrelle_muro', '#8a3530', asse, c, a0, 1.72, 0, a1, 1.85, -s * .008)
    m.add('liscio', '#bdb6ad', *iv.lastra(0, H, 0, W, H, D, (W / 2, 1, D / 2)))
    iv.porta_int(m, 'z', 0, -1, porta[0], porta[1], porta[3], '#c9cdca', '#b9bec2', maniglia='#8d9499')
    # fessura: spallette e luce fredda dietro
    ip.spalle(m, 'liscio', '#aab4bc', 'x', W, 1, ip.rett(*fessura), .3)
    ip.riempi(m, 'liscio', '#cfe6ff', 'x', W, 1, ip.rett(*fessura), .3, e=2)
    # ---- costole del soffitto
    for z in (1.4, 4.7, 7.6, 10.5, 12.9):
        arco = [(.06, 3.0)] + [(1.6 - 1.54 * math.cos(a), 3.6 + 1.34 * math.sin(a)) for a in (i * math.pi / 14 for i in range(1, 8))]
        arco += [(W - x, y) for x, y in reversed(arco)]
        for (x0, y0), (x1, y1) in zip(arco, arco[1:]):
            Tu(m, 'liscio', '#cfccc4', (x0, y0, z), (x1, y1, z), .09, 8)
    # ---- binari e ganci
    by = 4.55
    for x in (2.3, 6.7):
        B(m, 'metallo', '#8d9499', x - .05, by, 1.0, x + .05, by + .1, 13.0)
        for z in (1.05, 3.3, 6.1, 9.0, 11.8, 12.95):
            Tu(m, 'metallo', '#6a6e72', (x, by + .1, z), (x, H, z), .014, 6)
    g = gancio('mcl_gancio', by)
    n_vuoto = n_pieno = 0
    for i, z in enumerate((2.8, 4.0, 5.4, 6.8, 9.6, 11.2)):
        for j, x in enumerate((2.3, 6.7)):
            st.ins(g, x, z)
            if (i + j) % 2:
                n_vuoto += 1
                st.punto('gancio_%d' % n_vuoto, x, 3.0, z, 180)
            else:
                p, _ = involucro('mcl_involucro_%d' % n_pieno, n_pieno)
                st.ins(p, x, z, y=3.318)      # l'asola sta nella gola del gancio
                n_pieno += 1
    # ---- arredi
    st.ins(banco(), 3.45, 8.2, coll='banco')
    st.ins(bilancione(), 7.75, 5.3, coll='bilancia')
    gr = grembiule()
    for z in aprons:
        st.ins(gr, .02, z, 270)
    st.ins(tavolo(), 1.35, 2.3, coll='tavolo')
    # ---- la lista
    iv.bx(m, 'legno', '#3a3432', 'z', D, 2.72, .72, -.001, 6.28, 4.12, -.04)
    z0 = D - .04
    for r, yc in enumerate((3.52, 2.42, 1.32)):
        for c in range(4):
            x = 4.5 + (c - 1.5) * .86
            n = r * 4 + c + 1
            for a0, b0, a1, b1 in ((-.37, -.5, -.31, .5), (.31, -.5, .37, .5), (-.31, .44, .31, .5), (-.31, -.5, .31, -.44)):
                B(m, 'legno', '#20160f', x + a0, yc + b0, z0 - .045, x + a1, yc + b1, z0)
            B(m, 'liscio', '#e8e2d0', x - .31, yc - .44, z0 - .012, x + .31, yc + .44, z0)
            st.quads.append(('foto_%d' % n, [(x - .26, yc - .27, z0 - .016), (x + .26, yc - .27, z0 - .016),
                                             (x + .26, yc + .39, z0 - .016), (x - .26, yc + .39, z0 - .016)]))
            glifi(m, ('NOC', 'MES', 'TIB', 'ILE')[(n * 3) % 4], x - .07, yc - .39, z0 - .015, .013, '#22242a')
            cx, cy = x + .2, yc - .27                                                        # timbro: cerchio con un glifo
            for k in range(14):
                a, b = k * math.tau / 14, (k + 1) * math.tau / 14
                Tu(m, 'liscio', '#8a1c1c', (cx + .1 * math.cos(a), cy + .1 * math.sin(a), z0 - .052),
                   (cx + .1 * math.cos(b), cy + .1 * math.sin(b), z0 - .052), .008, 4)
            glifi(m, 'COMMESTIBILE'[n % 12], cx, cy - .045, z0 - .054, .013, '#8a1c1c')
            st.punto('foto_%d' % n, x, yc, D - .16, 0)
    Tu(m, 'metallo', '#8d9499', (3.0, 4.34, D - .1), (6.0, 4.34, D - .1), .02, 8)
    B(m, 'liscio', '#eaf4ff', 3.1, 4.28, D - .14, 5.9, 4.315, D - .07, e=2)
    for x in (3.0, 6.0):
        Tu(m, 'metallo', '#8d9499', (x, 4.34, D - .1), (x, 4.34, D - .001), .012, 6)
    # ---- punti e luci
    st.spawn = dict(x=2.8, y=0, z=1.9, rot=15)
    st.punto('risveglio', 2.8, 0, 1.9, 15)
    st.punto('banco', 3.45, 1.12, 8.2, 0)
    st.punto('lista', 4.5, 0, 12.0, 0)
    st.punto('luce', W - .15, 2.4, 7.11, 270)
    st.punto('uscita', 4.5, 0, .7, 180)
    st.luce(8.6, 2.6, 7.1, '#bcd8ff', 6.0, 1.3)
    st.luce(4.5, 4.0, 3.0, '#dce8f4', 5.0, .6)
    st.luce(3.4, 1.45, 7.95, '#dcecff', 2.5, .5)
    st.luce(4.5, 3.9, 12.8, '#eaf4ff', 4.0, .8)
    st.luce(4.5, 4.2, 9.6, '#dce8f4', 5.0, .5)
