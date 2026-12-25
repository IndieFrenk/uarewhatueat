"""Controlli degli interni del paese (interni_paese.py): compenetrazioni e facce complanari (logica di controlla_bar.py),
stanza chiusa (raggi dall'interno), punti di interni.json liberi e raggiungibili con corridoi di 0,9 m.
Uso: uv run --python 3.13 --with numpy design/modelli-3d/strumenti/controlla_interni.py [--z]   (exit 1 se qualcosa non va)"""
import math
import sys
from collections import deque
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import controlla_bar as cb   # noqa: E402  (registra ogni Mod.add come solido convesso)
import geo                   # noqa: E402

_add = geo.Mod.add


def add(self, mat, tinta, v, t, e=0, tag=''):
    _add(self, mat, tinta, v, t, e, tag)
    f = sys._getframe(1)
    while f and not (f.f_code.co_filename.endswith(('interni_paese.py', 'macello.py')) and f.f_code.co_name not in ('muro', 'spalle', 'riempi', 'trave')):
        f = f.f_back
    if f:                                    # riga utile nel generatore nuovo, non nell'aiutante di interni_v5
        _, fn, vv, tt = cb.PEZZI[self.nome][-1]
        cb.PEZZI[self.nome][-1] = (f.f_lineno, fn, vv, tt)


geo.Mod.add = add
import interni_paese as ip   # noqa: E402

APPESI = ('lampada', 'ganci', 'appeso', 'lampadario')    # l'asta entra nel soffitto o nella catena


def solidi(st):
    return [cb.Solido(via[0] if via else 'stanza', bool(via), riga, v, t) for via, riga, fn, v, t in cb.piatti(st.nome) if len(t)]


def compenetrazioni(st, ss):
    peggio = {}
    for i, a in enumerate(ss):
        for b in ss[i + 1:]:
            if a.g == b.g or not (a.libero or b.libero) or np.any(a.hi <= b.lo + .005) or np.any(b.hi <= a.lo + .005):
                continue
            if 'stanza' in (a.g, b.g) and any(k in a.g + b.g for k in APPESI):
                continue
            p = cb.profondita(a, b)
            k = (a.g, b.g)
            if p > .005 and p > peggio.get(k, (0,))[0]:
                peggio[k] = (p, a.riga, b.riga)
    print('== {}: {} coppie compenetrate'.format(st.nome, len(peggio)))
    for (ga, gb), (p, ra, rb) in sorted(peggio.items(), key=lambda q: -q[1][0])[:30]:
        print('  {:6.1f} cm  {} (r.{}) / {} (r.{})'.format(p * 100, ga, ra, gb, rb))
    return len(peggio)


def chiusa(st, n=4000):
    """Da quattro punti della stanza nessun raggio deve uscire senza colpire un triangolo."""
    tri = np.array([[v[i], v[j], v[k]] for _, v, t in geo.tutte_le_parti(st.nome) for i, j, k in t])
    rng = np.random.default_rng(1)
    persi = 0
    for o in ((.45, .45), (.55, .3), (.3, .7), (.7, .6)):
        o = np.array([st.W * o[0] + .0137, 1.6, st.D * o[1] + .0071])
        d = rng.normal(size=(n // 4, 3))
        d /= np.linalg.norm(d, axis=1)[:, None]
        e1, e2, s = tri[:, 1] - tri[:, 0], tri[:, 2] - tri[:, 0], o - tri[:, 0]
        q = np.cross(s, e1)
        for dd in d:
            p = np.cross(dd, e2)
            det = (e1 * p).sum(1)
            ok = np.abs(det) > 1e-10
            inv = np.where(ok, 1 / np.where(ok, det, 1), 0)
            u = (s * p).sum(1) * inv
            v = (q @ dd) * inv
            t = (q * e2).sum(1) * inv
            if not np.any(ok & (u >= -1e-6) & (v >= -1e-6) & (u + v <= 1 + 1e-6) & (t > 0)):
                persi += 1
    print('== {}: {} raggi su {} escono dalla stanza'.format(st.nome, persi, n))
    return persi


def raggiungibili(st, raggio):
    """Celle di 5 cm raggiungibili dal punto di comparsa da un disco di raggio 'raggio' (il giocatore ha raggio 0,3)."""
    p = .05
    nx, nz = int(st.W / p) + 1, int(st.D / p) + 1
    x, z = np.meshgrid(np.arange(nx) * p, np.arange(nz) * p, indexing='ij')
    libero = (x >= raggio) & (x <= st.W - raggio) & (z >= raggio) & (z <= st.D - raggio)
    for b in st.scatole:
        if b['cy'] + b['dy'] / 2 <= .3 or b['cy'] - b['dy'] / 2 > 1.8:    # pedana: si scavalca
            continue
        dx = np.maximum(np.abs(x - b['cx']) - b['dx'] / 2, 0)
        dz = np.maximum(np.abs(z - b['cz']) - b['dz'] / 2, 0)
        libero &= np.hypot(dx, dz) >= raggio
    sp = st.dati()['spawn']
    via = np.zeros_like(libero)
    coda = deque([(round(sp['x'] / p), round(sp['z'] / p))])
    assert libero[coda[0]], (st.nome, 'spawn occupato')
    via[coda[0]] = True
    while coda:
        i, j = coda.popleft()
        for a, b in ((i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1)):
            if 0 <= a < nx and 0 <= b < nz and libero[a, b] and not via[a, b]:
                via[a, b] = True
                coda.append((a, b))
    return np.stack([x[via], z[via]], 1)


def punti(st, ss):
    """Dove va il giocatore: raggiungibile (anche con corridoi di 0,9 m); il resto: libero da solidi e a portata di mano."""
    largo, stretto = raggiungibili(st, .45), raggiungibili(st, .3)
    dist = lambda cel, q: float(np.hypot(cel[:, 0] - q['x'], cel[:, 1] - q['z']).min())
    n = 0
    for q in st.punti:
        nome = q['nome']
        err = None
        if nome in ('cliente', 'offerte', 'confessionale', 'scomparsi', 'registro', 'acquasantiera', 'rinfresco', 'catino', 'giradischi') or nome.startswith('pista'):
            if dist(largo, q) > .2:
                err = 'non raggiungibile con 0,9 m liberi (a %.2f m)' % dist(largo, q)
        elif nome in ('negoziante', 'altare', 'ambone', 'predicatore', 'predicatore_2'):
            urti = {b['nome'] for b in st.scatole if b['cy'] + b['dy'] / 2 > q['y'] + .3 and b['cy'] - b['dy'] / 2 < 1.8
                    and math.hypot(max(abs(q['x'] - b['cx']) - b['dx'] / 2, 0), max(abs(q['z'] - b['cz']) - b['dz'] / 2, 0)) < .2}
            if urti:
                err = 'occupato da %s' % urti
        elif nome.startswith(('panca', 'sedia_', 'divano')):
            if dist(stretto, q) > 1.6:
                err = 'troppo lontano (%.2f m)' % dist(stretto, q)
        elif nome != 'madonna':
            # sopra il punto deve esserci spazio per il prodotto (mezza candela per le candele)
            r, h = (.012, .12) if nome.startswith('candela') else (.07, .2)
            lo = np.array([q['x'] - r, q['y'] + .008, q['z'] - r])
            hi = np.array([q['x'] + r, q['y'] + h, q['z'] + r])
            urti = {(s.g, s.riga) for s in ss if np.all(s.hi > lo) and np.all(s.lo < hi)}
            if urti and nome not in ('banco', 'cassa'):     # stanno sull'arredo per definizione
                err = 'occupato da %s' % sorted(urti)[:3]
            if dist(stretto, q) > 1.6:
                err = 'troppo lontano (%.2f m)' % dist(stretto, q)
        if err:
            n += 1
            print('  %s (%.2f, %.2f, %.2f): %s' % (nome, q['x'], q['y'], q['z'], err))
    print('== {}: {} punti con problemi su {}'.format(st.nome, n, len(st.punti)))
    return n


if __name__ == '__main__':
    n = 0
    budget = dict(chiesa_interno=45000, macello_interno=30000)
    for st in ip.costruisci():
        ss = solidi(st)
        nt = geo.conta_tri(st.nome)
        print('== {}: {} triangoli (limite {})'.format(st.nome, nt, budget.get(st.nome, 20000)))
        n += (nt > budget.get(st.nome, 20000)) + compenetrazioni(st, ss) + chiusa(st) + punti(st, ss)
        if '--z' in sys.argv:
            cb.complanari(st.nome, ss, lambda p: 0 < p[0] < st.W and 0 < p[2] < st.D and 0 < p[1] < st.H)
    sys.exit(1 if n else 0)
