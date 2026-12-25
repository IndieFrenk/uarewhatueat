#!/usr/bin/env python3
"""Texture condivise nuove, sopra i modelli gia' generati. Il centro del paese (approvato) resta con le originali. Idempotente.

Uso: python texture_v6.py   (serve numpy + Pillow). Va rilanciato dopo aver rigenerato i modelli.
- interni, tavola, cucina, prodotti: tutto nuovo, i nomi base restano (SurfaceDetail.cs li riconosce).
- paese, centro compreso: texture nuove con nomi nuovi, le originali restano accanto per il centro.
Il materiale si chiama "<texture>_<rrggbb>": e' da li' (non da map_Kd) che ObjMaterialFix.cs sceglie la png.
"""
import colorsys
import json
import re
import zlib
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


def blocchi(seme, righe, lati, giunto, scuro, storto=0.018):
    """Corsi orizzontali di conci di lunghezza diversa (muratura o cubetti)."""
    r = np.random.default_rng(seme)
    wx = X + rumore(seme + 1, 16, 16) * storto + rumore(seme + 5, 7, 7) * storto
    wy = (Y + rumore(seme + 2, 16, 16) * storto + rumore(seme + 6, 5, 5) * storto * 1.5) % 1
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
    return blocchi(60, 7, (3, 7), 0.010, 0.55, 0.03)  # pietrame a corsi storti, non blocchetti


def selciato():
    return blocchi(70, 9, (6, 10), 0.009, 0.45)


def pietra_liscia():  # banchi e soglie: lastra levigata, grana e due venette
    a = 0.91 + rumore(80, 4, 4) * 0.1 + rumore(81, 96, 96) * 0.09
    vene = np.abs(rumore(82, 3, 3) + rumore(83, 11, 11) * 0.35) < 0.008
    return a - vene * 0.12


def intonaco():  # interni: macchie tenui
    return 0.97 + rumore(90, 9, 9) * 0.035 + rumore(91, 37, 37) * 0.03 + rumore(92, 128, 128) * 0.035


def calce():
    """Intonaco a calce degli esterni: un lato = 12 m, il fondo dell'immagine = terra."""
    global X, Y, N
    vecchi = X, Y, N
    N = 1024
    Y, X = np.mgrid[0:N, 0:N] / N
    h = (1 - Y) * 12  # metri da terra
    storto = rumore(100, 9, 9) * 0.05
    x0, y0 = X, Y
    X, Y = (x0 + storto) % 1, (y0 + rumore(101, 7, 7) * 0.05) % 1
    a = 0.9 + rumore(102, 3, 3) * 0.11 + rumore(103, 5, 4) * 0.07  # campiture larghe 3-6 m
    X, Y = x0, y0
    a += rumore(104, 40, 40) * 0.05 + rumore(105, 180, 180) * 0.07 + rumore(106, 512, 512) * 0.07  # grana di calce
    r = np.random.default_rng(107)
    # colature: partono dalle quote di davanzali e gronde e sfumano verso il basso
    for quota in (2.9, 3.9, 5.9, 6.9, 8.9):
        for _ in range(9):
            cx, largo, lungo = r.random(), r.uniform(0.02, 0.09), r.uniform(0.35, 1.5)
            giu = quota + r.uniform(-0.15, 0.15) - h
            dx = np.abs((x0 + rumore(108, 60, 14) * 0.006 - cx + .5) % 1 - .5) * 12
            a -= r.uniform(0.05, 0.13) * np.exp(-(dx / largo) ** 2) * np.clip(1 - giu / lungo, 0, 1) * (giu > 0)
    # rappezzi rari: calce rifatta, piu' chiara e liscia
    for _ in range(3):
        cx, cy = r.random(2)
        dx = np.abs((x0 - cx + .5) % 1 - .5) * 12 / r.uniform(0.3, 0.7)
        dy = np.abs((y0 - cy + .5) % 1 - .5) * 12 / r.uniform(0.2, 0.45)
        toppa = np.maximum(dx, dy) + rumore(109, 48, 48) * 0.7 < 1
        a = np.where(toppa, 0.985 + rumore(110, 300, 300) * 0.04, a)
    # umidita' che risale dallo zoccolo, bordo irregolare con alone
    bordo = 0.65 + rumore(111, 11, 1) * 0.8 + rumore(112, 47, 3) * 0.25
    a -= np.where(h < bordo, 0.13 + rumore(113, 90, 90) * 0.12, 0) + 0.07 * np.exp(-((h - bordo) / 0.05) ** 2)
    X, Y, N = vecchi
    return a


BASI = {'legno': castagno, 'metallo': metallo, 'pietra': pietra, 'selciato': selciato, 'intonaco': intonaco}
VARIANTI = {'legno_chiaro': chiaro, 'legno_verniciato': verniciato, 'legno_trave': trave, 'pietra_liscia': pietra_liscia}
# nelle cartelle miste il nome nuovo convive con l'originale
NUOVI = {'legno': 'legno_castagno', 'metallo': 'metallo_grana', 'pietra': 'pietra_conci', 'selciato': 'selciato_cubetti',
         'intonaco': 'intonaco_calce', 'intonaco_edif': 'intonaco_calce', 'intonaco_largo': 'intonaco_calce'}
FUNZIONI = {**{NUOVI[n]: f for n, f in BASI.items()}, 'intonaco_calce': calce, **VARIANTI}
RIPETIZIONE = 12.0  # metri di intonaco_calce
CENTRO = (-62, -100, 58, 14)  # x0, z0, x1, z1: approvato, non si tocca
TUTTE_NUOVE = ('interni', 'natale/tavola', 'natale/cucina', 'prodotti')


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


def mtl(p, dentro):
    """Sceglie la texture e rinomina il materiale di conseguenza. Restituisce {vecchio nome: nuovo}."""
    blocchi, nomi = {}, {}
    for blocco in re.split(r'(?m)^(?=newmtl )', p.read_text()):
        if not blocco.startswith('newmtl '):
            continue
        righe = blocco.strip().split('\n')
        vecchio = righe[0].split()[1]
        parti = re.match(r'(.+?)_([0-9a-fA-F]{6})(_e)?$', vecchio)
        kd = next(tuple(map(float, r.split()[1:4])) for r in righe if r.startswith('Kd '))
        h, s, v = colorsys.rgb_to_hsv(*kd)
        nuovo = vecchio
        for i, r in enumerate(righe):
            if dentro and r.startswith('Kd ') and s > 0.72:
                righe[i] = 'Kd {:.3f} {:.3f} {:.3f}'.format(*colorsys.hsv_to_rgb(h, 0.72, v))
            m = re.match(r'map_Kd ((?:\.\./)?texture/)(\w+)\.png', r)
            if not m or not parti:
                continue
            tex = m[2]
            if tex in ('legno', 'legno_castagno') or tex.startswith('legno_'):
                tex = variante_legno(kd)
            if dentro and tex in ('pietra', 'pietra_conci'):
                tex = 'pietra_liscia'
            if not dentro:
                tex = NUOVI.get(tex, tex)
            righe[i] = 'map_Kd {}{}.png'.format(m[1], tex)
            # nelle cartelle tutte nuove i nomi base restano quelli (piastrelle_muro, pietra_muro compresi)
            if tex != m[2] or tex in FUNZIONI and tex not in BASI:
                nuovo = '{}_{}{}'.format(tex, parti[2], parti[3] or '')
        nomi[vecchio] = nuovo
        righe[0] = 'newmtl ' + nuovo
        blocchi.setdefault(nuovo, '\n'.join(righe))
    testa = p.read_text().split('newmtl ')[0]
    p.write_text(testa + '\n'.join(blocchi.values()) + '\n', newline='\n')
    return nomi


def obj(p, nomi):
    """Aggiorna gli usemtl e, per la calce, ricalcola le UV dalla geometria (v = altezza da terra / 12 m)."""
    righe = p.read_text().split('\n')
    v, mat, nuove = [None], '', []
    vt = [None] + [r for r in righe if r.startswith('vt ')]
    sfasa = zlib.crc32(p.stem.replace('_l1', '').encode()) % 997 / 997
    for i, r in enumerate(righe):
        if r.startswith('v '):
            v.append(np.array(r.split()[1:4], float))
        elif r.startswith('usemtl '):
            mat = nomi.get(r[7:].strip(), r[7:].strip())
            righe[i] = 'usemtl ' + mat
        elif r.startswith('f ') and mat.startswith('intonaco_calce'):
            c = [x.split('/') for x in r.split()[1:]]
            q = [v[int(x[0])] for x in c]
            asse = int(np.argmax(np.abs(np.cross(q[1] - q[0], q[2] - q[0]))))
            for x, pt in zip(c, q):
                if asse == 1:  # piani orizzontali: a mezza altezza, lontano da umidita' e colature
                    uv = pt[0] / RIPETIZIONE, 0.4 + (pt[2] / RIPETIZIONE) % 0.05
                else:
                    uv = pt[2 if asse == 0 else 0] / RIPETIZIONE + sfasa, pt[1] / RIPETIZIONE
                riga = 'vt {:.4f} {:.4f}'.format(*uv)
                if vt[int(x[1])] != riga:  # gia' a posto: non si riaccoda (idempotenza)
                    nuove.append(riga)
                    x[1:2] = [str(len(vt) - 1 + len(nuove))]
            righe[i] = 'f ' + ' '.join('/'.join(x) for x in c)
    # tutte le vt prima della prima faccia, nello stesso ordine (indici invariati): una faccia che punta a una vt
    # definita piu' sotto viene letta male dagli importatori
    tutte = vt[1:] + nuove
    righe = [r for r in righe if not r.startswith('vt ')]
    prima = next((i for i, r in enumerate(righe) if r.startswith('f ')), len(righe))
    righe[prima:prima] = tutte
    p.write_text('\n'.join(righe), newline='\n')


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


def senza_muffa(p):
    """Toglie dagli edifici le toppe geometriche 'muffa': l'umidita' ora e' nella texture della calce."""
    righe, mat, fuori = p.read_text().split('\n'), '', []
    for r in righe:
        if r.startswith('usemtl '):
            mat = r[7:]
        if not (r.startswith('f ') and mat.startswith('muffa_')):
            fuori.append(r)
    if len(fuori) != len(righe):
        p.write_text('\n'.join(fuori), newline='\n')


def fuori_centro():
    """Nomi dei modelli di v5 posati solo fuori dal centro."""
    ris = RADICE / 'Assets' / 'Resources'
    dentro = lambda x, z: CENTRO[0] <= x <= CENTRO[2] and CENTRO[1] <= z <= CENTRO[3]
    dati = json.loads((ris / 'canolo_nuova.json').read_text(encoding='utf-8'))
    si, no = set(), set()
    for e in dati['arredo'] + dati['case']:
        (no if dentro(e['x'], e['z']) else si).update(m.split('/')[-1] for m in e['m'].split('|'))
    vecchi = json.loads((ris / 'Models/v5/canolo/edifici.json').read_text(encoding='utf-8'))['edifici']
    si.update('b{}'.format(e['id']) for e in vecchi if not dentro(e['cx'], e['cz']))
    return si - no


def main(tutto=True, cartelle=CARTELLE):
    """tutto=True (approvato da Francesco): nuove anche in centro; per tornare indietro design/confronti/centro_texture/LEGGIMI.md."""
    fuori = fuori_centro()
    fatte = {}
    # la luminosita' media di riferimento viene sempre dall'originale
    originali = RADICE / 'design' / 'modelli-3d' / 'obj_v4' / 'texture'
    riferimento = {NUOVI[n]: originali / (n + '.png') for n in BASI}
    riferimento.update({n: originali / (n.split('_')[0] + '.png') for n in VARIANTI})
    for base in cartelle:
        cartella = base / ('obj_v5' if (base / 'obj_v5').exists() else 'v5')
        for p in sorted(cartella.rglob('*.mtl')):
            rel = p.parent.relative_to(cartella).as_posix()
            nuova = rel in TUTTE_NUOVE
            edificio = rel == 'nuova/edifici'  # il generatore fa solo quelli fuori dal centro
            paese = rel in ('nuova', 'nuova/edifici', 'nuova/luoghi', 'canolo')
            if not (nuova or paese and (tutto or edificio or p.stem.replace('_l1', '') in fuori)):
                continue
            nomi = mtl(p, nuova)
            modello = p.with_suffix('.obj')
            obj(modello, nomi)
            if edificio or rel == 'canolo':
                senza_muffa(modello)
            if nuova:
                venatura_dritta(modello)
        for t in sorted(cartella.rglob('texture')):
            rel = t.parent.relative_to(cartella).as_posix()
            if rel in TUTTE_NUOVE:
                lista = {**BASI, **VARIANTI}
            elif rel in ('nuova', 'nuova/edifici', 'nuova/luoghi', 'canolo'):
                lista = FUNZIONI
            else:
                continue
            for n, f in lista.items():
                ref = riferimento.get(n, originali / (n + '.png'))
                if n not in fatte:
                    fatte[n] = immagine(f, ref)
                fatte[n].save(t / (n + '.png'))


if __name__ == '__main__':
    main()
