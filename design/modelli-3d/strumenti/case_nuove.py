"""Infittisce il paese: riempie i fronti strada fuori dalla zona intoccabile con case (i b<id> gia' esistenti + gli e<nn> di
canolo_nuova_edifici_extra.py), legnaie in cortile, muretti nei varchi, cassonetti e lampioni. Scrive in canolo_nuova.json la chiave
"case" e voci "arredo" marcate "case":1 (rilanciabile: prima toglie le proprie). Lo chiama canolo_nuova.py in coda; anche da solo:
uv run --python 3.13 --with shapely --with pillow case_nuove.py"""
import json
import math
import random
from pathlib import Path

from shapely.affinity import rotate, translate
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union
from shapely.strtree import STRtree

import verifica_paese as vp

USCITA = vp.root / 'canolo_nuova.json'
ZONA = box(-62, -100, 58, 14)          # Viale Europa centrale: non si tocca nulla
CENTRO = (-30.0, -70.0)
LONTANO = 120.0                        # oltre questa distanza dalla zona: LOD1 senza ombra e niente arredo d'ingresso
SENZA_CASE = ('nuova/luoghi/',)


def civici():
    """Numero civico impresso in ogni modello b<id> (si rifa' girare il generatore in memoria, senza scrivere file)."""
    import canolo_nuova_edifici as ce
    from geo import Mod
    visti, originale, vuoto = [], ce.sm_civico, Mod('nc_conta')
    ce.sm_civico = lambda testo: (visti.append(testo), vuoto)[1]
    dati, out = ce.Dati(), {}
    for f in dati.feat:
        P = ce.Padre(f)
        for pz in ce.prepara_pezzi(P):
            visti.clear()
            ce.costruisci(P, pz, 0, dati)
            out[pz['id']] = set(visti)
    ce.sm_civico = originale
    return out


def aggiungi(lay):
    lay.pop('case', None)
    lay['arredo'] = [a for a in lay['arredo'] if 'case' not in a]
    rng = random.Random(1993)

    osm = json.loads((vp.root / 'canolo_osm.json').read_text())
    t = lay['trasformazione']
    cs, sn = math.cos(math.radians(t['rot'])), math.sin(math.radians(t['rot']))
    U = lambda p: (cs * p[0] + sn * p[1] + t['tx'], sn * p[0] - cs * p[1] + t['tz'])
    strade = vp.strade(lay)            # [(nome, hw, larghezza, LineString)]

    # ---- ostacoli
    vp.layout = lay
    vp.verifica(silenzio=True)
    ostacoli = [f.buffer(.25) for f in vp.forme]
    for a in lay['arredo']:            # elementi lineari (muretti, cordoli, siepi): niente case a cavallo
        if any(s in a['m'] for s in ('cordolo', 'muretto', 'steccato', 'siepe', 'recinzione')):
            ostacoli.append(Point(a['x'], a['z']).buffer(1.3))
        for k in ('fp', 'fpm'):
            if k in a:
                w, d, ox, oz = a[k]
                r = box(ox - w / 2, oz - d / 2, ox + w / 2, oz + d / 2)
                ostacoli.append(translate(rotate(r, -a['yaw'], origin=(0, 0)), a['x'], a['z']).buffer(3))
    ostacoli += [LineString(p).buffer(w / 2 + .2, cap_style='flat') for _, _, w, p in [(n, h, w, list(l.coords)) for n, h, w, l in strade]]
    ostacoli += [l.interpolate(e, normalized=True).buffer(w / 2 + .2) for _, _, w, l in strade for e in (0, 1)]
    ostacoli.append(vp.sentiero().buffer(2.6))
    ostacoli += [Polygon([U(p) for p in a['pts']]).buffer(4) for a in osm['acque'] if len(a['pts']) > 2]
    ostacoli += [Polygon([U(p) for p in b['pts']]).buffer(0) for b in osm['boschi'] if len(b['pts']) > 2]
    ostacoli.append(ZONA.buffer(1.0))
    fissi = STRtree(ostacoli)

    # bosco: oltre la Traversa (SP 85) e oltre Via Campanella niente case
    sp85 = sorted((p for n, _, _, l in strade if n.startswith('Strada Provinciale 85') for p in l.coords))

    def nel_bosco(x, z):
        if x - z > 340:
            return True
        for a, b in zip(sp85, sp85[1:]):
            if a[0] <= x <= b[0] and b[0] > a[0]:
                return z > a[1] + (b[1] - a[1]) * (x - a[0]) / (b[0] - a[0]) - 3
        return False

    # paese = a meno di 45 m da un edificio esistente, piu' la parallela a nord
    esistenti = [f for f, n in zip(vp.forme, vp.nomi) if n[0] == 'b' or n[0].isdigit()]
    paese = unary_union([f.buffer(45, 4) for f in esistenti] + [box(-190, 14, 110, 70)])

    # ---- modelli
    edifici = json.loads((vp.models / 'nuova/edifici/edifici.json').read_text(encoding='utf8'))['edifici']
    extra = json.loads((vp.models / 'nuova/edifici/extra.json').read_text(encoding='utf8'))['modelli']
    civ = civici()
    modelli = {}
    for o in extra + edifici:
        forma = vp.ingombro('nuova/edifici/' + o['id'])
        modelli[o['id']] = dict(forma=forma, b=forma.bounds, ingressi=o.get('ingressi', []), civ=civ.get(o['id'], set()),
                                tipo=o.get('tipo', 'e'), abbandonata=o.get('abbandonata', False))
    peso_e = dict(e01=10, e02=10, e03=9, e04=8, e05=6, e06=3, e07=1.0, e08=6, e10=2.5, e11=2.5, e12=4)
    usi = {k: 0 for k in modelli}
    b_ids = [o['id'] for o in edifici]

    def pesi(dist):
        ids = list(peso_e) + [i for i in b_ids if usi[i] < 3]
        w = [peso_e[i] * (1 + max(0, dist - 120) / 60 if modelli[i]['abbandonata'] else 1) if i in peso_e
             else (.9 if modelli[i]['tipo'] == 'schiera' else .45) / (1 + usi[i]) for i in ids]
        return ids, w

    # civici gia' presenti per via
    civici_via = {}
    for o in edifici:
        if o['osm'] in lay['sostituiti']:
            continue
        p = Point(o['unity']['x'], o['unity']['z'])
        n = min(range(len(strade)), key=lambda i: strade[i][3].distance(p))
        civici_via.setdefault(strade[n][0] or n, set()).update(civ.get(o['id'], ()))

    case, poste = [], []               # poste: (poligono, buffer) delle case nuove e accessori

    def libero(forma):
        if any(ostacoli[i].intersection(forma).area > .01 for i in fissi.query(forma, predicate='intersects')):
            return False
        return all(not forma.intersects(q) or forma.intersection(q).area < .005 for q in poste)

    def posa(mid, x, z, yaw):
        forma = translate(rotate(modelli[mid]['forma'], -yaw, origin=(0, 0)), x, z)
        return forma

    def aggiungi_casa(mid, x, z, yaw, forma):
        m = modelli[mid]
        x0, z0, x1, z1 = m['b']
        a = math.radians(yaw)
        angoli = [c for lx, lz in ((x0, z0), (x1, z0), (x1, z1), (x0, z1))
                  for c in (round(x + lx * math.cos(a) + lz * math.sin(a), 1), round(z - lx * math.sin(a) + lz * math.cos(a), 1))]
        voce = dict(m=mid, x=round(x, 2), z=round(z, 2), yaw=round(yaw % 360, 1), p=angoli)
        if ZONA.distance(Point(x, z)) > LONTANO:
            voce['far'] = 1
        elif m['ingressi']:
            voce['i'] = m['ingressi']
        case.append(voce)
        poste.append(forma)
        usi[mid] += 1

    lampioni = [(a['x'], a['z']) for a in lay['arredo'] if 'lampione' in a['m'] or 'palo_luce' in a['m']]

    def arredo(m, x, z, yaw, **k):
        lay['arredo'].append(dict(m='nuova/' + m, x=round(x, 2), z=round(z, 2), yaw=round(yaw % 360, 1), case=1, **k))
        poste.append(Point(x, z).buffer(.2 if 'luce' in k else .8 if 'cassonetto' in m else .6))     # le case successive non ci finiscono sopra

    def piccolo(x, z, r):
        forma = Point(x, z).buffer(r)
        return not ZONA.buffer(1).intersects(forma) and libero(forma)

    # ---- fronti strada (prima le vie vicine al centro, cosi' le cortine compatte stanno li')
    ordine = sorted((s for s in strade if s[1] not in ('track', 'footway', 'path')), key=lambda s: s[3].distance(Point(CENTRO)))
    for nome, hw, w, linea in ordine:
        via = nome or strade.index((nome, hw, w, linea))
        for lato in (1, -1):
            s, recenti = rng.uniform(0, 3), []
            while s < linea.length - 4:
                p = linea.interpolate(s)
                dist = math.dist((p.x, p.y), CENTRO)
                pieno = 1.0 if dist < 130 else max(.25, 1 - (dist - 130) / 200)
                if dist > 420 or not paese.contains(p):
                    s += 6
                    continue
                ids, ws = pesi(dist)
                scelto = None
                for _ in range(14):
                    mid = rng.choices(ids, ws)[0]
                    m = modelli[mid]
                    x0, z0, x1, z1 = m['b']
                    largo = x1 - x0
                    if mid in recenti or s + largo > linea.length + 1 or m['civ'] & civici_via.get(via, set()):
                        continue
                    a, b = linea.interpolate(s), linea.interpolate(min(linea.length, s + largo))
                    tx, tz = b.x - a.x, b.y - a.y
                    lung = math.hypot(tx, tz) or 1
                    nx, nz = -tz / lung * lato, tx / lung * lato          # normale verso fuori strada
                    mx, mz = (a.x + b.x) / 2, (a.y + b.y) / 2
                    arretra = rng.uniform(.5, 1.4) if dist < 170 else rng.uniform(.8, 2.9)
                    yaw = math.degrees(math.atan2(nx, nz))               # fronte (-z locale) verso la strada
                    ya = math.radians(yaw)
                    dx, dz = math.cos(ya), -math.sin(ya)                 # +x locale nel mondo
                    off = w / 2 + arretra - z0
                    x = mx + nx * off - dx * (x0 + x1) / 2
                    z = mz + nz * off - dz * (x0 + x1) / 2
                    if nel_bosco(x, z):
                        continue
                    forma = posa(mid, x, z, yaw)
                    if libero(forma):
                        scelto = (mid, x, z, yaw, forma, largo, nx, nz, arretra, (a.x, a.y), (b.x, b.y))
                        break
                if not scelto:
                    s += 1.0
                    continue
                mid, x, z, yaw, forma, largo, nx, nz, arretra, a, b = scelto
                aggiungi_casa(mid, x, z, yaw, forma)
                recenti = (recenti + [mid])[-3:]
                civici_via.setdefault(via, set()).update(modelli[mid]['civ'])
                # legnaia nel cortile dietro
                if rng.random() < .22:
                    prof = modelli[mid]['b'][3] - modelli[mid]['b'][1]
                    k = w / 2 + arretra + prof + rng.uniform(2.6, 4.5)
                    lx, lz = (a[0] + b[0]) / 2 + nx * k, (a[1] + b[1]) / 2 + nz * k
                    f = posa('e09', lx, lz, yaw)
                    if libero(f) and not nel_bosco(lx, lz):
                        aggiungi_casa('e09', lx, lz, yaw, f)
                r = rng.random()
                varco = rng.uniform(.05, .2) if r < .5 else rng.uniform(1.0, 2.6) if r < .86 else rng.uniform(3.2, 5.5)
                varco /= pieno ** 2
                tx, tz = (b[0] - a[0]) / largo, (b[1] - a[1]) / largo
                fx, fz = nx * (w / 2 + .7), nz * (w / 2 + .7)
                if 2.4 <= varco < 9:          # orto o cortile: muretto sul filo strada
                    k = largo + 1.2
                    while k < largo + varco - .8:
                        qx, qz = a[0] + tx * k + fx, a[1] + tz * k + fz
                        if piccolo(qx, qz, .5):
                            arredo('muretto_secco_basso', qx, qz, math.degrees(math.atan2(-tz, tx)), t=1)
                        k += 2.0
                    if rng.random() < .12:
                        qx, qz = a[0] + tx * (largo + varco / 2) + nx * (w / 2 + 1.7), a[1] + tz * (largo + varco / 2) + nz * (w / 2 + 1.7)
                        if piccolo(qx, qz, 1.0):
                            arredo('cassonetto_verde' if rng.random() < .6 else 'cassonetto_grigio', qx, qz, yaw)
                # lampione: sul filo della strada, un lato solo, uno ogni ~28 m
                if lato == 1 and dist < 210:
                    qx, qz = a[0] + nx * (w / 2 + .35), a[1] + nz * (w / 2 + .35)
                    q = Point(qx, qz).buffer(.12)
                    if (all(math.dist((qx, qz), l) > 29 for l in lampioni) and not ZONA.buffer(2).intersects(q)
                            and libero(q)):
                        lampioni.append((qx, qz))
                        arredo('lampione_verde', qx, qz, yaw, luce=1)
                s += largo + varco
    lay['case'] = case
    return lay


if __name__ == '__main__':
    lay = aggiungi(json.loads(USCITA.read_text(encoding='utf-8')))
    USCITA.write_text(json.dumps(lay, separators=(',', ':')), encoding='utf-8')
    print(len(lay['case']), 'case nuove;', sum(1 for a in lay['arredo'] if 'case' in a), 'arredi;',
          sum(1 for a in lay['arredo'] if 'case' in a and 'luce' in a), 'lampioni')
