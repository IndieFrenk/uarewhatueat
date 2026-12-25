#!/usr/bin/env python3
"""Texture condivise rifatte + varianti (legni, pietre), sopra i modelli gia' generati. Idempotente.

Uso: python texture_v6.py   (serve numpy + Pillow). Va rilanciato dopo aver rigenerato i modelli:
riscrive le png, cambia map_Kd nei .mtl per variante e raddrizza la venatura (vt) nei .obj.
"""
import colorsys
import re
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

RADICE = Path(__file__).resolve().parents[3]
CARTELLE = [RADICE / 'design' / 'modelli-3d', RADICE / 'Assets' / 'Resources' / 'Models']
N = 256
Y, X = np.mgrid[0:N, 0:N] / N


def rumore(seme, fx, fy):
    """Rumore a valori, ripetibile ai bordi; fx/fy = celle per lato."""
    g = np.random.default_rng(seme).random((fy, fx))
    x, y = X * fx, Y * fy
    x0, y0 = x.astype(int), y.astype(int)
    tx, ty = x - x0, y - y0
    tx, ty = tx * tx * (3 - 2 * tx), ty * ty * (3 - 2 * ty)
    a = lambda j, i: g[j % fy, i % fx]
    return ((a(y0, x0) * (1 - tx) + a(y0, x0 + 1) * tx) * (1 - ty)
            + (a(y0 + 1, x0) * (1 - tx) + a(y0 + 1, x0 + 1) * tx) * ty) - 0.5


def venatura(seme, fitta, forza):
    # fibre lungo la verticale dell'immagine, appena storte
    d = rumore(seme, 3, 2) * 0.03
    g = np.random.default_rng(seme + 1).random(fitta) - 0.5
    u = (X + d) * fitta
    i = u.astype(int)
    t = u - i
    return forza * (g[i % fitta] * (1 - t) + g[(i + 1) % fitta] * t) * (1 + rumore(seme + 2, 8, 3))


def nodi(a, seme, quanti):
    r = np.random.default_rng(seme)
    for cx, cy in r.random((quanti, 2)):
        d = np.hypot(((X - cx + .5) % 1 - .5) * 2.6, (Y - cy + .5) % 1 - .5)
        a -= 0.28 * np.exp(-(d / 0.028) ** 2) + 0.07 * np.exp(-((d - 0.055) / 0.012) ** 2)
    return a


def assi(seme, quante):
    k = (X * quante).astype(int) % quante
    tono = np.random.default_rng(seme).random(quante)[k] - 0.5
    fuga = ((X * quante) % 1 < 0.035).astype(float)
    return tono, fuga


def castagno():
    tono, fuga = assi(3, 5)
    a = 0.86 + tono * 0.14 + venatura(10, 64, 0.20) + venatura(14, 17, 0.08) + rumore(11, 64, 64) * 0.04
    return nodi(a, 5, 4) - fuga * 0.5


def chiaro():  # abete/compensato: figura larga e tenue, senza fughe
    return nodi(0.93 + venatura(20, 29, 0.11) + venatura(23, 90, 0.05) + rumore(21, 4, 2) * 0.07, 6, 2)


def verniciato():  # abete sotto la vernice: pennellate, qualche scrostatura
    tono, fuga = assi(4, 4)
    a = 0.93 + tono * 0.05 + venatura(30, 80, 0.07) + rumore(31, 5, 5) * 0.08 - fuga * 0.25
    scrosta = (rumore(32, 28, 14) + rumore(33, 7, 7) * 0.8) > 0.55
    return np.where(scrosta, a * 0.74, a)


def trave():  # vecchia, spaccature da ritiro, nessuna fuga
    a = 0.84 + rumore(40, 6, 4) * 0.16 + venatura(41, 40, 0.14) + rumore(43, 90, 30) * 0.08
    crepe = (np.abs(rumore(44, 22, 3)) < 0.014) & (rumore(45, 5, 6) > 0.05)
    return a - crepe * 0.42


def metallo():  # nessuna venatura: grana fine, aloni, pochi graffi
    a = 0.92 + rumore(50, 128, 128) * 0.05 + rumore(51, 5, 5) * 0.09 + rumore(52, 17, 17) * 0.04
    im = Image.fromarray(np.zeros((N, N), np.uint8))
    d, r = ImageDraw.Draw(im), np.random.default_rng(53)
    for _ in range(14):
        x, y = r.integers(20, N - 40, 2)
        d.line([(x, y), (x + r.integers(-18, 18), y + r.integers(-18, 18))], fill=1)
    return a + np.asarray(im) * 0.07


def blocchi(seme, righe, lati, giunto, scuro):
    """Corsi orizzontali di conci di lunghezza diversa (muratura o cubetti)."""
    r = np.random.default_rng(seme)
    wx = X + rumore(seme + 1, 16, 16) * 0.018
    wy = (Y + rumore(seme + 2, 16, 16) * 0.018) % 1
    k = (wy * righe).astype(int)
    a = np.zeros_like(X)
    for j in range(righe):
        n = int(r.integers(*lati))
        tagli = np.sort((np.arange(n) + r.random(n) * 0.5) / n)
        toni = r.random(n) * 0.2 + 0.78
        u = wx % 1
        i = (np.searchsorted(tagli, u) - 1) % n
        vicino = np.min(np.abs((u[..., None] - tagli + .5) % 1 - .5), axis=-1)
        f = (wy * righe) % 1
        g = (vicino < giunto) | (np.minimum(f, 1 - f) < giunto * righe)
        a = np.where(k == j, np.where(g, scuro, toni[i]), a)
    return a + rumore(seme + 3, 48, 48) * 0.1 + rumore(seme + 4, 128, 128) * 0.06


def pietra():
    return blocchi(60, 5, (2, 5), 0.008, 0.58)


def selciato():
    return blocchi(70, 9, (6, 10), 0.009, 0.45)


def pietra_liscia():  # banchi e soglie: lastra levigata, grana e due venette
    a = 0.91 + rumore(80, 4, 4) * 0.1 + rumore(81, 96, 96) * 0.09
    vene = np.abs(rumore(82, 3, 3) + rumore(83, 11, 11) * 0.35) < 0.008
    return a - vene * 0.12


def intonaco():  # macchie tenui: la ripetizione non deve leggersi
    return 0.97 + rumore(90, 9, 9) * 0.035 + rumore(91, 37, 37) * 0.03 + rumore(92, 128, 128) * 0.035


BASI = {'legno': castagno, 'metallo': metallo, 'pietra': pietra, 'selciato': selciato, 'intonaco': intonaco}
VARIANTI = {'legno': {'legno_chiaro': chiaro, 'legno_verniciato': verniciato, 'legno_trave': trave},
            'pietra': {'pietra_liscia': pietra_liscia}}


def immagine(f, vecchia):
    a = f()
    # stessa luminosita' media della vecchia: le tinte (approvate in centro) non si spostano
    m = np.asarray(Image.open(vecchia).convert('L'), float).mean() / 255
    a = np.clip(a * (m / a.mean()), 0, 1)
    rgb = np.stack([a, a * 0.995, a * 0.98], -1)
    return Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).convert('RGBA')


def variante_legno(kd):
    h, s, v = colorsys.rgb_to_hsv(*kd)
    if s > 0.22 and not 0.035 < h < 0.13:
        return 'legno_verniciato'
    if v < 0.27:
        return 'legno_trave'
    return 'legno_chiaro' if v > 0.6 else 'legno'


def mtl(p):
    """Sceglie la variante dal colore; in interni e Natale toglie anche i colori troppo saturi."""
    dentro = bool({'interni', 'natale', 'tavola', 'cucina'} & set(p.parts))
    out, kd = [], (0, 0, 0)
    for riga in p.read_text().split('\n'):
        if riga.startswith('Kd '):
            kd = tuple(float(x) for x in riga.split()[1:4])
            h, s, v = colorsys.rgb_to_hsv(*kd)
            if dentro and s > 0.72:
                riga = 'Kd {:.3f} {:.3f} {:.3f}'.format(*colorsys.hsv_to_rgb(h, 0.72, v))
        elif re.match(r'map_Kd texture/legno(_\w+)?\.png', riga):
            riga = 'map_Kd texture/{}.png'.format(variante_legno(kd))
        elif dentro and riga.startswith('map_Kd texture/pietra'):
            riga = 'map_Kd texture/pietra_liscia.png'
        out.append(riga)
    p.write_text('\n'.join(out), newline='\n')


def venatura_dritta(p):
    """Le fibre seguono il lato lungo del pezzo: scambia u e v dove il lato lungo cade su u (travi, ripiani)."""
    righe = p.read_text().split('\n')
    v = [None]
    vt = [None]  # indice di riga
    pezzi, legno = [], False
    for i, r in enumerate(righe):
        if r.startswith('v '):
            v.append(np.array(r.split()[1:4], float))
        elif r.startswith('vt '):
            vt.append(i)
        elif r.startswith('o '):
            pezzi.append([False, []])
        elif r.startswith('usemtl ') and pezzi:
            pezzi[-1][0] = r.startswith('usemtl legno')
        elif r.startswith('f ') and pezzi:
            pezzi[-1][1].append([tuple(int(x) if x else 0 for x in c.split('/')[:2]) for c in r.split()[1:]])
    scambia = set()
    for legno, facce in pezzi:
        if not legno or not facce:
            continue
        q = np.array([v[c[0]] for f in facce for c in f])
        lungo = int(np.argmax(q.max(0) - q.min(0)))
        for f in facce:
            if len(f[0]) < 2 or not f[0][1]:
                continue
            a, b, c = (v[x[0]] for x in f[:3])
            asse = int(np.argmax(np.abs(np.cross(b - a, c - a))))
            piano = [k for k in range(3) if k != asse]
            if lungo not in piano:
                continue
            uv = np.array([righe[vt[x[1]]].split()[1:3] for x in f], float)
            pos = np.array([v[x[0]][lungo] for x in f])
            du, dp = uv - uv[0], pos - pos[0]
            # quale colonna uv segue il lato lungo?
            err = [np.ptp(np.abs(du[:, k]) - np.abs(dp) * (np.abs(du[:, k]).max() / max(np.abs(dp).max(), 1e-9)))
                   for k in (0, 1)]
            if np.ptp(dp) > 1e-6 and err[0] < err[1] - 1e-6:
                scambia.update(x[1] for x in f)
    for j in scambia:
        _, a, b = righe[vt[j]].split()[:3]
        righe[vt[j]] = 'vt {} {}'.format(b, a)
    if scambia:
        p.write_text('\n'.join(righe), newline='\n')
    return len(scambia)


def main():
    fatte = {}
    for base in CARTELLE:
        for t in sorted(base.rglob('texture')):
            # v5 e' quella in gioco; le versioni vecchie restano com'erano
            if not {'v5', 'obj_v5'} & set(t.parts):
                continue
            for nome, f in BASI.items():
                p = t / (nome + '.png')
                if not p.exists():
                    continue
                for n, g in [(nome, f), *VARIANTI.get(nome, {}).items()]:
                    if n not in fatte:
                        fatte[n] = immagine(g, p)
                    fatte[n].save(t / (n + '.png'))
        obj = [p for p in base.rglob('*.obj') if {'v5', 'obj_v5'} & set(p.parts)]
        for p in base.rglob('*.mtl'):
            if {'v5', 'obj_v5'} & set(p.parts):
                mtl(p)
        print(base.name, 'vt raddrizzate:', sum(venatura_dritta(p) for p in obj), 'in', len(obj), 'obj')


if __name__ == '__main__':
    main()
