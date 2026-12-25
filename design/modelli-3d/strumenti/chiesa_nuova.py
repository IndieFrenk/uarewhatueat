"""Chiesa «Madonna della Neve» nel frame locale della sagoma (facciata a z = ZF verso +z). Richiamata da luoghi_nuova.chiesa().

Riferimento: design/immagini canolo/piccole/06.jpg: facciata a capanna in pietra listata con riquadri bianchi, rosone tondo, portico con arco
centrale a capanna e due ali in coppi chiari, fianchi scanditi da lesene bianche, campanile snello bianco arretrato sul lato sinistro.
Quote: y0 = terreno davanti al portone (il pivot e' piu' basso, al punto minimo dell'impronta); il terreno sale verso il retro.
"""
import math
import random

from geo import Mod, caja, esfera, prisma, tubo
from laghetto_nuova import asta
from muratura import (Arco, Tondo, colatura, crepa, faccia, falda_coppi, fascia, ghiera, giro, lastra_ap, poli, scatola, scritta_piatta,
                      strombo,
                      telaio)

INTO, INTO2 = '#d3c7ab', '#c2b598'                 # intonaco bianco crema (riquadri, lesene)
PIETRA_M, ZOCCOLO, CONCIO = '#a89676', '#857c6a', '#bcb09a'
MATT = '#a46a50'
COPPI = ['#b4735a', '#a8684f', '#bc8066', '#9c6450', '#b4735a']
COLA = '#8f8a78'
FERRO, OTTONE, LEGNO_S = '#24231f', '#7a6a3a', '#3b281b'
NERO = '#14110e'


def chiesa_locale(loc, G, nome='ch_locale'):
    """loc = 6 vertici della sagoma nel frame locale; G(x, z) = terreno sopra il pivot."""
    XL, XR, ZF, ZB, ZN, X2 = loc[0][0], loc[5][0], loc[0][1], loc[1][1], loc[3][1], loc[2][0]
    XC, MEZ = (XL + XR) / 2, (XR - XL) / 2
    Y = G(XC, ZF)                                  # piano del sagrato davanti al portone
    HN, HP = Y + 6.3, Y + 5.0
    cima = lambda x: HN + 0.15 + (MEZ - abs(x - XC)) * 0.5        # sotto le falde della navata
    XM = (XL + X2) / 2
    cima_p = lambda x: HP + 0.15 + max(0.0, (X2 - XL) / 2 - abs(x - XM)) * 0.5
    TW = 2.7                                       # campanile: x [XL-0.1, XL+TW], z [ZB-0.1, ZB+TW]
    m = Mod(nome)
    rng = random.Random(1952)

    def terra(F, u, d=0.0):
        p = F(u, 0, d)
        return G(p[0], p[2])

    def zoccolo(F, u0, u1, apert=(), h=0.95):
        """Zoccolo in pietra sporgente che segue il terreno, con il suo gocciolatoio inclinato."""
        n = max(1, int((u1 - u0) / 1.5))
        punti = [u0 + (u1 - u0) * i / n for i in range(n + 1)]
        for a, b in zip(punti, punti[1:]):
            salta = [o.limiti(0.02) for o in apert]
            iv = [(a, b)]
            for sa, sb in salta:
                iv = [q for x, y in iv for q in ((x, min(y, sa)), (max(x, sb), y)) if q[1] - q[0] > 0.02]
            for x, y in iv:
                ha, hb = terra(F, x) + h, terra(F, y) + h
                poli(m, 'pietra', ZOCCOLO, [F(x, 0, 0.07), F(y, 0, 0.07), F(y, hb, 0.07), F(x, ha, 0.07)], F.n)
                poli(m, 'cemento', '#a8a18f', [F(x, ha, 0.07), F(y, hb, 0.07), F(y, hb + 0.07, 0.0), F(x, ha + 0.07, 0.0)], (F.n[0] * .7, .7, F.n[2] * .7))
                for u_, hh, s in ((x, ha, -1), (y, hb, 1)):
                    poli(m, 'pietra', ZOCCOLO, [F(u_, 0, 0), F(u_, 0, 0.07), F(u_, hh, 0.07), F(u_, hh + 0.07, 0.0)], (F.u[0] * s, 0, F.u[2] * s))

    def listature(F, u0, u1, apert=(), salta=(), tetto=None, da=1.5, fino=None):
        """File sottili di mattoni sporgenti sulla muratura in pietra, interrotte da aperture, lesene e dal terreno."""
        v = Y + da
        while v < (fino or HN) - 0.15:
            iv = list(salta)
            for o in apert:
                lo, hi = o.limiti(0.3)
                uc = (lo + hi) / 2
                if o.sotto(uc, 0.3) < v + 0.09 and o.sopra(uc, 0.3) > v:
                    iv.append((lo, hi))
            a0, a1 = u0, u1
            if tetto:                                  # taglio sotto la linea di falda
                buoni = [u0 + (u1 - u0) * i / 120 for i in range(121) if tetto(u0 + (u1 - u0) * i / 120) > v + 0.3]
                if not buoni:
                    break
                a0, a1 = buoni[0], buoni[-1]
            n = max(1, int((a1 - a0) / 1.0))
            for i in range(n):
                x, y = a0 + (a1 - a0) * i / n, a0 + (a1 - a0) * (i + 1) / n
                if v > max(terra(F, x), terra(F, y)) + 1.1:
                    fascia(m, 'mattone', MATT, F, x, y, v, v + 0.085, 0.022, iv)
            v += 0.62

    def vetrata(F, o, prof, rientro, tinta_cima):
        """Finestra ad arco strombata: spalle bianche, vetro, piombature, davanzale, ghiera."""
        dentro = strombo(m, 'intonaco', INTO2, F, o, prof, rientro)
        lastra_ap(m, 'vetro', '#1d2730', F, dentro, -prof)
        r = o.r - rientro
        lastra_ap(m, 'vetro', tinta_cima, F, [(o.uc + r * .62 * math.cos(math.pi * i / 8), o.vi + r * .62 * math.sin(math.pi * i / 8)) for i in range(9)], -prof + 0.006)
        d = -prof + 0.014
        for k in (-1, 0, 1):
            u = o.uc + k * r * 0.5
            top = o.vi + math.sqrt(max(0, r * r - (u - o.uc) ** 2))
            scatola(m, 'metallo', FERRO, F, u - 0.011, u + 0.011, o.v0 + rientro, top, d - 0.004, d)
        v = o.v0 + rientro + 0.3
        while v < o.vi + 0.05:
            scatola(m, 'metallo', FERRO, F, o.uc - r, o.uc + r, v, v + 0.022, d - 0.002, d + 0.004)
            v += 0.3
        ghiera(m, 'intonaco', INTO, F, o, 0.17, 0.08, base=False, conci=True, tinta2=INTO2)
        scatola(m, 'cemento', CONCIO, F, o.uc - o.r - 0.26, o.uc + o.r + 0.26, o.v0 - 0.11, o.v0, -0.02, 0.2)
        scatola(m, 'cemento', CONCIO, F, o.uc - 0.09, o.uc + 0.09, o.vi + o.r + 0.02, o.vi + o.r + 0.27, 0.0, 0.12)
        for s in (-1, 1):
            colatura(m, F, o.uc + s * (o.r + 0.14), o.v0 - 0.11, rng.uniform(0.8, 1.7), 0.13, COLA, rng)

    # =============================================================== facciata
    F0 = telaio((0, 0, ZF), (1, 0, 0), (0, 0, 1))
    porta = Arco(XC, None, Y + 3.3, 1.05, n=14)
    rosone = Tondo(XC, Y + 7.05, 0.92, 32)
    nic = Arco(XC + 4.0, Y + 2.1, Y + 3.05, 0.42, n=8)
    ap = [porta, rosone, nic]
    faccia(m, 'pietra_muro', PIETRA_M, F0, XL, XR, 0, cima, ap, extra=[XC])
    zoccolo(F0, XL - 0.07, XR + 0.07, [porta])
    lesene = [(XL, XL + 0.45), (XR - 0.45, XR)]
    for a, b in lesene:
        scatola(m, 'intonaco', INTO, F0, a, b, terra(F0, (a + b) / 2) + 1.0, HN - 0.3, 0, 0.11)
        scatola(m, 'cemento', CONCIO, F0, a - 0.05, b + 0.05, HN - 0.3, HN - 0.05, 0, 0.17)
    portico_salta = [(XC - 3.1, XC + 3.1)]
    listature(F0, XL + 0.45, XR - 0.45, ap, portico_salta, fino=Y + 5.6)
    listature(F0, XL + 0.45, XR - 0.45, ap, tetto=cima, da=5.84)
    fascia(m, 'intonaco', INTO, F0, XL + 0.45, XC - 3.2, Y + 5.55, Y + 5.75, 0.06)
    fascia(m, 'intonaco', INTO, F0, XC + 3.2, XR - 0.45, Y + 5.55, Y + 5.75, 0.06)
    fascia(m, 'intonaco', INTO, F0, XL + 0.45, XR - 0.45, HN - 0.22, HN - 0.04, 0.07, [(XC - 1.3, XC + 1.3)])
    for s in (-1, 1):       # cornice bianca inclinata lungo le falde
        x0 = XL if s < 0 else XR
        q = [(x0, HN - 0.2), (XC, cima(XC) - 0.35), (XC, cima(XC) - 0.04), (x0, HN + 0.11)]
        poli(m, 'intonaco', INTO, [F0(u, v, 0.14) for u, v in q], F0.n)
        poli(m, 'intonaco', INTO2, [F0(*q[0], 0), F0(*q[1], 0), F0(*q[1], 0.14), F0(*q[0], 0.14)], (0, -1, 0))

    # ---------------- rosone
    dentro = strombo(m, 'intonaco', INTO, F0, rosone, 0.24, 0.1)
    d, rr = -0.24, 0.82
    pt = lambda g, r: (XC + r * math.cos(g), rosone.vc + r * math.sin(g))
    tinte = ['#6a3a1e', '#2c4060', '#63262a', '#2f5548']
    for i in range(8):
        a, b = i * math.pi / 4, (i + 1) * math.pi / 4
        mid = (a + b) / 2
        lastra_ap(m, 'vetro', tinte[i % 4], F0, [pt(a, 0.3), pt(a, rr), pt(mid, rr), pt(b, rr), pt(b, 0.3)], d, e=1)
        m.add('metallo', FERRO, *asta(F0(*pt(a, 0.3), d + 0.02), F0(*pt(a, rr), d + 0.02), 0.022))
        for k in range(4):                                             # petali di piombo
            g0, g1 = a + (b - a) * k / 4, a + (b - a) * (k + 1) / 4
            rag = lambda g: 0.62 + 0.14 * math.sin((g - a) / (b - a) * math.pi)
            m.add('metallo', FERRO, *asta(F0(*pt(g0, rag(g0)), d + 0.015), F0(*pt(g1, rag(g1)), d + 0.015), 0.012))
    lastra_ap(m, 'vetro', '#b07a2a', F0, [pt(i * math.pi / 8, 0.29) for i in range(16)], d + 0.007, e=1)
    for r_, sp in ((0.31, 0.03), (rr - 0.02, 0.03)):
        for i in range(24):
            m.add('metallo', FERRO, *asta(F0(*pt(i * math.pi / 12, r_), d + 0.02), F0(*pt((i + 1) * math.pi / 12, r_), d + 0.02), sp))
    ghiera(m, 'intonaco', INTO, F0, rosone, 0.24, 0.13, conci=True, tinta2=INTO2)
    ghiera(m, 'cemento', CONCIO, F0, Tondo(XC, rosone.vc, rosone.r + 0.243, 32), 0.08, 0.07)
    colatura(m, F0, XC - 0.6, rosone.vc - 1.2, 0.5, 0.2, '#928a74', rng, 0.03)

    # ---------------- portone
    dentro = strombo(m, 'pietra_muro', CONCIO, F0, porta, 0.38, 0.1, base=False)
    ghiera(m, 'cemento', CONCIO, F0, porta, 0.24, 0.12, base=False, conci=True, tinta2='#ada48f')
    scatola(m, 'cemento', '#c8c0ac', F0, XC - 0.13, XC + 0.13, Y + 4.28, Y + 4.72, 0.0, 0.2)        # chiave d'arco
    for s in (-1, 1):
        u = XC + s * 1.17
        scatola(m, 'cemento', '#c8c0ac', F0, u - 0.2, u + 0.2, Y + 3.18, Y + 3.34, 0.0, 0.19)       # capitelli
        scatola(m, 'pietra', ZOCCOLO, F0, u - 0.19, u + 0.19, 0, Y + 0.45, 0.0, 0.17)              # basi
    R, D0 = 0.95, -0.38
    scatola(m, 'cemento', '#c8c0ac', F0, XC - R, XC + R, Y + 3.12, Y + 3.34, D0, -0.24)              # architrave
    lunetta = [(XC - R, Y + 3.3), (XC + R, Y + 3.3)] + [(XC + R * math.cos(math.pi * i / 14), Y + 3.3 + R * math.sin(math.pi * i / 14)) for i in range(1, 14)]
    lastra_ap(m, 'vetro', '#1d2730', F0, lunetta, D0)
    for i in range(1, 6):
        g = i * math.pi / 6
        m.add('metallo', FERRO, *asta(F0(XC, Y + 3.34, D0 + 0.015), F0(XC + 0.93 * math.cos(g), Y + 3.34 + 0.93 * math.sin(g), D0 + 0.015), 0.012))
    for i in range(12):
        g, h = i * math.pi / 12, (i + 1) * math.pi / 12
        m.add('metallo', FERRO, *asta(F0(XC + 0.45 * math.cos(g), Y + 3.34 + 0.45 * math.sin(g), D0 + 0.018),
                                       F0(XC + 0.45 * math.cos(h), Y + 3.34 + 0.45 * math.sin(h), D0 + 0.018), 0.012))
    poli(m, 'liscio', NERO, [F0(u, v, D0 - 0.01) for u, v in ((XC - R, 0), (XC + R, 0), (XC + R, Y + 3.12), (XC - R, Y + 3.12))], F0.n)
    for s in (-1, 1):       # due battenti a riquadri
        a, b = sorted((XC + s * 0.012, XC + s * R))
        lastra_ap(m, 'legno', LEGNO_S, F0, [(a, Y + 0.12), (b, Y + 0.12), (b, Y + 3.12), (a, Y + 3.12)], D0)
        for v0, v1 in ((0.32, 0.92), (1.06, 1.9), (2.04, 2.94)):
            scatola(m, 'legno', '#4a3322', F0, a + 0.12, b - 0.12, Y + v0, Y + v1, D0, D0 + 0.025)
            scatola(m, 'legno', LEGNO_S, F0, a + 0.19, b - 0.19, Y + v0 + 0.07, Y + v1 - 0.07, D0 + 0.025, D0 + 0.045)
        cerniera = XC + s * R
        for v in (0.55, 1.62, 2.55):
            ua, ub = sorted((cerniera, cerniera - s * 0.55))
            scatola(m, 'metallo', FERRO, F0, ua, ub, Y + v, Y + v + 0.05, D0 + 0.046, D0 + 0.058)
            for k in range(3):
                uu = cerniera - s * (0.1 + 0.18 * k)
                scatola(m, 'metallo', '#3a3830', F0, uu - 0.016, uu + 0.016, Y + v + 0.009, Y + v + 0.041, D0 + 0.058, D0 + 0.07)
        for i in range(10):     # battacchio ad anello
            g, h = i * math.pi / 5, (i + 1) * math.pi / 5
            m.add('metallo', OTTONE, *asta(F0(XC + s * 0.17 + 0.075 * math.cos(g), Y + 1.45 + 0.075 * math.sin(g), D0 + 0.075),
                                            F0(XC + s * 0.17 + 0.075 * math.cos(h), Y + 1.45 + 0.075 * math.sin(h), D0 + 0.075), 0.011))
        scatola(m, 'metallo', OTTONE, F0, XC + s * 0.17 - 0.03, XC + s * 0.17 + 0.03, Y + 1.5, Y + 1.57, D0 + 0.045, D0 + 0.075)
    scatola(m, 'cemento', '#a8a08c', F0, XC - 1.25, XC + 1.25, 0, Y + 0.12, D0, 0.5)                  # gradino (12 cm)

    # ---------------- nicchia della Madonna con lampada votiva
    dentro = strombo(m, 'intonaco', '#8fa0b0', F0, nic, 0.26, 0.04, base=True)
    lastra_ap(m, 'liscio', '#3c5874', F0, dentro, -0.26)
    ghiera(m, 'intonaco', INTO, F0, nic, 0.13, 0.11, base=False)
    scatola(m, 'cemento', CONCIO, F0, XC + 3.4, XC + 4.6, Y + 1.99, Y + 2.1, -0.02, 0.2)
    xs, zs = XC + 4.0, ZF - 0.12
    giro(m, 'intonaco', '#e4e0d2', xs, zs, [(Y + 2.14, 0.17), (Y + 2.45, 0.12), (Y + 2.75, 0.085), (Y + 2.88, 0.1), (Y + 2.95, 0.05)], 10)
    m.add('intonaco', '#e4e0d2', *esfera(xs, Y + 3.04, zs, 0.072, 0.088, 0.072, 8, 5))
    giro(m, 'tessuto', '#35507a', xs, zs - 0.03, [(Y + 2.35, 0.19), (Y + 2.85, 0.13), (Y + 3.08, 0.09), (Y + 3.14, 0.001)], 9)
    for i in range(8):
        g, h = i * math.pi / 4, (i + 1) * math.pi / 4
        m.add('metallo', OTTONE, *asta((xs + 0.12 * math.cos(g), Y + 3.09 + 0.12 * math.sin(g), zs - 0.09),
                                        (xs + 0.12 * math.cos(h), Y + 3.09 + 0.12 * math.sin(h), zs - 0.09), 0.01))
    scatola(m, 'metallo', FERRO, F0, XC + 3.92, XC + 4.08, Y + 1.7, Y + 1.73, 0, 0.16)
    m.add('vetro', '#c2361f', *prisma(XC + 4.0, ZF + 0.11, Y + 1.732, Y + 1.85, 0.04, 0.05, 8), e=1)
    m.add('metallo', OTTONE, *prisma(XC + 4.0, ZF + 0.11, Y + 1.852, Y + 1.88, 0.056, 0.02, 8))

    # ---------------- lapide, bacheca, acquasantiera
    scatola(m, 'liscio', '#c9c5ba', F0, XC - 4.95, XC - 3.35, Y + 1.45, Y + 2.45, 0, 0.09)
    scatola(m, 'cemento', CONCIO, F0, XC - 5.02, XC - 3.28, Y + 2.45, Y + 2.54, 0, 0.13)
    for i, (t, h) in enumerate((('A RICORDO', 0.13), ('DELLA ALLUVIONE', 0.095), ('MCMLI', 0.13), ('SERRANIVERA', 0.1))):
        scritta_piatta(m, t, XC - 4.15, Y + 2.22 - i * 0.2, ZF + 0.096, h, '#1f1c18')
    for u in (-4.88, -3.42):
        for v in (1.52, 2.36):
            scatola(m, 'metallo', OTTONE, F0, XC + u - 0.022, XC + u + 0.022, Y + v, Y + v + 0.044, 0.09, 0.11)
    scatola(m, 'legno', LEGNO_S, F0, XC + 1.42, XC + 2.28, Y + 1.05, Y + 2.1, 0, 0.07)
    lastra_ap(m, 'liscio', '#6d6a55', F0, [(XC + 1.5, Y + 1.13), (XC + 2.2, Y + 1.13), (XC + 2.2, Y + 1.87), (XC + 1.5, Y + 1.87)], 0.078)
    scritta_piatta(m, 'AVVISI', XC + 1.85, Y + 1.93, ZF + 0.078, 0.11, '#e8e0c8')
    for u, v, w, h, c in ((1.55, 1.45, .26, .36, '#d9d4c4'), (1.86, 1.52, .28, .3, '#cfc6a8'), (1.6, 1.16, .3, .22, '#c9b9a0'), (1.98, 1.17, .17, .29, '#e2ddd0')):
        lastra_ap(m, 'liscio', c, F0, [(XC + u, Y + v), (XC + u + w, Y + v + .012), (XC + u + w - .01, Y + v + h), (XC + u + .01, Y + v + h - .012)], 0.085)
        for k in range(3):
            lastra_ap(m, 'liscio', '#4a463c', F0, [(XC + u + .03, Y + v + h - .07 - .05 * k), (XC + u + w - .04, Y + v + h - .07 - .05 * k),
                                                   (XC + u + w - .04, Y + v + h - .055 - .05 * k), (XC + u + .03, Y + v + h - .055 - .05 * k)], 0.092)
    xa, za = XC - 1.78, ZF + 0.3
    giro(m, 'cemento', CONCIO, xa, za, [(Y - 0.05, 0.19), (Y + 0.1, 0.17), (Y + 0.14, 0.07), (Y + 0.72, 0.055), (Y + 0.8, 0.09), (Y + 0.88, 0.22),
                                       (Y + 0.99, 0.26), (Y + 1.0, 0.205), (Y + 0.93, 0.17), (Y + 0.91, 0.001)], 12)
    m.add('vetro', '#3d5558', *prisma(xa, za, Y + 0.93, Y + 0.95, 0.172, 0.172, 12))

    # =============================================================== portico
    HS = Y + 2.4
    for s in (-1, 1):
        x = XC + s * 2.6
        z = ZF + 2.76
        t = G(x, z)
        scatola_x = lambda a, v0, v1, mat='intonaco', c=INTO, zz=z: m.add(mat, c, *caja(x - a, v0, zz - a, x + a, v1, zz + a))
        scatola_x(0.28, 0, t + 0.3, 'pietra', ZOCCOLO)
        scatola_x(0.25, t + 0.3, t + 0.4, 'cemento', CONCIO)
        scatola_x(0.2, t + 0.4, HS - 0.2)
        scatola_x(0.235, HS - 0.2, HS - 0.11, 'cemento', CONCIO)
        scatola_x(0.285, HS - 0.11, HS, 'cemento', CONCIO)
        scatola(m, 'intonaco', INTO, F0, x - 0.2, x + 0.2, t + 0.4, HS - 0.11, 0, 0.18)             # lesena contro la facciata
        scatola(m, 'pietra', ZOCCOLO, F0, x - 0.24, x + 0.24, 0, t + 0.4, 0.07, 0.23)
        scatola(m, 'cemento', CONCIO, F0, x - 0.27, x + 0.27, HS - 0.11, HS, 0, 0.26)
        # arco laterale tra facciata e pilastro
        FL = telaio((XC + s * 2.81, 0, 0), (0, 0, 1), (s, 0, 0))
        al = Arco(ZF + 1.33, None, HS, 1.1, n=10)
        faccia(m, 'intonaco', INTO, FL, ZF, ZF + 2.55, HS, Y + 4.55, [al], spess=0.42)
        intradosso(m, FL, al, 0.42)
        ghiera(m, 'intonaco', INTO2, FL, Arco(al.uc, HS, HS, 1.1, n=10), 0.14, 0.04, base=False)
    FA = telaio((0, 0, ZF + 2.97), (1, 0, 0), (0, 0, 1))
    arc = Arco(XC, None, HS, 2.39, n=20)
    timp = lambda x: Y + 4.55 + (2.81 - abs(x - XC)) * (1.0 / 2.81)
    faccia(m, 'intonaco', INTO, FA, XC - 2.81, XC + 2.81, HS, timp, [arc], spess=0.42, extra=[XC])
    intradosso(m, FA, arc, 0.42)
    ghiera(m, 'intonaco', INTO2, FA, Arco(XC, HS, HS, 2.39, n=20), 0.2, 0.07, base=False, tinta2='#bdb4a0')
    scatola(m, 'cemento', CONCIO, FA, XC - 0.14, XC + 0.14, HS + 2.33, HS + 2.74, 0.0, 0.15)
    for s in (-1, 1):       # timpano: cornice inclinata
        x0 = XC + s * 2.81
        q = [(x0, Y + 4.38), (XC, Y + 5.38), (XC, Y + 5.53), (x0, Y + 4.53)]
        poli(m, 'cemento', CONCIO, [FA(u, v, 0.12) for u, v in q], FA.n)
        poli(m, 'cemento', CONCIO, [FA(*q[0], 0), FA(*q[1], 0), FA(*q[1], 0.12), FA(*q[0], 0.12)], (0, -1, 0))
        falda_coppi(m, (XC + s * 3.05, Y + 4.66, ZF + 0.02), (XC + s * 3.05, Y + 4.66, ZF + 3.27), (XC, Y + 5.75, ZF + 0.02), (XC, Y + 5.75, ZF + 3.27), COPPI, seme=11 + s)
    m.add('tegole', '#a8684f', *tubo((XC, Y + 5.8, ZF + 0.02), (XC, Y + 5.8, ZF + 3.3), 0.09, 0.09, 8))
    # ali del portico: falde a una pendenza, pilastro esterno e architrave ad arco ribassato
    for s in (-1, 1):
        xo, xi = (XL + 0.15 if s < 0 else XR - 0.15), XC + s * 2.81
        xp, zp = xo - s * 0.18, ZF + 2.2
        t = G(xp, zp)
        for a, v0, v1, mat, c in ((0.24, 0, t + 0.3, 'pietra', ZOCCOLO), (0.17, t + 0.3, Y + 2.14, 'intonaco', INTO), (0.23, Y + 2.14, Y + 2.25, 'cemento', CONCIO)):
            m.add(mat, c, *caja(xp - a, v0, zp - a, xp + a, v1, zp + a))
        FW = telaio((0, 0, ZF + 2.38), (1, 0, 0), (0, 0, 1))
        a, b = sorted((xo, xi))
        ia, ib = sorted((xo - s * 0.36, xi))
        aw = Arco((ia + ib) / 2, None, Y + 2.25, (ib - ia) / 2 - 0.04, h=0.48, n=12)
        faccia(m, 'intonaco', INTO, FW, a, b, Y + 2.25, Y + 2.95, [aw], spess=0.36)
        intradosso(m, FW, aw, 0.36)
        ghiera(m, 'intonaco', INTO2, FW, Arco(aw.uc, Y + 2.25, Y + 2.25, aw.r, h=0.48, n=12), 0.1, 0.04, base=False)
        m.add('intonaco', INTO, *caja(xp - 0.16, Y + 2.57, ZF, xp + 0.16, Y + 2.94, ZF + 2.02))      # trave di testa
        xe = xo + s * 0.14
        falda_coppi(m, (xi + s * 0.01, Y + 3.08, ZF + 2.7), (xe, Y + 3.08, ZF + 2.7), (xi + s * 0.01, Y + 3.78, ZF + 0.02), (xe, Y + 3.78, ZF + 0.02), COPPI, seme=23 + s)

    # =============================================================== fianchi
    FR = telaio((XR, 0, 0), (0, 0, 1), (1, 0, 0))
    FS = telaio((XL, 0, 0), (0, 0, 1), (-1, 0, 0))
    zR = loc[4][1]
    for F, z0, finestre, tetto_y in ((FR, zR, (8.3, 4.1, -0.1, -4.3), 0), (FS, ZN, (8.3, 4.1, -0.1, -4.3, -8.4), 0)):
        fin = [Arco(zc, Y + 2.6, Y + 4.15, 0.47, n=10) for zc in finestre]
        faccia(m, 'pietra_muro', PIETRA_M, F, z0, ZF, 0, HN + 0.15, fin)
        zoccolo(F, z0, ZF + 0.07)
        pil = [(ZF - 0.45, ZF + 0.11), (z0, z0 + 0.45)] + [(z - 0.25, z + 0.25) for z in (10.4, 6.2, 2.0, -2.2, -6.4)]
        for a, b in pil:
            base = max(terra(F, a), terra(F, b)) + 1.0
            scatola(m, 'intonaco', INTO, F, a, b, base, HN - 0.3, 0, 0.11)
            scatola(m, 'cemento', CONCIO, F, a - 0.04, b + 0.04 if b < ZF else b + 0.06, HN - 0.3, HN - 0.08, 0, 0.16)
        listature(F, z0, ZF - 0.45, fin, pil)
        for a, b in zip(sorted(pil), sorted(pil)[1:]):
            fascia(m, 'intonaco', INTO, F, a[1], b[0], HN - 0.22, HN - 0.02, 0.06)
        for k, o in enumerate(fin):
            vetrata(F, o, 0.18, 0.07, ['#63262a', '#2c4060', '#6a4a1e'][k % 3])
    # parete obliqua dietro a destra e frontone posteriore della navata
    (xa, za), (xb, zb) = loc[3], loc[4]
    ln = math.hypot(xb - xa, zb - za)
    ux, uz = (xb - xa) / ln, (zb - za) / ln
    FO = telaio((xa, 0, za), (ux, 0, uz), (uz, 0, -ux))
    faccia(m, 'pietra_muro', PIETRA_M, FO, 0, ln, 0, lambda u: cima(xa + ux * u))
    zoccolo(FO, 0, ln)
    listature(FO, 0.05, ln - 0.05, tetto=lambda u: cima(xa + ux * u))
    FN = telaio((0, 0, ZN), (1, 0, 0), (0, 0, -1))
    oc = Tondo(XM, Y + 7.0, 0.42, 16)
    faccia(m, 'pietra_muro', PIETRA_M, FN, XL, X2, HP, cima, [oc])
    lastra_ap(m, 'vetro', '#1d2730', FN, strombo(m, 'intonaco', INTO, FN, oc, 0.16, 0.06), -0.16)
    ghiera(m, 'cemento', CONCIO, FN, oc, 0.13, 0.07)
    # presbiterio
    FPS = telaio((X2, 0, 0), (0, 0, 1), (1, 0, 0))
    FPB = telaio((0, 0, ZB), (1, 0, 0), (0, 0, -1))
    fs = Arco(-12.4, Y + 2.7, Y + 3.7, 0.36, n=8)
    faccia(m, 'pietra_muro', PIETRA_M, FPS, ZB, ZN, 0, HP + 0.15, [fs])
    vetrata(FPS, fs, 0.2, 0.08, '#2c4060')
    zoccolo(FPS, ZB - 0.07, ZN)
    listature(FPS, ZB + 0.05, ZN - 0.05, [fs], fino=HP)
    faccia(m, 'pietra_muro', PIETRA_M, FS, ZB + TW, ZN, 0, HP + 0.15)
    zoccolo(FS, ZB + TW, ZN)
    listature(FS, ZB + TW, ZN - 0.05, fino=HP)
    ocb = Tondo((XL + TW + X2) / 2, Y + 3.9, 0.4, 16)
    faccia(m, 'pietra_muro', PIETRA_M, FPB, XL + TW, X2, 0, cima_p, [ocb], extra=[XM])
    lastra_ap(m, 'vetro', '#1d2730', FPB, strombo(m, 'intonaco', INTO, FPB, ocb, 0.18, 0.07), -0.18)
    ghiera(m, 'cemento', CONCIO, FPB, ocb, 0.14, 0.08)
    for k in (0, 1):
        m.add('metallo', FERRO, *caja(ocb.uc - (0.012 if k else 0.34), ocb.vc - (0.34 if k else 0.012), ZB + 0.15 - 0.012 * k,
                                       ocb.uc + (0.012 if k else 0.34), ocb.vc + (0.34 if k else 0.012), ZB + 0.166 - 0.012 * k))
    zoccolo(FPB, XL + TW, X2 + 0.07)
    listature(FPB, XL + TW + 0.05, X2 - 0.05, [ocb], tetto=cima_p)
    for F, u, v0 in ((FPS, ZB + 0.22, Y + 1.0), (FPB, X2 - 0.22, Y + 1.0)):
        scatola(m, 'intonaco', INTO, F, u - 0.22, u + 0.22, terra(F, u) + 1.0, HP - 0.05, 0, 0.09)
    # porta di sagrestia sul lato destro del presbiterio
    zs_ = -13.1
    t = G(X2, zs_)
    scatola(m, 'cemento', CONCIO, FPS, zs_ - 0.6, zs_ + 0.6, t + 2.25, t + 2.45, 0, 0.17)
    for s in (-1, 1):
        scatola(m, 'cemento', CONCIO, FPS, zs_ + s * 0.55 - 0.08, zs_ + s * 0.55 + 0.08, 0, t + 2.25, 0, 0.14)
    scatola(m, 'legno', '#4a3426', FPS, zs_ - 0.47, zs_ + 0.47, 0, t + 2.25, 0, 0.1)
    for k in range(5):
        scatola(m, 'legno', '#55402d', FPS, zs_ - 0.45 + 0.182 * k, zs_ - 0.45 + 0.182 * k + 0.168, t + 0.16, t + 2.2, 0.1, 0.115)
    scatola(m, 'metallo', OTTONE, FPS, zs_ + 0.28, zs_ + 0.34, t + 1.05, t + 1.15, 0.115, 0.15)
    scatola(m, 'cemento', '#a8a08c', FPS, zs_ - 0.7, zs_ + 0.7, 0, t + 0.11, 0.07, 0.55)
    # croce di legno sul fondo
    xk = X2 - 1.0
    scatola(m, 'legno', LEGNO_S, FPB, xk - 0.05, xk + 0.05, Y + 1.9, Y + 3.3, 0.03, 0.09)
    scatola(m, 'legno', LEGNO_S, FPB, xk - 0.38, xk + 0.38, Y + 2.82, Y + 2.92, 0.09, 0.13)

    # =============================================================== tetti, grondaie, pluviali
    yg, yc = HN + 0.02, HN + 0.27 + MEZ * 0.5
    zf_, zn_ = ZF + 0.5, ZN - 0.4
    for s, x in ((-1, XL - 0.5), (1, XR + 0.5)):
        falda_coppi(m, (x, yg, zn_), (x, yg, zf_), (XC, yc, zn_), (XC, yc, zf_), COPPI, passo=0.3, tratto=0.7, seme=5 + s, spess=0.12)
        m.add('metallo', '#5d5b55', *tubo((x + s * 0.07, yg - 0.08, zn_), (x + s * 0.07, yg - 0.08, zf_), 0.075, 0.075, 8))
    m.add('tegole', '#9c6450', *tubo((XC, yc + 0.05, zn_), (XC, yc + 0.05, zf_), 0.12, 0.12, 8))
    for x, z, s in ((XL, ZF - 0.7, -1), (XR, ZF - 0.7, 1), (XR, zR + 0.75, 1), (XL, ZN + 0.75, -1)):
        t = G(x, z)
        px = x + s * 0.19
        for p0, p1 in (((x + s * 0.55, yg - 0.14, z), (px, yg - 0.55, z)), ((px, yg - 0.55, z), (px, t + 0.3, z)), ((px, t + 0.3, z), (px + s * 0.18, t + 0.1, z))):
            m.add('metallo', '#5d5b55', *tubo(p0, p1, 0.05, 0.05, 8))
        for v in (t + 1.4, t + 3.3, yg - 0.9):
            m.add('metallo', FERRO, *caja(px - 0.065, v, z - 0.065, px + 0.065, v + 0.05, z + 0.065))
    hl, hr = HP + 0.02, HP + 0.27 + (X2 - XL) / 4
    falda_coppi(m, (X2 + 0.42, hl, ZB - 0.42), (X2 + 0.42, hl, ZN - 0.02), (XM, hr, ZB - 0.42), (XM, hr, ZN - 0.02), COPPI, seme=41)
    falda_coppi(m, (XL - 0.42, hl, ZB + TW + 0.03), (XL - 0.42, hl, ZN - 0.02), (XM, hr, ZB + TW + 0.03), (XM, hr, ZN - 0.02), COPPI, seme=42)
    ym = HP + 0.27 + (TW + 0.02) * 0.5
    falda_coppi(m, (XL + TW + 0.02, ym, ZB - 0.42), (XL + TW + 0.02, ym, ZB + TW + 0.03), (XM, hr, ZB - 0.42), (XM, hr, ZB + TW + 0.03), COPPI, seme=43)
    m.add('tegole', '#9c6450', *tubo((XM, hr + 0.05, ZB - 0.42), (XM, hr + 0.05, ZN - 0.02), 0.1, 0.1, 8))
    m.add('metallo', '#5d5b55', *tubo((X2 + 0.49, hl - 0.08, ZB - 0.42), (X2 + 0.49, hl - 0.08, ZN - 0.02), 0.065, 0.065, 8))
    # croce di ferro in cima alla facciata
    scatola(m, 'cemento', CONCIO, F0, XC - 0.18, XC + 0.18, yc - 0.1, yc + 0.28, -0.2, 0.14)
    croce(m, XC, yc + 0.28, ZF - 0.03, 1.25)

    campanile(m, G, XL - 0.1, XL + TW, ZB - 0.1, ZB + TW, Y, rng, zoccolo, terra)

    # =============================================================== segni d'abbandono
    for F, u0, u1, v in ((F0, XL + 0.6, XL + 2.6, HN - 0.22), (F0, XR - 2.6, XR - 0.6, HN - 0.22), (FR, -8, 11, HN - 0.22), (FS, -9, 11, HN - 0.22)):
        for _ in range(int((u1 - u0) / 1.6) + 1):
            colatura(m, F, rng.uniform(u0, u1), v, rng.uniform(0.5, 1.5), rng.uniform(0.08, 0.22), '#8d8672', rng, 0.028)
    crepa(m, F0, [(XR - 0.9, Y + 1.15), (XR - 1.05, Y + 1.55), (XR - 0.82, Y + 1.9), (XR - 1.15, Y + 2.35), (XR - 1.1, Y + 2.7), (XR - 1.35, Y + 3.0)], 0.018, '#3a342a', 0.03)
    crepa(m, FR, [(6.9, Y + 4.9), (7.15, Y + 4.55), (7.05, Y + 4.1), (7.4, Y + 3.7)], 0.016, '#3a342a', 0.03)
    for F, u0, u1 in ((F0, XL, XC - 3.2), (F0, XC + 3.2, XR), (FR, zR, ZF), (FS, ZN, ZF), (FPB, XL + TW, X2), (FPS, ZB, ZN)):
        for _ in range(int((u1 - u0) / 0.8)):
            erbacce(m, F(rng.uniform(u0 + 0.2, u1 - 0.2), 0, rng.uniform(0.12, 0.22)), G, rng)
    for x, z in ((XR + 0.55, 3.0), (XL - 0.7, -1.5)):       # coppi caduti
        t = G(x, z)
        m.add('tegole', '#a8684f', *asta((x, t + 0.06, z), (x + 0.1, t + 0.07, z + 0.32), 0.055))
        m.add('tegole', '#9c6450', *asta((x - 0.14, t + 0.05, z + 0.1), (x - 0.27, t + 0.05, z + 0.2), 0.05))
    return m


def intradosso(m, F, o, spess, mat='intonaco', tinta=INTO2):
    """Sottarco di un arco passante (solo la curva)."""
    pts = o.profilo(0)[2:]
    for (ua, va), (ub, vb) in zip(pts, pts[1:]):
        u_, v_ = (ua + ub) / 2 - o.uc, (va + vb) / 2 - o.vi
        poli(m, mat, tinta, [F(ua, va, 0), F(ub, vb, 0), F(ub, vb, -spess), F(ua, va, -spess)], (-F.u[0] * u_, -v_, -F.u[2] * u_))


def croce(m, x, y, z, h):
    m.add('metallo', FERRO, *caja(x - 0.035, y, z - 0.035, x + 0.035, y + h, z + 0.035))
    for s in (-1, 1):
        m.add('metallo', FERRO, *caja(x + min(s * 0.035, s * 0.36), y + h * 0.62, z - 0.03, x + max(s * 0.035, s * 0.36), y + h * 0.62 + 0.065, z + 0.03))
        m.add('metallo', OTTONE, *esfera(x + s * 0.38, y + h * 0.62 + 0.032, z, 0.045, 0.045, 0.045, 6, 4))
    m.add('metallo', OTTONE, *esfera(x, y + h + 0.03, z, 0.055, 0.055, 0.055, 6, 4))


def erbacce(m, p, G, rng):
    """Ciuffo di 5 fili d'erba secca alla base di un muro."""
    x, z = p[0], p[2]
    y = G(x, z)
    col = rng.choice(['#55703a', '#6c7a40', '#7d7648'])
    for _ in range(5):
        dx, dz = rng.uniform(-0.1, 0.1), rng.uniform(-0.1, 0.1)
        m.add('erba', col, *prisma(x + dx, z + dz, y - 0.02, y + rng.uniform(0.1, 0.24), 0.018, 0.001, 3, rng.uniform(0, 3)))


def campanile(m, G, x0, x1, z0, z1, Y, rng, zoccolo, terra):
    cx, cz = (x0 + x1) / 2, (z0 + z1) / 2
    HF, HC = Y + 10.6, Y + 13.3
    lati = (telaio((0, 0, z1), (1, 0, 0), (0, 0, 1)), x0, x1, cx), (telaio((0, 0, z0), (1, 0, 0), (0, 0, -1)), x0, x1, cx), \
           (telaio((x0, 0, 0), (0, 0, 1), (-1, 0, 0)), z0, z1, cz), (telaio((x1, 0, 0), (0, 0, 1), (1, 0, 0)), z0, z1, cz)
    for k, (F, u0, u1, uc) in enumerate(lati):
        fer = [Arco(uc, Y + 4.4, Y + 5.2, 0.17, n=6), Arco(uc, Y + 7.0, Y + 7.8, 0.17, n=6)] if k != 3 else []
        faccia(m, 'intonaco', INTO, F, u0, u1, 0, HF, fer)
        zoccolo(F, u0 - (0.07 if k < 2 else 0), u1 + (0.07 if k < 2 else 0), h=1.2)
        for o in fer:
            lastra_ap(m, 'liscio', NERO, F, strombo(m, 'cemento', CONCIO, F, o, 0.2, 0.05), -0.2)
            ghiera(m, 'cemento', CONCIO, F, o, 0.09, 0.05, base=False)
            scatola(m, 'cemento', CONCIO, F, o.uc - 0.3, o.uc + 0.3, o.v0 - 0.08, o.v0, 0, 0.11)
        e = 0.12 if k < 2 else 0.0                 # le fasce davanti/dietro coprono gli angoli
        for v0, v1, sp in ((Y + 6.2, Y + 6.38, 0.08), (HF - 0.05, HF + 0.22, 0.14)):
            scatola(m, 'cemento', CONCIO, F, u0 - (sp if k < 2 else 0), u1 + (sp if k < 2 else 0), v0, v1, 0, sp)
        for s in (-1, 1):                          # lesene d'angolo
            a, b = (u0, u0 + 0.28) if s < 0 else (u1 - 0.28, u1)
            scatola(m, 'intonaco', INTO, F, a, b, Y + 6.38, HF - 0.05, 0, 0.05)
        colatura(m, F, uc + rng.uniform(-0.7, 0.7), Y + 6.2, rng.uniform(1.0, 2.2), 0.2, COLA, rng)
        colatura(m, F, uc + rng.uniform(-0.9, 0.9), HF - 0.05, rng.uniform(0.8, 1.6), 0.16, COLA, rng)
        # cella campanaria: arco passante su ogni lato
        cella = Arco(uc, Y + 11.15, Y + 12.2, 0.72, n=10)
        a, b = (u0, u1) if k < 2 else (u0 + 0.3, u1 - 0.3)
        faccia(m, 'intonaco', INTO, F, a, b, HF + 0.22, HC, [cella], spess=0.3)
        strombo(m, 'intonaco', INTO2, F, cella, 0.3, 0.0)
        ghiera(m, 'intonaco', INTO2, F, cella, 0.13, 0.05, base=False, tinta2='#bdb4a0')
        scatola(m, 'cemento', CONCIO, F, uc - 0.85, uc + 0.85, Y + 11.05, Y + 11.157, 0, 0.12)
        for i in range(7):                          # ringhiera
            u = uc - 0.6 + 0.2 * i
            m.add('metallo', FERRO, *asta(F(u, Y + 11.15, -0.12), F(u, Y + 11.75, -0.12), 0.012))
        m.add('metallo', FERRO, *asta(F(uc - 0.72, Y + 11.76, -0.12), F(uc + 0.72, Y + 11.76, -0.12), 0.022))
        scatola(m, 'cemento', CONCIO, F, u0 - (0.18 if k < 2 else 0), u1 + (0.18 if k < 2 else 0), HC, HC + 0.22, -0.02, 0.18)
    poli(m, 'cemento', '#77736a', [(x0, HF + 0.22, z0), (x1, HF + 0.22, z0), (x1, HF + 0.22, z1), (x0, HF + 0.22, z1)], (0, 1, 0))
    # campane con ceppo di legno e battaglio
    for dz, r, yb in ((0.0, 0.42, Y + 11.75),):
        m.add('legno', LEGNO_S, *caja(cx - 1.1, yb + 0.72, cz - 0.09, cx + 1.1, yb + 0.9, cz + 0.09))
        giro(m, 'metallo', '#6d5c30', cx, cz, [(yb, r), (yb + 0.07, r * 0.92), (yb + 0.2, r * 0.68), (yb + 0.48, r * 0.55), (yb + 0.62, r * 0.42), (yb + 0.66, 0.001)], 14)
        giro(m, 'metallo', '#3a3120', cx, cz, [(yb + 0.2, 0.001), (yb + 0.002, r * 0.86)], 14)
        m.add('metallo', '#6d5c30', *caja(cx - 0.07, yb + 0.64, cz - 0.07, cx + 0.07, yb + 0.72, cz + 0.07))
        m.add('metallo', FERRO, *asta((cx, yb + 0.3, cz), (cx + 0.05, yb - 0.1, cz), 0.022))
        m.add('metallo', FERRO, *esfera(cx + 0.05, yb - 0.13, cz, 0.07, 0.07, 0.07, 8, 4))
    m.add('tessuto', '#9a8c68', *asta((cx + 0.6, yb + 0.72, cz + 0.11), (cx + 0.66, Y + 11.2, cz + 0.2), 0.012))
    # tetto a piramide in coppi, palla, croce
    base, punta = HC + 0.22, HC + 2.0
    ang = [(x0 - 0.3, base, z0 - 0.3), (x1 + 0.3, base, z0 - 0.3), (x1 + 0.3, base, z1 + 0.3), (x0 - 0.3, base, z1 + 0.3)]
    top = (cx, punta, cz)
    for i in range(4):
        a, b = ang[i], ang[(i + 1) % 4]
        mx, mz = (a[0] + b[0]) / 2 - cx, (a[2] + b[2]) / 2 - cz
        poli(m, 'tegole', '#a8684f', [a, b, top], (mx, 1.0, mz))
        for k in range(1, 8):
            t = k / 8
            p = tuple(a[j] + (b[j] - a[j]) * t for j in range(3))
            f = 1 - abs(2 * t - 1)                   # la costola si ferma sullo spigolo
            q = tuple(p[j] + (top[j] - p[j]) * min(0.93, f) for j in range(3))
            m.add('tegole', '#b4735a', *asta((p[0], p[1] + 0.03, p[2]), (q[0], q[1] + 0.03, q[2]), 0.04))
        m.add('tegole', '#9c6450', *tubo(a, top, 0.08, 0.05, 6))
    poli(m, 'legno', '#5a4332', ang, (0, -1, 0))
    m.add('metallo', OTTONE, *esfera(cx, punta + 0.12, cz, 0.15, 0.15, 0.15, 10, 6))
    croce(m, cx, punta + 0.22, cz, 1.0)
    # parafulmine con la calata fino a terra
    m.add('metallo', '#8a8a84', *asta((cx + 0.3, punta - 0.45, cz), (cx + 0.3, punta + 2.1, cz), 0.012))
    px, pz = x0 - 0.06, z0 + 0.55
    cavo = [(cx + 0.3, punta - 0.3, cz), (x0 - 0.33, base + 0.02, pz), (x0 - 0.2, HC + 0.22, pz), (px, HC - 0.1, pz), (px, HF + 0.3, pz), (x0 - 0.17, HF + 0.22, pz),
            (x0 - 0.17, HF - 0.1, pz), (px, HF - 0.3, pz), (px, G(x0, pz) - 0.05, pz)]
    for a, b in zip(cavo, cavo[1:]):
        m.add('metallo', '#3a3a34', *tubo(a, b, 0.011, 0.011, 4))
    # orologio fermo alle 3 e 33, verso il sagrato e verso ponente
    for F, uc in ((lati[0][0], cx), (lati[2][0], cz)):
        v = Y + 9.0
        cerchio = lambda r, n=24: [(uc + r * math.cos(2 * math.pi * i / n), v + r * math.sin(2 * math.pi * i / n)) for i in range(n)]
        lastra_ap(m, 'liscio', '#ded9c8', F, cerchio(0.56), 0.04)
        ghiera(m, 'cemento', CONCIO, F, Tondo(uc, v, 0.56, 24), 0.12, 0.08)
        for i in range(12):
            g = i * math.pi / 6
            m.add('liscio', '#2a2a2a', *asta(F(uc + 0.4 * math.cos(g), v + 0.4 * math.sin(g), 0.048), F(uc + 0.5 * math.cos(g), v + 0.5 * math.sin(g), 0.048), 0.018 if i % 3 else 0.028))
        for ang_, ln, r in ((math.radians(90 - 3 * 30 - 33 * 0.5), 0.27, 0.028), (math.radians(90 - 33 * 6), 0.43, 0.018)):
            m.add('metallo', '#1c1c1c', *asta(F(uc, v, 0.07 + r * 0.3), F(uc + ln * math.cos(ang_), v + ln * math.sin(ang_), 0.07 + r * 0.3), r))
        m.add('metallo', OTTONE, *esfera(*F(uc, v, 0.085), 0.035, 0.035, 0.035, 8, 4))
