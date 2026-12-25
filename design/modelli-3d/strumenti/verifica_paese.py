"""Verifica in pianta prima della fusione Unity. uv run --with shapely verifica_paese.py

Impronte a terra, non intersezioni tra singoli triangoli. Esclude elementi lineari
continui (siepi, recinti, cordoli), sporti, chiome e accessori fissati al muro.
Per le case nuove (chiave "case") controlla in piu' casa/casa, casa/strada, casa/sentiero,
e la zona intoccabile di Viale Europa (i civici doppi li evita case_nuove.py).
"""
from pathlib import Path
import math
import json
import re
from functools import lru_cache
from shapely.geometry import Polygon, Point, box, MultiPoint, LineString
from shapely.affinity import rotate, translate, scale
from shapely.strtree import STRtree

root = Path(__file__).resolve().parents[3] / 'Assets/Resources'
layout = json.loads((root / 'canolo_nuova.json').read_text(encoding='utf8'))
models = root / 'Models/v5'
edifici = json.loads((models / 'nuova/edifici/edifici.json').read_text(encoding='utf8'))['edifici']
forme, nomi = [], []
LARGHEZZE = {'tertiary': 6.0, 'residential': 4.6, 'unclassified': 4.8, 'service': 3.2, 'track': 3.0, 'footway': 1.6}

def metti(nome, forma, x, z, yaw):
    if forma.is_empty:
        return
    forme.append(translate(rotate(forma, -yaw, origin=(0, 0)), x, z))
    nomi.append(f'{nome} ({x:.1f},{z:.1f})')

@lru_cache(None)
def ingombro(nome):
    # Proiezione dei vertici nella fascia pedonale, senza cornicioni o chiome.
    for n in nome.split('|'):
        path = models / (n+'.obj')
        if path.exists():
            break
    punti = []
    for line in path.read_text().splitlines():
        if line.startswith('v '):
            x,y,z = map(float,line.split()[1:4])
            if -.2 <= y <= 2.2:
                punti.append((-x,z))
    return MultiPoint(punti).convex_hull

def strade(lay):
    """Tutte le strade come in Canolo.Strade: quelle del layout piu' quelle OSM fuori dalla zona. [(nome, tipo, larghezza, LineString)]."""
    t = lay['trasformazione']
    cs, sn = math.cos(math.radians(t['rot'])), math.sin(math.radians(t['rot']))
    zx, zz, r = lay['zona']['cx'], lay['zona']['cz'], lay['zona']['r']
    out = [(s['nome'], s['hw'], s['w'] or LARGHEZZE.get(s['hw'], 1.4), LineString(s['pts'])) for s in lay['strade']]
    for s in json.loads((root / 'canolo_osm.json').read_text())['strade']:
        hw = s['tag'].get('highway', '')
        pts = [(cs*x + sn*z + t['tx'], sn*x - cs*z + t['tz']) for x, z in s['pts']]
        run = []
        for a, b in zip(pts, pts[1:] + [None]) if len(pts) > 1 else []:
            dentro = b is None or math.hypot((a[0]+b[0])/2 - zx, (a[1]+b[1])/2 - zz) < r
            if dentro:
                if len(run) > 1:
                    out.append((s['tag'].get('name', ''), hw, LARGHEZZE.get(hw, 1.4), LineString(run)))
                run = []
                continue
            run = run or [a]
            run.append(b)
    return out

def sentiero():
    testo = (root.parent / 'src/Game/World/Sentiero.cs').read_text(encoding='utf8')
    blocco = testo[testo.index('new Vector2'):testo.index('};', testo.index('new Vector2'))]
    return LineString([(float(x), float(z)) for x, z in re.findall(r'new Vector2\(([-\d.]+)f?,\s*([-\d.]+)f?\)', blocco)])

def verifica(silenzio=False):
    forme.clear()
    nomi.clear()
    t = layout['trasformazione']
    skip = set(layout['sostituiti'])
    for o in edifici:
        if o['osm'] in skip:
            continue
        metti(o['id'], Polygon([(x-o['cx'],z-o['cz']) for x,z in o['pts']]).buffer(0), o['unity']['x'], o['unity']['z'], -t['rot'])
        u = o['unity']
        for x,z,nx,nz in o.get('ingressi', []):
            # Inviluppo massimo di sedia, cassa o vaso in CanoloDettagli.Ingresso.
            yaw = math.degrees(math.atan2(-nx,-nz))
            oggetto = translate(rotate(box(.68,-.56,1.28,-.10),-yaw,origin=(0,0)), x,z)
            metti('arredo '+o['id'], oggetto, u['x'], u['z'], u['yaw'])
    skip.update(o['osm'] for o in edifici)
    osm = json.loads((root / 'canolo_osm.json').read_text())
    for o in osm['edifici'] + osm['serre']:
        if o['id'] not in skip:
            metti(str(o['id']), Polygon([(x,-z) for x,z in o['pts']]).buffer(0), t['tx'], t['tz'], -t['rot'])
    for it in layout['arredo']:
        nome=it['m']
        if any(s in nome for s in ('cordolo','muretto','steccato','siepe','recinzione','piazzale','prato_bordo')):
            continue
        forma = ingombro(nome)
        if 'casa_' in nome:
            forma = box(forma.bounds[0]+.025,0,forma.bounds[2]-.025,forma.bounds[3])
            if 'schiera_' in nome:
                n = int(nome.split('schiera_')[1][0])
                lato = 1 if n in (0,2,5) else -1
                dx = -lato * (1.55 if n>=4 else 1.75)
            else:
                dx, lato = (2.3,-1) if 'ocra' in nome else (.525,1)
            x = dx + lato*1.48
            metti('arredo viale',box(x-.30,-.56,x+.30,-.1),it['x'],it['z'],it['yaw'])
            metti('vaso viale',Point(x+lato*.63,-.33).buffer(.24),it['x'],it['z'],it['yaw'])
        metti(nome.split('|')[0],scale(forma,it.get('scala',1),it.get('scala',1),origin=(0,0)),it['x'],it['z'],it['yaw'])
    metti('bottega',box(-.4,-.45,6.4,11.5),0,0,0)
    metti('cabina',box(-.55,-.06,.55,1.02),34,-14.5,0)
    metti('bacheca',box(-1.1,-.23,1.1,.23),-5.4,-10.17,0)
    for x,z,_,s,*_ in layout['alberi']:
        metti('tronco',Point(0,0).buffer(.22*s),x,z,0)
    nuove = len(forme)
    for c in layout.get('case', []):
        metti('casa nuova '+c['m'], ingombro('nuova/edifici/'+c['m']), c['x'], c['z'], c['yaw'])
    indice = STRtree(forme)
    errori = 0
    if not silenzio:
        print(len(forme),'impronte, di cui case nuove', len(forme)-nuove)
    for i, a in enumerate(forme):
        for j in indice.query(a):
            if j <= i:
                continue
            area = a.intersection(forme[j]).area
            if area > .015:
                errori += 1
                if not silenzio:
                    print(nomi[i],nomi[j],round(area,3),'m2')
    if layout.get('case'):
        vie = [l.buffer(w/2, cap_style='flat') for _, _, w, l in strade(layout)]
        vie_idx, passo, zona = STRtree(vie), sentiero().buffer(1.5), box(-62, -100, 58, 14)
        conta = dict(strada=0, sentiero=0, zona=0)
        for i in range(nuove, len(forme)):
            a = forme[i]
            guai = dict(strada=any(vie[j].intersection(a).area > .015 for j in vie_idx.query(a)),
                        sentiero=a.intersects(passo), zona=a.intersects(zona))
            for k, v in guai.items():
                if v:
                    conta[k] += 1
                    errori += 1
                    if not silenzio:
                        print(nomi[i], 'su', k)
        if not silenzio:
            print('case nuove su strada/sentiero/zona intoccabile:', conta)
    return errori

if __name__ == '__main__':
    n = verifica()
    print('sovrapposizioni totali:', n)
    raise SystemExit(int(n > 0))
