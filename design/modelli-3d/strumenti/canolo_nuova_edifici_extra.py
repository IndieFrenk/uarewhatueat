#!/usr/bin/env python3
"""Dodici modelli in piu' per infittire il paese: case strette, case in pietra, garage, legnaia, rovina, scala esterna, case abbandonate.
Stesso generatore e stile di canolo_nuova_edifici.py (costruisci), con le aggiunte sopra. Niente numeri civici (nessun doppione per via).

Uso: uv run --python 3.13 --with pillow canolo_nuova_edifici_extra.py
  -> obj_v5/nuova/edifici/e*.obj,.mtl (+ _l1) e extra.json, copiati in Assets/Resources/Models/v5/nuova/edifici (con i .meta).
Frame del modello Python: fronte +z, x lungo il fronte, pivot al centro della sagoma a quota 0 (in Unity: fronte -z)."""
import json
import math
import random
import shutil
import uuid

import canolo_nuova_edifici as ce
from geo import MI, REG, Mod, caja, conta_tri, tubo

PIETRE = ['#85807a', '#9a9484', '#b8b2a0']
ASSE = '#4a3326'
_finestra, _porta = ce.sm_finestra, ce.sm_porta
VUOTO = Mod('nc_vuoto')
ce.sm_civico = lambda testo: VUOTO


def copia(src, nome):
    m = Mod(nome)
    for k, (v, t) in src.parti.items():
        m.parti[k] = [list(v), list(t)]
    return m


def asse(m, x0, y0, x1, y1, z, s=0.07):
    """Asse di legno inchiodata (barra da (x0,y0) a (x1,y1) davanti al muro)."""
    m.add('legno', ASSE, *tubo((x0, y0, z), (x1, y1, z), s, s, 4))


def finestra_sbarrata(w, h, pers, telaio, luce, e, chiusa, det, tenda=None):
    n = 'nfa_%d_%d_%d_%s' % (w * 100, h * 100, det, (pers or 'x').strip('#'))
    if n in REG:
        return REG[n]
    m = copia(_finestra(w, h, pers, telaio, '#14181b', 0, bool(pers), det), n)
    asse(m, -w / 2 - 0.15, h * 0.2, w / 2 + 0.15, h * 0.75, 0.14)
    if det < 3:
        asse(m, -w / 2 - 0.15, h * 0.7, w / 2 + 0.15, h * 0.35, 0.16)
    return m


def porta_sbarrata(kind, tinta, det):
    if kind == 'serranda':
        return _porta(kind, tinta, det)
    n = 'npa_%s_%s_%d' % (kind, tinta.strip('#'), det)
    if n in REG:
        return REG[n]
    m = copia(_porta(kind, tinta, det), n)
    for y0, y1 in ((0.5, 0.75), (1.35, 1.15), (1.7, 1.95)):
        asse(m, -0.68, y0, 0.68, y1, 0.14)
    return m


def casa(nome, w, d, piani, det, tipo='casa', colore=None, abbandonata=False, seed=1):
    """Una casa del generatore su sagoma rettangolare w x d. Restituisce (Mod, h, ingressi)."""
    pts = [(-w / 2, -d / 2), (w / 2, -d / 2), (w / 2, d / 2), (-w / 2, d / 2)]
    f = dict(idx=0, osm=0, pts=pts, seed=seed, tags={})
    P = ce.Padre(f)
    P.tipo, P.piani, P.n_tot, P.acceso = tipo, piani, 1, False
    if colore or abbandonata:
        u = P.unita_g(0)
        if colore:
            u['nm'], u['col'], u['band'] = 'x', colore, ce.scuro(colore, 0.92)
        if abbandonata:
            u.update(bal=False, pens=False, kind='legno', tenda=None)

    class Strade:
        strade = [(x * 0.5, d / 2 + 3) for x in range(-40, 41)]

        def occupato(self, pt, esclusi):
            return False

    ce.sm_finestra = finestra_sbarrata if abbandonata else _finestra
    ce.sm_porta = porta_sbarrata if abbandonata else _porta
    m, h, info = ce.costruisci(P, dict(id=nome, pts=pts, u0=0, k=1), det, Strade())
    ce.sm_finestra, ce.sm_porta = _finestra, _porta
    assert abs(info['th']) < 1e-6 and abs(info['cx']) < 1e-6, (nome, info['th'])
    return m, h, ([] if abbandonata else info['ingressi'])


def pietre(m, x0, x1, y1, z, det, seed=5):
    """Bozze di pietra in rilievo sul fronte, a corsi sfalsati; lasciano liberi i vani (mai davanti alle aperture: sporgono 2 cm)."""
    r = random.Random(seed)
    passo = 0.34 if det < 3 else 0.8
    y = 0.8
    while y < y1 - passo:
        x = x0 + r.uniform(0, 0.3)
        while x < x1 - 0.25:
            larg = min(r.uniform(0.3, 0.7), x1 - x)
            if r.random() < (0.45 if det < 3 else 0.3):
                m.add('pietra', r.choice(PIETRE), *caja(x, y, z, x + larg - 0.04, y + passo - 0.06, z + 0.014))
            x += larg
        y += passo


def in_pietra(m):
    """Intonaco -> pietra a vista (le mura diventano di pietra grigia)."""
    nuove = {}
    for (mat, tinta, e, tag), (v, t) in m.parti.items():
        if mat in (MI['intonaco_edif'], MI['intonaco']):
            mat, tinta = MI['pietra'], '#85807a'
        d = nuove.setdefault((mat, tinta, e, tag), [[], []])
        off = len(d[0])
        d[0].extend(v)
        d[1].extend(tuple(i + off for i in tri) for tri in t)
    m.parti = nuove


def scala_esterna(m, w, d, det):
    """Scala in pietra addossata al fronte, pianerottolo con ringhiera e porta al primo piano."""
    z0, z1 = d / 2, d / 2 + 1.1
    n = 16
    x = -w / 2 + 0.2
    for i in range(n):
        m.add('pietra', '#9a9484', *caja(x + i * 0.27, -1.0 if i == 0 else 0.0, z0, x + (i + 1) * 0.27, (i + 1) * 3.0 / n, z1))
    xa = x + n * 0.27
    xb = xa + 1.5
    m.add('pietra', '#b8b2a0', *caja(xa, 2.82, z0, xb, 3.0, z1))
    m.add('pietra', '#85807a', *caja(xb - 0.25, -1.0, z1 - 0.25, xb, 2.82, z1))
    m.ins(_porta('legno', '#4a3326', det), xa + 0.75, 3.0, z0 + 0.02)
    for i in range(n + 1 if det < 3 else 3):
        px = x + i * (0.27 if det < 3 else 2.0)
        base = min(n, (px - x) / 0.27) * 3.0 / n
        if det < 3:
            m.add('metallo', '#1c1c1e', *tubo((px, base, z1 - 0.04), (px, base + 0.95, z1 - 0.04), 0.014, 0.014, 4))
    m.add('metallo', '#1c1c1e', *tubo((x, 0.95, z1 - 0.04), (xa, 3.95, z1 - 0.04), 0.025, 0.025, 4))
    m.add('metallo', '#1c1c1e', *tubo((xa, 3.95, z1 - 0.04), (xb, 3.95, z1 - 0.04), 0.025, 0.025, 4))
    for px in (xa + 0.5, xa + 1.0, xb):
        m.add('metallo', '#1c1c1e', *tubo((px, 3.0, z1 - 0.04), (px, 3.95, z1 - 0.04), 0.014, 0.014, 4))


def rovina(nome, w, d, det):
    """Casa crollata: muri sbrecciati a corsi, vani vuoti, travi cadute, macerie ed erbacce. Niente tetto."""
    r = random.Random(77)
    m = Mod(nome)
    passo = 0.5 if det < 3 else 1.3
    for ax, fisso, lung, alto in (('x', d / 2, w, 3.4), ('x', -d / 2, w, 5.2), ('z', -w / 2, d, 4.6), ('z', w / 2, d, 2.4)):
        n = max(3, round(lung / passo))
        a = -lung / 2
        h = alto
        for i in range(n):
            b = a + lung / n
            h = max(0.9, min(alto + 0.6, h + r.uniform(-0.8, 0.7)))
            vano = ax == 'x' and fisso > 0 and (abs((a + b) / 2) < 0.6 or abs(abs((a + b) / 2) - w * 0.32) < 0.45)
            parti = []
            if vano:
                porta = abs((a + b) / 2) < 0.6
                parti = [(-1.0, 0.0 if porta else 1.1)] + ([(2.3, h)] if h > 2.4 else [])
            else:
                parti = [(-1.0, h)]
            for y0, y1 in parti:
                t = 0.35
                m.add('pietra', PIETRE[0], *(caja(a, y0, fisso - t / 2, b, y1, fisso + t / 2) if ax == 'x' else caja(fisso - t / 2, y0, a, fisso + t / 2, y1, b)))
            if det < 3:   # bozze sporgenti e intonaco rimasto
                for _ in range(3):
                    s, y = r.uniform(a, b - 0.3), r.uniform(0.2, max(0.3, h - 0.3))
                    if vano and y > 0.9:
                        continue
                    fuori = fisso + (0.175 if fisso > 0 else -0.175)
                    q = (s, y, fuori - 0.03, s + 0.28, y + 0.2, fuori + 0.03) if ax == 'x' else (fuori - 0.03, y, s, fuori + 0.03, y + 0.2, s + 0.28)
                    m.add('pietra', r.choice(PIETRE), *caja(*q))
                if r.random() < 0.3 and not vano and h > 2:
                    fuori = fisso + (0.18 if fisso > 0 else -0.18)
                    q = (a, 0.8, fuori - 0.008, b, h * 0.7, fuori + 0.008) if ax == 'x' else (fuori - 0.008, 0.8, a, fuori + 0.008, h * 0.7, b)
                    m.add('intonaco_edif', '#aaa79b', *caja(*q))
            a = b
    for k in range(3):   # travi cadute
        x = -w / 2 + 1.0 + k * (w - 2) / 2
        m.add('legno', '#2a1d16', *tubo((x, 2.6 - k * 0.5, -d / 2 + 0.2), (x + r.uniform(-0.8, 0.8), 0.1, d / 2 - 1.2), 0.09, 0.09, 5))
    for _ in range(60 if det < 3 else 12):   # macerie
        x, z, s = r.uniform(-w / 2 + 0.3, w / 2 - 0.3), r.uniform(-d / 2 + 0.3, d / 2 - 0.3), r.uniform(0.12, 0.42)
        mat, col = r.choice([('pietra', '#85807a'), ('pietra', '#9a9484'), ('tegole', '#94472f'), ('mattone', '#a35d46')])
        m.add(mat, col, *caja(x - s / 2, -0.1, z - s / 2, x + s / 2, s * r.uniform(0.5, 1.2), z + s / 2))
    if det < 3:
        for _ in range(40):   # erbacce
            x, z = r.uniform(-w / 2, w / 2), r.uniform(-d / 2, d / 2)
            for j in range(4):
                m.add('tessuto', '#4f5e2e', *tubo((x, 0, z), (x + r.uniform(-0.3, 0.3), r.uniform(0.3, 0.8), z + r.uniform(-0.3, 0.3)), 0.02, 0.002, 3))
    return m, 5.2, []


def legnaia(nome, w, d, det):
    """Tettoia di legno su quattro pali, coppi, assito sul retro e cataste di tronchi."""
    r = random.Random(9)
    m = Mod(nome)
    for x in (-w / 2 + 0.1, w / 2 - 0.1):
        for z, h in ((-d / 2 + 0.1, 2.1), (d / 2 - 0.1, 2.5)):
            m.add('legno', '#4a3326', *caja(x - 0.07, -1.0, z - 0.07, x + 0.07, h, z + 0.07))
    m.add('tegole', '#94472f', *ce.falda(-w / 2 - 0.2, w / 2 + 0.2, -d / 2 - 0.2, d / 2 + 0.2, 2.2, 2.68, 0.1))
    if det < 3:
        k = -w / 2 - 0.1
        while k < w / 2:
            m.add('tegole', r.choice(ce.COPPI), *tubo((k + 0.1, 2.22, -d / 2 - 0.2), (k + 0.1, 2.7, d / 2 + 0.2), 0.035, 0.035, 4))
            k += 0.24
    x = -w / 2
    while x < w / 2 - 0.05:   # assito posteriore
        m.add('legno', r.choice(['#4a3326', '#5a3d2b', '#2a1d16']), *caja(x, -1.0, -d / 2, x + 0.19, r.uniform(1.8, 2.1), -d / 2 + 0.04))
        x += 0.2
    raggio = 0.14 if det < 3 else 0.3
    righe = 6 if det < 3 else 3
    for j in range(righe):
        x = -w / 2 + 0.3 + (j % 2) * raggio
        while x < w / 2 - 0.3 - raggio * j * 0.4:
            y = raggio + j * raggio * 1.75
            m.add('legno', r.choice(['#704c35', '#5a3d2b', '#4a3326']), *tubo((x, y, -d / 2 + 0.1), (x, y, r.uniform(-0.05, 0.15)), raggio, raggio, 5))
            x += raggio * 2.05
    return m, 2.8, []


# id, w (fronte), d, piani, extra
MODELLI = [
    ('e01', 5.0, 8.0, 2, dict(colore='#d6bd74', seed=11)),
    ('e02', 4.6, 8.0, 3, dict(colore='#d29582', seed=12)),
    ('e03', 5.6, 9.0, 3, dict(colore='#d8d2c2', seed=13)),
    ('e04', 7.0, 8.0, 2, dict(pietra=True, seed=14)),
    ('e05', 8.0, 7.0, 1, dict(pietra=True, seed=15)),
    ('e06', 6.0, 6.0, 1, dict(tipo='baracca', colore='#aaa79b', seed=16)),
    ('e07', 7.0, 8.0, 1, dict(rovina=True)),
    ('e08', 9.0, 7.5, 2, dict(scala=True, colore='#cdae6c', seed=18)),
    ('e09', 4.0, 2.6, 1, dict(legnaia=True)),
    ('e10', 6.5, 8.0, 2, dict(abbandonata=True, colore='#aaa79b', seed=20)),
    ('e11', 5.0, 9.0, 3, dict(abbandonata=True, colore='#a85a4a', seed=21)),
    ('e12', 9.5, 7.0, 1, dict(colore='#c99a8e', seed=22)),
]


def genera(nome, w, d, piani, det, o):
    if o.get('rovina'):
        m, h, ing = rovina(nome + ('_l1' if det == 3 else ''), w, d, det)
    elif o.get('legnaia'):
        m, h, ing = legnaia(nome + ('_l1' if det == 3 else ''), w, d, det)
    else:
        m, h, ing = casa(nome, w, d, piani, det, o.get('tipo', 'casa'), o.get('colore'), o.get('abbandonata', False), o.get('seed', 1))
        if o.get('pietra'):
            in_pietra(m)
            pietre(m, -w / 2, w / 2, 3.0 * piani, d / 2, det)
        if o.get('scala'):
            scala_esterna(m, w, d, det)
    return m, h, ing


def main():
    ce.USCITA.mkdir(parents=True, exist_ok=True)
    ce.texture_intonaco_largo()
    elenco, usate = [], set()
    for nome, w, d, piani, o in MODELLI:
        tris = []
        for det in (0, 3):
            m, h, ing = genera(nome, w, d, piani, det, o)
            tris.append(conta_tri(m.nome))
            ce.snap_palette()
            file = nome + ('_l1' if det == 3 else '')
            ce.c5.scrivi(m.nome, ce.USCITA, ce.ROT, dec=3)
            if m.nome != file:
                for est in ('.obj', '.mtl'):
                    (ce.USCITA / (m.nome + est)).replace(ce.USCITA / (file + est))
                p = ce.USCITA / (file + '.obj')
                p.write_text(p.read_text().replace('mtllib ' + m.nome + '.mtl', 'mtllib ' + file + '.mtl', 1).replace('o ' + m.nome + '\n', 'o ' + file + '\n', 1))
            ce.sposta_uv(ce.USCITA / (file + '.obj'), nome)
            ce.intonaco_largo(ce.USCITA / (file + '.obj'))   # le 'e' non stanno mai in zona centro (case_nuove.py la evita)
            if det == 0:
                ingressi = ing
            REG.pop(m.nome, None)   # il LOD1 riusa lo stesso nome: registro pulito
            ce._SNAPPATI.discard(m.nome)
        elenco.append(dict(id=nome, w=w, d=d, abbandonata=bool(o.get('abbandonata') or o.get('rovina')), accessorio=bool(o.get('legnaia')), ingressi=ingressi, tri=tris[0], tri_lod1=tris[1]))
        print(nome, tris)
    (ce.USCITA / 'extra.json').write_text(json.dumps(dict(modelli=elenco), separators=(',', ':')))
    # copia in Unity con i .meta (mesh leggibile): guid derivato dal nome, stabile
    dst = ce.UNITY / 'edifici'
    modello_meta = {est: next(dst.glob('b*' + est + '.meta')).read_text() for est in ('.obj', '.mtl')}
    for f in sorted(ce.USCITA.glob('e[0-9x]*')):
        shutil.copy(f, dst / f.name)
        meta = dst / (f.name + '.meta')
        vecchio = modello_meta.get(f.suffix)
        if not meta.exists():
            guid = uuid.uuid5(uuid.NAMESPACE_URL, 'edifici/' + f.name).hex
            if vecchio:
                righe = vecchio.split('\n')
                righe = ['guid: ' + guid if r.startswith('guid: ') else r for r in righe]
                meta.write_text('\n'.join(righe))
            else:
                meta.write_text('fileFormatVersion: 2\nguid: %s\nTextScriptImporter:\n  externalObjects: {}\n' % guid)
    for f in ce.USCITA.glob('e*.mtl'):
        usate |= {x.split('/')[-1] for x in f.read_text().split() if x.startswith('texture/')}
    for t in usate:
        if not (dst / 'texture' / t).exists():
            src = ce.TEX_SRC / t
            print('ATTENZIONE texture mancante in nuova/edifici/texture:', t, src.exists())
            shutil.copy(src, dst / 'texture' / t)


if __name__ == '__main__':
    main()
