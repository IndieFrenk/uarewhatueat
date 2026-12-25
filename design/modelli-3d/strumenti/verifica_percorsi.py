"""Verifica che il paese si possa percorrere a piedi. uv run --python 3.13 --with shapely verifica_percorsi.py

Ripete in pianta i collider di Canolo (CanoloMuri.cs, Sentiero.cs, blocchi di canolo_nuova.json) e il terreno oltre i 45 gradi,
li gonfia del raggio del CharacterController (0,35 m) e controlla che dalla bottega si arrivi a tutte le vie con case,
alle porte, alla chiesa, al panificio e al laghetto. Non vede gradini ne' alberi del bosco: la prova vera e' in Play (Passeggiata.cs).
"""
import bisect
import json
import math
from shapely.geometry import Polygon, Point, LineString, box
from shapely.ops import unary_union
from shapely.strtree import STRtree
import verifica_paese as vp

lay, root = vp.layout, vp.root
t = lay['trasformazione']
cs, sn = math.cos(math.radians(t['rot'])), math.sin(math.radians(t['rot']))
osm = json.loads((root / 'canolo_osm.json').read_text())
CONFINE = box(*lay['confine'])
RAGGIO, PARTENZA = .35, Point(3, -3)
GIOCO = box(-66, -100, 66, 8)   # Canolo.Play

def unity(x, z):
    return cs*x + sn*z + t['tx'], sn*x - cs*z + t['tz']

def da_unity(X, Z):
    a, b = X - t['tx'], Z - t['tz']
    return cs*a + sn*b, -(-sn*a + cs*b)

# ---------- terreno (come Canolo.Base) ----------
Q = json.loads((root / 'canolo_quote.json').read_text())
N = Q['n']
gx = [5000*(.12*u + .88*u*abs(u)) for u in (-1 + 2*i/(N-1) for i in range(N))]
gh = [[Q['quote'][f'{i},{j}'] for i in range(N)] for j in range(N)]

def quota(x, z):
    def idx(v): return max(0, min(N-2, bisect.bisect_right(gx, v) - 1))
    i, j = idx(x), idx(z)
    u = max(0, min(1, (x-gx[i])/(gx[i+1]-gx[i])))
    v = max(0, min(1, (z-gx[j])/(gx[j+1]-gx[j])))
    a, b, c, d = gh[j][i], gh[j][i+1], gh[j+1][i], gh[j+1][i+1]
    return a + (b-a)*u + (d-b)*v if u >= v else a + (d-c)*u + (c-a)*v

def liscio(a):
    a = max(0, min(1, a))
    return a*a*(3 - 2*a)

HREF = quota(*da_unity(3, -6)) + .15

def base(X, Z):
    h = quota(*da_unity(X, Z)) - HREF
    h = -.15 + (h + .15)*liscio(math.hypot(max(-40-X, X-46, 0), max(-22-Z, Z-14, 0))/30)
    su = liscio((-15.5 - 5*liscio((X-13.3)/1.5) - Z)/2.6)
    wx = liscio((X-7)/3)*(1 - liscio((X-44)/8))
    return h + 1.2*su*wx*(1 - liscio((-110-Z)/20))

PASSO = 5000/1024   # maglia della heightmap

def ripidi():
    """Triangoli del Terrain (circa) oltre lo slopeLimit di 45 gradi."""
    x0, z0, x1, z1 = CONFINE.bounds
    i0, j0 = int((x0+2500)/PASSO), int((z0+2500)/PASSO)
    nx, nz = int((x1-x0)/PASSO) + 2, int((z1-z0)/PASSO) + 2
    h = [[base(-2500+(i0+i)*PASSO, -2500+(j0+j)*PASSO) for i in range(nx+1)] for j in range(nz+1)]
    out = []
    for j in range(nz):
        for i in range(nx):
            a, b, c, d = h[j][i], h[j][i+1], h[j+1][i], h[j+1][i+1]
            if max(math.hypot(b-a, d-b), math.hypot(d-c, c-a))/PASSO > 1:
                X, Z = -2500+(i0+i)*PASSO, -2500+(j0+j)*PASSO
                out.append(box(X, Z, X+PASSO, Z+PASSO))
    return out

# ---------- ingombri ----------
def posa(forma, x, z, yaw):
    return vp.translate(vp.rotate(forma, -yaw, origin=(0, 0)), x, z)

def dist_rett(r, x, z):
    return Point(x, z).distance(r)

def in_varco(x, z):
    # cancelli aperti davanti alle porte (chiave "varchi"): come Canolo.InVarco
    return any(math.hypot(x-a, z-b) < 2.4 for a, b in lay['varchi'])

def muri():
    """[(nome, poligono)] di tutto cio' che ferma il giocatore."""
    out = []
    def metti(nome, forma):
        if not forma.is_empty:
            out.append((nome, forma))

    reali = {}   # impronte vere dei modelli riusati dalle case (come Canolo.impronte)
    for o in vp.edifici:
        forma = Polygon([(x-o['cx'], z-o['cz']) for x, z in o['pts']])
        reali[o['id']] = vp.rotate(vp.rotate(forma, t['rot'], origin=(0, 0)), o['unity']['yaw'], origin=(0, 0))
    for c in lay['case']:
        punti = list(zip(c['p'][::2], c['p'][1::2]))
        if c['m'] in reali:
            metti('casa '+c['m'], posa(reali[c['m']], c['x'], c['z'], c['yaw']).buffer(0))
            continue
        a = math.radians(c['yaw'])
        for x, z, nx, nz in c.get('i', []):   # come Canolo.Rientra: la sporgenza davanti alla porta non blocca
            porta = posa(Point(x, z), c['x'], c['z'], c['yaw'])
            dx, dz = nx*math.cos(a) + nz*math.sin(a), -nx*math.sin(a) + nz*math.cos(a)
            fuori = [(px-porta.x)*dx + (pz-porta.y)*dz for px, pz in punti]
            if max(fuori) <= 1.5:
                punti = [(px - dx*max(d, 0), pz - dz*max(d, 0)) for (px, pz), d in zip(punti, fuori)]
        metti('casa '+c['m'], Polygon(punti).buffer(0))
    saltati = set(lay['sostituiti'])
    for o in vp.edifici:
        if o['osm'] not in saltati:
            forma = Polygon([(x-o['cx'], z-o['cz']) for x, z in o['pts']]).buffer(0)
            metti('edificio '+o['id'], posa(forma, o['unity']['x'], o['unity']['z'], -t['rot']))
    saltati |= {o['osm'] for o in vp.edifici}
    for o in osm['edifici'] + osm['serre']:
        forma = Polygon([unity(x, z) for x, z in o['pts']]).buffer(0)
        if o['id'] not in saltati and forma.area >= 6:
            metti('edificio OSM %d' % o['id'], forma)
    for w in osm['acque']:
        metti('laghetto', Polygon([unity(x, z) for x, z in w['pts']]).buffer(0))

    for it in lay['arredo']:
        nome, x, z, yaw = it['m'], it['x'], it['z'], it['yaw']
        if 'blocco' in it:
            sx, sz, _, *o = it['blocco']
            ox, oz = o if o else (0, sz/2)
            metti(nome, posa(box(ox-sx/2, oz-sz/2, ox+sx/2, oz+sz/2), x, z, yaw))
            continue
        # come Canolo.MuroArredo
        if any(s in nome for s in ('cordolo', 'piazzale', 'prato_bordo', 'area_picnic', 'parco_giochi', 'scalinata')):
            continue
        if any(s in nome for s in ('muretto', 'steccato', 'siepe', 'recinzione')) and in_varco(x, z):
            continue
        if any(s in nome for s in ('cedro', 'pino', 'castagno', 'ulivo')):
            metti(nome, Point(x, z).buffer(.3, 2))
            continue
        forma = vp.ingombro(nome)
        if 'casa_' in nome:
            a, b, c, d = forma.bounds
            forma = forma.intersection(box(a, 0, c, d))
        metti(nome, posa(vp.scale(forma, it.get('scala', 1), it.get('scala', 1), origin=(0, 0)), x, z, yaw))

    vie = [(w, l) for _, _, w, l in vp.strade(lay)]
    indice = STRtree([l for _, l in vie])
    def su_strada(p):
        return any(vie[k][1].distance(p) < vie[k][0]/2 + .5 for k in indice.query(p.buffer(5)))
    passo_sent = vp.sentiero()
    for f in osm['recinti']:
        linea = LineString([unity(x, z) for x, z in f['pts']])
        n = max(1, round(linea.length/2.5))
        for k in range(n):
            a, b = linea.interpolate(k/n, normalized=True), linea.interpolate((k+1)/n, normalized=True)
            m = Point((a.x+b.x)/2, (a.y+b.y)/2)
            if dist_rett(GIOCO, a.x, a.y) < 3 or passo_sent.distance(m) < 3.8 or su_strada(m) or in_varco(m.x, m.y):
                continue
            metti('recinto %d' % f['id'], LineString([a, b]).buffer(.15, cap_style='flat'))

    for x, z, _, s, *_ in lay['alberi']:
        if -500 < x < 500 and box(-96, -130, 96, 40).contains(Point(x, z)):   # come Bosco.Centro
            metti('tronco', Point(x, z).buffer(.22*s, 2))
    # piazzale della chiesa: sotto i bordi alti del selciato non si passa (Canolo.Platea)
    it = next(a for a in lay['arredo'] if 'piazzale_chiesa' in a['m'])
    a = math.radians(it['yaw'])
    def W(lx, lz):
        return it['x'] + lx*math.cos(a) + lz*math.sin(a), it['z'] - lx*math.sin(a) + lz*math.cos(a)
    w, d, ox, oz = it['fpm']
    y = sum(base(*W(ox+(i/3-1)*w/2, oz+(j/3-1)*d/2)) for i in range(7) for j in range(7))/49 + it.get('dy', 0)
    vert, facce, mat = [], [], ''
    for riga in (root / 'Models/v5/nuova/luoghi/piazzale_chiesa.obj').read_text().splitlines():
        if riga.startswith('v '):
            vert.append(tuple(map(float, riga.split()[1:4])))
        elif riga.startswith('usemtl'):
            mat = riga.split()[1]
        elif riga.startswith('f ') and mat.startswith('selciato'):
            v = [vert[int(k.split('/')[0])-1] for k in riga.split()[1:]]
            facce.append((Polygon([W(-p[0], p[2]) for p in v]).buffer(.02), y + v[0][1]))
    platea = unary_union([f for f, _ in facce])
    for poligono in getattr(platea, 'geoms', [platea]):
        bordo = poligono.exterior
        n = int(bordo.length/2) + 1
        for k in range(n):
            tratto = LineString([bordo.interpolate(k/n, normalized=True), bordo.interpolate((k+1)/n, normalized=True)])
            c = tratto.interpolate(.5, normalized=True)
            if facce[0][1] - base(c.x, c.y) > .35:
                metti('bordo platea', tratto.buffer(.02))

    metti('bottega', box(-.4, -.45, 6.4, 11.5))
    metti('cabina', box(33.45, -14.56, 34.55, -13.48))
    metti('bacheca', box(-6.5, -10.4, -4.3, -9.94))

    # parapetti del sentiero dove e' rialzato (Sentiero.Make)
    p = passo_sent
    n = int(p.length/.6)
    for k in range(n):
        a, b = p.interpolate(k/n, normalized=True), p.interpolate((k+1)/n, normalized=True)
        m = Point((a.x+b.x)/2, (a.y+b.y)/2)
        g = base(m.x, m.y) + .063 + .087*max(0, min(1, m.y+11.65))
        if m.y > -74 and 4.88 - max(0, 78.5-m.x)*.29 - base(m.x, m.y) > .66:
            d = math.hypot(b.x-a.x, b.y-a.y)
            i = max(range(1, len(p.coords)), key=lambda i: -LineString(p.coords[i-1:i+1]).distance(m))
            larg = 1.13 if i > 3 else .87
            for s in (larg, -larg):
                ox, oz = -(b.y-a.y)/d*s, (b.x-a.x)/d*s
                metti('parapetto', LineString([(a.x+ox, a.y+oz), (b.x+ox, b.y+oz)]).buffer(.05))
    return out

# ---------- percorsi ----------
def porte():
    """[(nome, punto a 0,8 m dalla porta)]"""
    out = []
    def metti(nome, pos, yaw, x, z, nx, nz):
        out.append((nome, posa(Point(x + nx*.8, z + nz*.8), pos[0], pos[1], yaw)))
    for k, c in enumerate(lay['case']):
        for q in c.get('i', []):
            metti('porta casa %d %s' % (k, c['m']), (c['x'], c['z']), c['yaw'], *q)
    for o in vp.edifici:
        if o['osm'] not in set(lay['sostituiti']):
            for q in o.get('ingressi', []):
                metti('porta '+o['id'], (o['unity']['x'], o['unity']['z']), o['unity']['yaw'], *q)
    for chiave in ('casa', 'bar'):
        u = lay[chiave]['porta']['uscita']
        out.append(('uscita '+chiave, Point(u['x'], u['z'])))
    return out

def libero(ostacoli, raggio):
    pieno = unary_union([f.buffer(raggio, 3) for f in ostacoli])
    spazio = CONFINE.difference(pieno)
    pezzi = getattr(spazio, 'geoms', [spazio])
    return min(pezzi, key=lambda g: g.distance(PARTENZA))

def controlla(zona, strade_con_case, ingressi):
    guai = []
    for nome, w, linea in strade_con_case:
        dentro = linea.intersection(CONFINE.buffer(-2))
        for tratto in getattr(dentro, 'geoms', [dentro]):
            n = int(tratto.length) if not tratto.is_empty else 0
            persi = [p for p in (tratto.interpolate(k) for k in range(n)) if zona.distance(p) > w/2]
            if persi:
                guai.append(f'via {nome or "senza nome"}: {len(persi)} m chiusi, es. ({persi[0].x:.0f},{persi[0].y:.0f})')
    for nome, p in ingressi:
        if zona.distance(p) > .5:
            guai.append(f'{nome} ({p.x:.1f},{p.y:.1f}) irraggiungibile')
    return guai

def main():
    m = muri()
    ostacoli = [f for _, f in m] + ripidi()
    vie = vp.strade(lay)
    centri = [Point(c['x'], c['z']) for c in lay['case']]
    con_case = [(n, w, l) for n, _, w, l in vie if any(l.distance(c) < 15 for c in centri)]
    linee = unary_union([l for _, _, l in con_case])
    ingressi = [(n, p) for n, p in porte() if linee.distance(p) < 15 or n.startswith('uscita')]
    pan = next(a for a in lay['arredo'] if 'panificio' in a['m'])
    ingressi.append(('forno (cartello)', Point(*vp.sentiero().coords[-1])))
    zona = libero(ostacoli, RAGGIO)
    guai = controlla(zona, con_case, ingressi)
    for nome, forma, quanto in (
            ('chiesa', next(f for n, f in m if 'chiesa' in n), 1.5),
            ('panificio', next(f for n, f in m if 'panificio' in n), 1.5),
            ('laghetto', next(f for n, f in m if n == 'laghetto'), 3)):
        if zona.distance(forma) > quanto:
            guai.append(f'{nome} irraggiungibile (resta a {zona.distance(forma):.1f} m)')
    print(f'{len(m)} ingombri, {len(con_case)} vie con case, {len(ingressi)} porte e mete, confine {lay["confine"]}')
    for g in guai:
        print(g)
    print('problemi:', len(guai))
    # colli di bottiglia: mete che si perdono se serve un varco di 1 m invece di 0,7
    stretti = [g for g in controlla(libero(ostacoli, .5), con_case, ingressi) if g not in guai]
    print('raggiungibili solo per varchi sotto 1 m:', len(stretti))
    for g in stretti:
        print(' ', g)
    passeggiata(zona, con_case)
    return len(guai), zona, m

def passeggiata(zona, con_case):
    """Scrive Resources/passeggiata.json: punti ogni 3 m lungo le vie (spostati nel libero se c'e' un arredo), piu' il sentiero."""
    from shapely.ops import nearest_points
    tratti = []
    percorsi = [('Sentiero della Neve e forno', vp.sentiero())]
    for nome, _, linea in con_case:
        dentro = linea.intersection(CONFINE.buffer(-4))
        percorsi += [(nome or 'senza nome', g) for g in getattr(dentro, 'geoms', [dentro]) if g.length > 3]
    interno = zona.buffer(-.1)
    for nome, linea in percorsi:
        n = max(1, round(linea.length/3))
        punti = [nearest_points(interno, linea.interpolate(k/n, normalized=True))[0] for k in range(n+1)]
        tratti.append({'nome': nome, 'punti': [{'x': round(p.x, 2), 'y': round(p.y, 2)} for p in punti]})
    (root / 'passeggiata.json').write_text(json.dumps({'tratti': tratti}, separators=(',', ':')), encoding='utf-8')

if __name__ == '__main__':
    raise SystemExit(int(main()[0] > 0))
