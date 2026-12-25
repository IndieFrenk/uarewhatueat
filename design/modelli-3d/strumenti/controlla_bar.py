"""Compenetrazioni e facce complanari del bar (chiosco esterno con gli arredi vicini e interno). Ogni chiamata Mod.add e' un solido convesso:
profondita' esatta col teorema degli assi separatori. Solo coppie di oggetti diversi in cui almeno uno e' un arredo libero; contatti < 5 mm ignorati.
Uso: uv run --python 3.13 --with numpy design/modelli-3d/strumenti/controlla_bar.py [--z]   (exit 1 se restano compenetrazioni)"""
import json
import math
import re
import sys
from pathlib import Path

import numpy as np

sys.path.insert(0, str(Path(__file__).resolve().parent))
import geo

MATERIALE = {}   # (modello, indice del pezzo) -> materiale
PEZZI = {}   # nome modello -> [(riga del generatore, funzione, vertici, triangoli)]
_add = geo.Mod.add


def add(self, mat, tinta, v, t, e=0, tag=''):
    f = g = sys._getframe(1)
    while g and g.f_code.co_name not in ('chiosco_bar', 'bar'):     # riga nel modello principale, non nell'aiutante
        g = g.f_back
    f = g or f
    MATERIALE[self.nome, len(PEZZI.get(self.nome, []))] = mat
    PEZZI.setdefault(self.nome, []).append((f.f_lineno, f.f_code.co_name, [tuple(p) for p in v], list(t)))
    _add(self, mat, tinta, v, t, e, tag)


geo.Mod.add = add
import interni_v5 as iv          # noqa: E402
import laghetto_nuova as lg      # noqa: E402


def piatti(nome, tr=(0.0, 0.0, 0.0, 0.0, 1.0), via=()):
    """(percorso di istanze, riga, funzione, vertici, triangoli): come geo.tutte_le_parti ma un solido per add. tr = (rot, tx, ty, tz, scala)."""
    r, tx, ty, tz, k = tr
    c, s = math.cos(r), math.sin(r)
    g = lambda x, y, z: ((x * c + z * s) * k + tx, y * k + ty, (-x * s + z * c) * k + tz)
    for riga, fn, v, t in PEZZI.get(nome, []):
        yield via, riga, fn, np.array([g(*p) for p in v]), t
    for i, (figlio, ax, ay, az, rot, sc) in enumerate(geo.REG[nome].figli):
        x, y, z = g(ax, ay, az)
        yield from piatti(figlio, (r + rot * geo.R, x, y, z, k * sc), via + ('{}#{}'.format(figlio, i),))


def unico(v):
    return v[np.sort(np.unique(np.round(v, 5), axis=0, return_index=True)[1])]


def assi(v, t):
    n = np.cross(v[t[:, 1]] - v[t[:, 0]], v[t[:, 2]] - v[t[:, 0]])
    ln = np.linalg.norm(n, axis=1)
    n = n[ln > 1e-9] / ln[ln > 1e-9, None]
    e = np.concatenate([v[t[:, i]] - v[t[:, (i + 1) % 3]] for i in range(3)])
    le = np.linalg.norm(e, axis=1)
    e = e[le > 1e-6] / le[le > 1e-6, None]
    canon = lambda a: np.unique(np.round(a * np.where(a @ np.array([1.0, .7, .3]) < 0, -1, 1)[:, None], 3), axis=0)
    return canon(n), canon(e)


class Solido:
    def __init__(self, gruppo, libero, riga, v, t):
        self.g, self.libero, self.riga, self.v, self.t = gruppo, libero, riga, v, np.array(t)
        self.lo, self.hi = v.min(0), v.max(0)
        self.n, self.e = assi(self.v, self.t)


def profondita(a, b):
    """Quanto bisogna spostare a per staccarlo da b (0 = separati). Esatta per solidi convessi."""
    if np.any(a.hi <= b.lo + .005) or np.any(b.hi <= a.lo + .005):
        return 0.0
    cr = np.cross(a.e[:, None, :], b.e[None, :, :]).reshape(-1, 3)
    ln = np.linalg.norm(cr, axis=1)
    ax = np.concatenate([a.n, b.n, cr[ln > 1e-3] / ln[ln > 1e-3, None]])
    pa, pb = a.v @ ax.T, b.v @ ax.T
    d = np.minimum(pa.max(0) - pb.min(0), pb.max(0) - pa.min(0))
    return max(float(d.min()), 0.0)


# ------------------------------------------------------------------ esterno (coordinate del modello chiosco: fronte -z)
# arredi liberi del chiosco, riconosciuti dalla riga del generatore (marcatori di testo: non dipendono dai numeri di riga)
def righe_blocchi(percorso, marcatori):
    """{riga: nome} per i blocchi che iniziano con il commento 'marcatore' e finiscono al commento successivo."""
    out, attivo = {}, None
    for i, l in enumerate(Path(percorso).read_text(encoding='utf-8').splitlines(), 1):
        if l.lstrip().startswith('# '):
            attivo = next((n for m, n in marcatori if m in l), None)
        if attivo:
            out[i] = attivo
    return out


def esterno():
    lg.chiosco_bar()
    lg.steccato_croce()
    lg.fontana_tettoia()
    blocchi = righe_blocchi(lg.__file__, (('frigo dei gelati e cassa', 'frigo'), ('bidone blu', 'casse'), ('bidone del gas', 'gas')))
    sorgente = Path(lg.__file__).read_text(encoding='utf-8').splitlines()
    solidi = []
    for via, riga, fn, v, t in piatti('chiosco_bar'):
        if via:
            g, libero = via[0], via[0].startswith(('bn_', 'chiosco_bar')) and ('tavolo' in via[0] or 'sedia' in via[0])
        else:
            g, libero = blocchi.get(riga, 'muro'), riga in blocchi
            if g == 'frigo':
                g = 'ghiaccio' if 'i0' in sorgente[riga - 1] or 'i1' in sorgente[riga - 1] or 'GHIACCIO' in sorgente[riga - 1] else 'frigo'
            if g == 'casse':
                g = 'bidone' if 'gomma' in sorgente[riga - 1] else 'casse'
            if 'zerbino' in sorgente[riga - 1]:
                g, libero = 'zerbino', True
        solidi.append(Solido(g, libero, riga, v, t))
    # arredo vicino da canolo_nuova.json, riportato nel sistema del chiosco (posa 27,-15, yaw 180: x = 27 - X, z = -15 - Z)
    d = json.loads((Path(lg.__file__).resolve().parents[3] / 'Assets' / 'Resources' / 'canolo_nuova.json').read_text(encoding='utf-8'))
    k = 0
    for a in d['arredo']:
        nome = a['m'].split('/')[-1]
        if nome not in ('steccato_croce', 'fontana_tettoia') or math.hypot(a['x'] - 27, a['z'] + 15) > 14:
            continue
        # il modello non UNITY_DIRETTO e' scritto ruotato di ROT: in Unity x = x_python, z = -z_python, poi yaw della posa
        y = math.radians(a['yaw'])
        k += 1
        for via, riga, fn, v, t in piatti(nome):
            x, z = v[:, 0], -v[:, 2]
            X = a['x'] + x * math.cos(y) + z * math.sin(y)
            Z = a['z'] - x * math.sin(y) + z * math.cos(y)
            w = np.stack([27 - X, v[:, 1], -15 - Z], 1)
            solidi.append(Solido('{}@{},{}'.format(nome, a['x'], a['z']), True, riga, w, t))
    return solidi


def interno():
    iv.bar()
    liberi = ('bar_', 'tavolino', 'sgabello', 'flipper', 'frigo', 'bancone', 'mensole', 'sedia', 'lampada', 'tv', 'insegna')
    solidi = []
    for via, riga, fn, v, t in piatti('bar_interno'):
        g = via[0] if via else 'stanza'
        if not via:
            src = Path(iv.__file__).read_text(encoding='utf-8').splitlines()[riga - 1]
            if '4.3, .86' in src or 'x - .03, 0, D - .35' in src:
                g = 'banchetto'
        solidi.append(Solido(g, g != 'stanza', riga, v, t))
    return solidi


def paesani(solidi):
    """I posti di BarScene.cs (InPiedi e Vittorio): cilindro di raggio 0,27 che non deve toccare arredi (ingombri in pianta sotto 1,8 m) ne' altri paesani."""
    cs = (Path(__file__).resolve().parents[3] / 'Assets' / 'src' / 'Game' / 'Story' / 'BarScene.cs').read_text(encoding='utf-8')
    riga = next(l for l in cs.splitlines() if 'InPiedi =' in l)
    posti = [(float(x), float(z)) for x, z in re.findall(r'new\(([\d.]+)f, 0, ([\d.]+)f\)', riga)] + [(4.9 - 1.2, 3.35)]
    n = 0
    for i, (x, z) in enumerate(posti):
        urti = {s.g for s in solidi if s.libero and s.lo[1] < 1.8 and s.hi[1] > .05
                and math.hypot(x - min(max(x, s.lo[0]), s.hi[0]), z - min(max(z, s.lo[2]), s.hi[2])) < .27}
        urti |= {'paesano {}'.format(j) for j, (a, b) in enumerate(posti) if j != i and math.hypot(x - a, z - b) < .54}
        if math.hypot(x - iv.PORTA_X[0] / 2 - iv.PORTA_X[1] / 2, z - 1.2) < .7:     # giocatore appena entrato (WorldBuilder.BarSpawn)
            urti.add('ingresso')
        if urti or not (.27 <= x <= iv.BW - .27 and .27 <= z <= iv.BD - .27):
            n += 1
            print('  paesano {} in ({}, {}): {}'.format(i, x, z, sorted(urti) or 'fuori stanza'))
    print('== paesani: {} posti occupati da arredi'.format(n))
    return n


def facciata():
    """Macchie, intonaco scrostato e zoccoli (crosta/cemento a filo di un muro) che coprono porte, finestre, banco o targhe del chiosco.
    Per ogni faccia: asse normale al muro, quota del muro, aperture (u0, y0, u1, y1) con u lungo il muro."""
    facce = {'fronte': (2, 0.0, [(-0.65, 0, 0.65, 2.25), (-4.08, 0.93, -0.82, 2.28), (-4.5, 1.4, -4.1, 2.75), (0.66, 1.55, 0.9, 1.77),
                                 (1.0, 1.12, 1.75, 1.87), (2.2, 1.05, 2.85, 1.95), (0.9, 1.98, 2.95, 2.88)]),
             'fianco': (0, -4.6, [(0.35, 1.45, 1.35, 2.1), (1.95, 1.15, 2.85, 2.35)]),
             'retro': (2, 4.2, [(-4.4, 1.25, -3.6, 2.35), (1.0, 1.25, 1.8, 2.35)]),
             'ripostiglio': (2, 5.8, [(-2.43, 0, -1.57, 2.0)])}
    n = 0
    for i, (riga, fn, v, t) in enumerate(PEZZI['chiosco_bar']):
        if MATERIALE['chiosco_bar', i] not in ('crosta', 'cemento'):
            continue
        v = np.array(v)
        lo, hi = v.min(0), v.max(0)
        for nome, (asse, q, buchi) in facce.items():
            if not (lo[asse] < q + .05 and hi[asse] > q - .05 and min(hi[asse] - q, q - lo[asse]) > -.05 and hi[asse] - lo[asse] < .1 + 2 * (nome == 'ripostiglio')):
                continue
            u = 2 if asse == 0 else 0
            for a, b, c, d in buchi:
                w, h = min(hi[u], c) - max(lo[u], a), min(hi[1], d) - max(lo[1], b)
                if w > .011 and h > .011:
                    n += 1
                    print('  r.{} {} copre l\'apertura u {}..{} y {}..{} ({:.0f} x {:.0f} cm)'.format(riga, nome, a, c, b, d, w * 100, h * 100))
    print('== facciata: {} decorazioni sopra porte, vetrine o targhe'.format(n))
    return n


def controlla(nome, solidi):
    peggio = {}
    for i, a in enumerate(solidi):
        for b in solidi[i + 1:]:
            if {a.g.split('#')[0], b.g.split('#')[0]} == {'bar_lampada', 'stanza'}:     # appese: l'asta entra nel soffitto
                continue
            if a.g == b.g or not (a.libero or b.libero) or (a.g.startswith('steccato') and b.g.startswith('steccato')):
                continue
            p = profondita(a, b)
            if p > .005:
                k = (a.g, b.g)
                if p > peggio.get(k, (0,))[0]:
                    peggio[k] = (p, a.riga, b.riga)
    print('== {}: {} coppie compenetrate'.format(nome, len(peggio)))
    for (ga, gb), (p, ra, rb) in sorted(peggio.items(), key=lambda q: -q[1][0]):
        print('  {:6.1f} cm  {} (r.{}) / {} (r.{})'.format(p * 100, ga, ra, gb, rb))
    return len(peggio)


def complanari(nome, solidi, visibile=None):
    """z-fighting: facce allineate agli assi, stesso piano e stesso verso, di solidi diversi, con area comune > 20 cm2 e non coperte da un terzo solido."""
    facce = []   # (asse, verso, quota, lo2, hi2, solido)
    for s in solidi:
        c = s.v.mean(0)
        for tri in s.t:
            p = s.v[tri]
            for ax in range(3):
                if np.ptp(p[:, ax]) < 1e-5:
                    altri = [q for q in range(3) if q != ax]
                    facce.append((ax, 1 if p[0, ax] > c[ax] else -1, round(float(p[0, ax]), 4), p[:, altri].min(0), p[:, altri].max(0), s))
    out = {}
    piani = {}
    for f in facce:
        piani.setdefault(f[:3], []).append(f)
    for (ax, verso, q), ff in piani.items():
        if ax == 1 and verso < 0:
            continue    # facce rivolte in basso: non si vedono
        for i, a in enumerate(ff):
            for b in ff[i + 1:]:
                if a[5] is b[5]:
                    continue
                lo, hi = np.maximum(a[3], b[3]), np.minimum(a[4], b[4])
                if np.any(hi - lo <= .002) or np.prod(hi - lo) < .002:
                    continue
                pt = np.insert((lo + hi) / 2, ax, q + verso * .001)
                if nome == 'interno' and not (0 < pt[0] < iv.BW and 0 < pt[2] < iv.BD and pt[1] < iv.BH):
                    continue    # fuori dalla stanza: non si vede
                if visibile and not visibile(pt):
                    continue
                if any(s is not a[5] and s is not b[5] and np.all(pt > s.lo + 1e-4) and np.all(pt < s.hi - 1e-4) for s in solidi):
                    continue
                k = (a[5].riga, b[5].riga, 'xyz'[ax], verso, q)
                out[k] = max(out.get(k, 0), float(np.prod(hi - lo)))
    print('== {}: {} coppie di facce complanari visibili'.format(nome, len(out)))
    for k, v in sorted(out.items(), key=lambda q: -q[1]):
        print('  r.{} / r.{}  piano {}={} verso {}  {:.0f} cm2'.format(k[0], k[1], k[2], k[4], k[3], v * 1e4))


if __name__ == '__main__':
    n = 0
    for nome, f in (('esterno', esterno), ('interno', interno)):
        s = f()
        n += controlla(nome, s)
        if nome == 'esterno':
            n += facciata()
        if nome == 'interno':
            n += paesani(s)
        if '--z' in sys.argv:
            complanari(nome, s)
    sys.exit(1 if n else 0)
