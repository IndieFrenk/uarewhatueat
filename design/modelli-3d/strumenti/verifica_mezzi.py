"""Mezzi e posti di blocco, in pianta. uv run --python 3.13 --with shapely verifica_mezzi.py

Usa i collider di verifica_percorsi.py: elenca le vie percorribili con l'apecar (1,3 m) e la vespina, i punti stretti,
e controlla che parcheggi e posti di blocco non compenetrino nulla. Parcheggi: Assets/src/Core/Consegne.cs;
posti e perimetro: Assets/src/Core/Isolamento.cs (letti da li', non ricopiati).
"""
import math
import re
from shapely.geometry import Polygon, Point, LineString, box
from shapely.affinity import rotate, translate
from shapely.ops import unary_union
from shapely.strtree import STRtree
import verifica_paese as vp
import verifica_percorsi as vper

SRC = vp.root.parent / 'src'
INGOMBRI = dict(apecar=(1.35, 2.75), vespina=(0.75, 1.85))


def numeri(testo):
    return [float(x) for x in re.findall(r'-?\d+(?:\.\d+)?', testo.replace('f', ''))]


def impronta(x, z, yaw, w, l):
    """yaw di Unity: 0 = +z, 90 = +x."""
    return translate(rotate(box(-w / 2, -l / 2, w / 2, l / 2), -yaw, origin=(0, 0)), x, z)


def main():
    muri = vper.muri()
    forme = [f for _, f in muri]
    indice = STRtree(forme)
    guai = 0

    def tocca(forma):
        return [muri[k][0] for k in indice.query(forma) if forme[k].intersects(forma)]

    core = (SRC / 'Core/Consegne.cs').read_text(encoding='utf8')
    for nome, riga in re.findall(r'Parcheggio(Apecar|Vespina)\s*=\s*\{([^}]*)\}', core):
        x, z, yaw = numeri(riga)
        t = tocca(impronta(x, z, yaw, *INGOMBRI[nome.lower()]))
        print('parcheggio', nome, (x, z), 'yaw', yaw, 'libero' if not t else 'TOCCA ' + ', '.join(t))
        guai += bool(t)

    iso = (SRC / 'Core/Isolamento.cs').read_text(encoding='utf8')
    posti = [(n, *map(float, v)) for n, *v in re.findall(r'new Posto\("([^"]+)",\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?,\s*(-?[\d.]+)f?\)', iso)]
    blocco = iso[iso.index('Perimetro ='):iso.index('};', iso.index('Perimetro ='))]
    n = numeri(blocco.split('{', 1)[1])
    perimetro = Polygon(list(zip(n[::2], n[1::2])))
    print(len(posti), 'posti di blocco, perimetro di', len(n) // 2, 'vertici, valido:', perimetro.is_valid)
    for nome, x, z, dx, dz in posti:
        yaw = math.degrees(math.atan2(dx, dz))
        # ingombro del blocco: transenne sulla linea, auto e garitta dietro (verso il paese), vedi Blocchi.cs
        t = [a for a in tocca(impronta(x - dx * 2, z - dz * 2, yaw, 9, 5)) if a.startswith(('casa', 'edificio'))]
        print('  posto', nome, (x, z), 'libero' if not t else 'TOCCA ' + ', '.join(t))
        guai += bool(t)
    vie = vp.strade(vp.layout)
    for i, (nome, hw, w, linea) in enumerate(vie):
        if hw == 'track':
            continue
        x = linea.intersection(perimetro.exterior)
        for p in getattr(x, 'geoms', [x]):
            if not p.is_empty and min(Point(a, b).distance(p) for _, a, b, *_ in posti) > 6:
                print('  STRADA CHE ESCE SENZA BLOCCO', nome, (round(p.x), round(p.y)))
                guai += 1
    fuori = [n for n, f in muri if n.startswith('casa') and not perimetro.contains(f)]
    print('case fuori dal perimetro:', len(fuori), fuori[:8])
    guai += len(fuori)

    for mezzo, (larg, _) in INGOMBRI.items():
        r = larg / 2
        libero = vper.libero(forme + vper.ripidi(), r)
        chiusi, stretti, percorribili = [], [], []
        for nome, hw, w, linea in vie:
            if hw in ('track', 'footway'):
                continue
            dentro = linea.intersection(perimetro)
            for tratto in getattr(dentro, 'geoms', [dentro]):
                if tratto.is_empty or tratto.length < 8:
                    continue
                punti = [tratto.interpolate(k) for k in range(int(tratto.length))]
                persi = [p for p in punti if libero.distance(p) > w / 2]
                (chiusi if persi else percorribili).append((nome or 'senza nome', len(persi), persi[:1]))
                for p in punti[::2]:
                    vicini = [forme[k].distance(p) for k in indice.query(p.buffer(w / 2 + 2))]
                    if vicini and min(vicini) < r + .25:
                        stretti.append((nome or 'senza nome', round(p.x), round(p.y), round(min(vicini), 2)))
        print(f'--- {mezzo} ({larg} m): {len(percorribili)} tratti percorribili, {len(chiusi)} con punti chiusi')
        print('    percorribili:', ', '.join(sorted({n for n, _, _ in percorribili})))
        for nome, quanti, p in chiusi:
            print(f'    chiusa {nome}: {quanti} m, es. ({p[0].x:.0f},{p[0].y:.0f})')
        visti = set()
        for nome, x, z, d in stretti:
            if (nome, x // 10, z // 10) not in visti:
                visti.add((nome, x // 10, z // 10))
                print(f'    stretto {nome} ({x},{z}): muro a {d} m dalla mezzeria')
    print('problemi di posa:', guai)
    return guai


if __name__ == '__main__':
    raise SystemExit(int(main() > 0))
