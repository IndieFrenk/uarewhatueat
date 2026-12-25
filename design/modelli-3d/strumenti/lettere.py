"""Alfabeto da insegna smaltata anni 60-70: curve vere, pennello piatto (verticali pieni, orizzontali sottili).

Cella 4 x 6 (y in su). nastri(ch, ...) restituisce quadrilateri antiorari visti da +z.
"""
import math


def A(cx, cy, rx, ry, a0, a1, passo=22):
    """Arco di ellisse in gradi, da a0 ad a1."""
    n = max(2, round(abs(a1 - a0) / passo))
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n)))
            for i in range(n + 1)]


def L(*p):
    return list(p)


def _p(dorso=0):  # pancia di P e R
    return [(0, 6), (2.0, 6)] + A(2.0, 4.45, 1.9, 1.55, 90, -90)[1:] + [(0, 2.9)]


GLIFI = {
    'A': [L((0, 0), (2, 6)), L((2, 6), (4, 0)), L((0.8, 2), (3.2, 2))],
    'B': [L((0, 0), (0, 6)), [(0, 6), (1.9, 6)] + A(1.9, 4.65, 1.6, 1.35, 90, -90)[1:] + [(0, 3.3)],
          [(0, 3.3), (2.2, 3.3)] + A(2.2, 1.65, 1.8, 1.65, 90, -90)[1:] + [(0, 0)]],
    'C': [A(2.25, 3, 2.2, 3, 42, 318)],
    'D': [L((0, 0), (0, 6)), [(0, 6), (1.3, 6)] + A(1.3, 3, 2.7, 3, 90, -90)[1:] + [(0, 0)]],
    'E': [L((0, 0), (0, 6)), L((0, 6), (3.8, 6)), L((0, 3.15), (3, 3.15)), L((0, 0), (4, 0))],
    'F': [L((0, 0), (0, 6)), L((0, 6), (3.8, 6)), L((0, 3.15), (3, 3.15))],
    'G': [A(2.25, 3, 2.2, 3, 42, 360), L((4.45, 3), (2.5, 3))],
    'H': [L((0, 0), (0, 6)), L((4, 0), (4, 6)), L((0, 3.1), (4, 3.1))],
    'I': [L((2, 0), (2, 6))],
    'J': [[(3.2, 6), (3.2, 1.6)] + A(1.6, 1.6, 1.6, 1.6, 0, -170)[1:]],
    'K': [L((0, 0), (0, 6)), L((3.9, 6), (0, 2.3)), L((1.4, 3.6), (4, 0))],
    'L': [L((0, 6), (0, 0)), L((0, 0), (3.8, 0))],
    'M': [L((0, 0), (0.25, 6)), L((0.25, 6), (2, 1.7)), L((2, 1.7), (3.75, 6)), L((3.75, 6), (4, 0))],
    'N': [L((0, 0), (0, 6)), L((0, 6), (4, 0)), L((4, 0), (4, 6))],
    'O': [A(2, 3, 2.05, 3, 90, 450)],
    'P': [L((0, 0), (0, 6)), _p()],
    'Q': [A(2, 3, 2.05, 3, 90, 450), L((2.4, 1.7), (4.3, -0.2))],
    'R': [L((0, 0), (0, 6)), _p(), L((1.7, 2.9), (4, 0))],
    'S': [A(2, 4.5, 1.8, 1.5, 28, 270) + A(2, 1.5, 2.0, 1.5, 90, -152)[1:]],
    'T': [L((0, 6), (4, 6)), L((2, 6), (2, 0))],
    'U': [[(0, 6), (0, 2)] + A(2, 2, 2, 2, 180, 360)[1:] + [(4, 6)]],
    'V': [L((0, 6), (2, 0)), L((2, 0), (4, 6))],
    'W': [L((0, 6), (0.9, 0)), L((0.9, 0), (2, 4.4)), L((2, 4.4), (3.1, 0)), L((3.1, 0), (4, 6))],
    'X': [L((0, 6), (4, 0)), L((0, 0), (4, 6))],
    'Y': [L((0, 6), (2, 3)), L((4, 6), (2, 3)), L((2, 3), (2, 0))],
    'Z': [L((0.1, 6), (3.9, 6)), L((3.9, 6), (0.1, 0)), L((0.1, 0), (4, 0))],
    # minuscole per «da»
    'a': [A(1.8, 2, 1.8, 2, 0, 360), [(3.6, 4), (3.6, 0.5), (3.8, 0.1), (4.2, 0.2)]],
    'd': [A(1.8, 2, 1.8, 2, 0, 360), L((3.6, 6), (3.6, 0))],
    '0': [A(2, 3, 1.75, 3, 90, 450)],
    '1': [L((0.8, 4.6), (2.4, 6)), L((2.4, 6), (2.4, 0))],
    '2': [A(2, 4.25, 1.85, 1.75, 160, -35) + [(0.1, 0)], L((0.1, 0), (4, 0))],
    '3': [A(1.9, 4.5, 1.7, 1.5, 150, -90), A(1.9, 1.55, 2.0, 1.55, 90, -150)],
    '4': [L((3, 0), (3, 6)), L((3, 6), (0, 1.8)), L((0, 1.8), (4, 1.8))],
    '5': [L((3.6, 6), (0.5, 6)), L((0.5, 6), (0.3, 3.3)), [(0.3, 3.3)] + A(1.9, 2, 2.0, 2, 130, -148)],
    '6': [A(2, 1.85, 1.9, 1.85, 90, 450), A(4.0, 1.9, 3.9, 4.1, 180, 100)],
    '7': [L((0, 6), (4, 6)), L((4, 6), (1.3, 0))],
    '8': [A(2, 4.5, 1.6, 1.5, 90, 450), A(2, 1.5, 1.95, 1.5, 90, 450)],
    '9': [A(2, 4.15, 1.9, 1.85, 90, 450), A(0.0, 4.1, 3.9, 4.1, 0, -80)],
    '.': [L((2, 0), (2, 0.25))],
    ',': [L((2.1, 0.4), (1.7, -0.6))],
    '-': [L((0.8, 3), (3.2, 3))],
    "'": [L((2.2, 6), (1.8, 4.7))],
}


def nastri(ch, x, y, ux, uy, peso):
    """Quadrilateri del carattere ch: (x, y) = angolo in basso a sinistra, ux/uy = metri per unita' di cella,
    peso = larghezza dei tratti verticali (gli orizzontali sono il 58%)."""
    for linea in GLIFI[ch]:
        p = [(x + a * ux, y + b * uy) for a, b in linea]
        chiusa = len(p) > 3 and math.dist(p[0], p[-1]) < 1e-9
        dirs = []
        for (ax, ay), (bx, by) in zip(p, p[1:]):
            n = math.hypot(bx - ax, by - ay) or 1e-9
            dirs.append(((bx - ax) / n, (by - ay) / n))
        bordo = []
        for i, (px, py) in enumerate(p):
            d0 = dirs[i - 1] if i > 0 else (dirs[-1] if chiusa else dirs[0])
            d1 = dirs[i] if i < len(dirs) else (dirs[0] if chiusa else dirs[-1])
            tx, ty = d0[0] + d1[0], d0[1] + d1[1]
            n = math.hypot(tx, ty)
            tx, ty = (tx / n, ty / n) if n > 0.2 else d1
            # pennello piatto: pieno in verticale, sottile in orizzontale; agli estremi un filo piu' carico
            largo = peso * (0.58 + 0.42 * abs(ty))
            if not chiusa and (i == 0 or i == len(p) - 1):
                largo *= 1.12
            giunto = max(0.6, tx * d1[0] + ty * d1[1])  # squadro agli angoli, senza spunzoni
            h = largo / 2 / giunto
            if not chiusa and i in (0, len(p) - 1):  # testata: un poco oltre il punto
                s = -1 if i == 0 else 1
                px, py = px + tx * largo * 0.3 * s, py + ty * largo * 0.3 * s
            bordo.append(((px + ty * h, py - tx * h), (px - ty * h, py + tx * h)))
        for (d0, s0), (d1, s1) in zip(bordo, bordo[1:]):
            yield [d0, d1, s1, s0]


if __name__ == '__main__':  # controllo: ogni glifo resta nella cella e i quadrilateri girano dal verso giusto
    for c in GLIFI:
        for q in nastri(c, 0, 0, 1, 1, 1):
            area = sum(q[i][0] * q[(i + 1) % 4][1] - q[(i + 1) % 4][0] * q[i][1] for i in range(4)) / 2
            assert area > -1e-6, (c, q, area)
            assert all(-1.2 < a < 5.7 and -1.3 < b < 7.3 for a, b in q), (c, q)
    print('glifi', len(GLIFI), 'ok')
