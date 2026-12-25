"""Quota del Terrain di Unity sotto i modelli dei luoghi (copia di Base/Ground di Assets/src/Game/World/Canolo.cs).

La chiesa e il panificio si posano al punto piu' basso dell'impronta, il piazzale alla media: sul pendio un modello piatto finisce sotto il
prato. dislivello(nome) da' f(x, z) = quanto il terreno sta sopra il pivot nel punto (x, z) del modello (frame Python: Unity locale = (x, -z)).
Se cambiano Canolo.cs (terreno), canolo_quote.json o la posa in canolo_nuova.json, rigenerare i modelli.
"""
import bisect
import json
import math
import re
from pathlib import Path

REPO = Path(__file__).resolve().parents[3]
_src = (REPO / 'Assets/src/Game/World/Canolo.cs').read_text(encoding='utf-8')


def _cost(nome):
    return float(re.search(nome + r'\s*=\s*(-?[\d.]+)f?', _src).group(1))


LAY = json.loads((REPO / 'Assets/Resources/canolo_nuova.json').read_text(encoding='utf-8'))
_Q = json.loads((REPO / 'Assets/Resources/canolo_quote.json').read_text(encoding='utf-8'))
_PY, _BL, _RY = _cost('PlateauY'), _cost('Blend'), _cost('RoadY')
_N = int(_Q['n'])
_GX = [5000 * (.12 * t + .88 * t * abs(t)) for t in (-1 + 2 * i / (_N - 1) for i in range(_N))]
_T = LAY['trasformazione']
_C, _S = math.cos(math.radians(_T['rot'])), math.sin(math.radians(_T['rot']))
_PASSO = 5000 / 1024


def _osm(X, Z):
    a, b = X - _T['tx'], Z - _T['tz']
    return _C * a + _S * b, -(-_S * a + _C * b)


def _quota(x, z):
    i, j = (min(max(bisect.bisect_right(_GX, v) - 1, 0), _N - 2) for v in (x, z))
    u = min(max((x - _GX[i]) / (_GX[i + 1] - _GX[i]), 0), 1)
    v = min(max((z - _GX[j]) / (_GX[j + 1] - _GX[j]), 0), 1)
    h = lambda a, b: _Q['quote']['%d,%d' % (a, b)]
    h00, h10, h01, h11 = h(i, j), h(i + 1, j), h(i, j + 1), h(i + 1, j + 1)
    return h00 + (h10 - h00) * u + (h11 - h10) * v if u >= v else h00 + (h11 - h01) * u + (h01 - h00) * v


_HREF = _quota(*_osm(3, _RY)) - _PY


def _base(X, Z):   # vale fuori dalla scarpata (x > 52 o z > -15): i luoghi sono tutti li'
    d = math.hypot(max(-40 - X, X - 46, 0), max(-22 - Z, Z - 14, 0)) / _BL
    d = min(max(d, 0), 1)
    return _PY + (_quota(*_osm(X, Z)) - _HREF - _PY) * d * d * (3 - 2 * d)


def terreno(X, Z):
    """Quota Unity del Terrain (bilineare sulla heightmap 1025 x 1025)."""
    fx, fz = (X + 2500) / _PASSO, (Z + 2500) / _PASSO
    i, j = int(fx), int(fz)
    u, v = fx - i, fz - j
    h = lambda a, b: _base(-2500 + a * _PASSO, -2500 + b * _PASSO)
    return (h(i, j) * (1 - u) + h(i + 1, j) * u) * (1 - v) + (h(i, j + 1) * (1 - u) + h(i + 1, j + 1) * u) * v


def posa(nome):
    """(voce di arredo, funzione Unity locale (x, z) -> (X, Z) mondo, quota del pivot), come Arredo() in Canolo.cs."""
    a = next(v for v in LAY['arredo'] if v['m'] == 'nuova/luoghi/' + nome)
    c, s = math.cos(math.radians(a['yaw'])), math.sin(math.radians(a['yaw']))

    def mondo(x, z):
        return a['x'] + x * c + z * s, a['z'] - x * s + z * c
    if 'fp' in a:
        w, d, ox, oz = a['fp']
        y = min(terreno(*mondo(ox + i * w / 2, oz + j * d / 2)) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1), (0, 0)))
    elif 'fpm' in a:
        w, d, ox, oz = a['fpm']
        y = sum(terreno(*mondo(ox + (i / 3 - 1) * w / 2, oz + (j / 3 - 1) * d / 2)) for i in range(7) for j in range(7)) / 49
    else:
        y = terreno(a['x'], a['z'])
    return a, mondo, y + a.get('dy', 0)


def dislivello(nome):
    _, mondo, y = posa(nome)
    return lambda x, z: terreno(*mondo(x, -z)) - y
