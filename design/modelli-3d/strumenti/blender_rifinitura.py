"""Rifinitura in Blender dei modelli obj v5 (passo DOPO la generazione Python).

Per ogni .obj (cartella o lista di file):
  - pulizia: vertici fusi PER MATERIALE (mai fra materiali diversi), facce degeneri/doppie e vertici isolati
    tolti, tutto triangolato, avvolgimento corretto (solidi chiusi verso l'esterno; superfici aperte
    coerenti con la maggioranza originale, cosi' i triangoli isolati rovesciati si raddrizzano);
  - normali scritte nell'obj (vn): flat per l'architettura, smooth per angolo (35 gradi) + weighted normals
    sui materiali organici/curvi (SMOOTH, vedi sotto). Unity le importa con normalImportMode=Import;
  - controlli: facce complanari sovrapposte fra materiali diversi (z-fighting) con area e posizione,
    triangoli, bounding box, base a y=0, pivot invariato, usemtl presenti nel .mtl;
  - riscrive l'obj (stesso nome, stesso .mtl INTATTO, stesse coordinate: nessuna rotazione/specchio,
    scritto direttamente nelle coordinate del file senza passare dall'esportatore Blender,
    verificando bbox identico prima/dopo) e scrive rifinitura_report.json / .md.

Uso (dopo gli script *_nuova.py che scrivono design/modelli-3d/obj_v5/nuova/):
  "C:\\Program Files\\Blender Foundation\\Blender 5.1\\blender.exe" -b --factory-startup \\
      --python design/modelli-3d/strumenti/blender_rifinitura.py -- \\
      design/modelli-3d/obj_v5/nuova \\
      --copia-in Assets/Resources/Models/v5/nuova
Opzioni: --solo PAT.. (solo questi nomi, fnmatch sul nome senza estensione), --escludi PAT.. (in piu' agli
IN_LAVORAZIONE), --tutto (ignora IN_LAVORAZIONE), --solo-report (non scrive nulla), --report DIR,
--copia-in DIR (copia gli obj rifiniti, mantenendo il percorso relativo a ".../nuova", senza toccare i .meta).
Idempotente: rilanciarlo su un obj gia' rifinito da' lo stesso risultato.
"""
import argparse
import fnmatch
import json
import math
import os
import shutil
import sys
import time
from collections import defaultdict

import bmesh
import bpy
import numpy as np

# modelli che un altro agent sta rifacendo: saltati finche' non c'e' --tutto
VERSO_ORIGINALE = False
IN_LAVORAZIONE = []  # modelli in rifacimento da saltare (vuota: tutto stabile)
# prefissi di materiale con shading smooth per angolo (organico/curvo: chiome, tronchi, coppi, ringhiere, pali).
# Tutto il resto (intonaco, pietra, mattone, cemento, liscio, vetro...) e' flat.
SMOOTH = {'aghi', 'corteccia', 'crosta', 'gomma', 'tessuto', 'erba', 'terra', 'metallo', 'tegole', 'legno', 'cartone'}
ANGOLO = math.radians(35)
EPS_FUSIONE = 1e-4      # 0.1 mm
EPS_PIANO = 0.004       # 4 mm: sotto questa distanza due facce parallele litigano nello z-buffer
AREA_MIN_ZF = 1e-6      # m2
REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', '..'))


def prefisso(mat):
    return mat.split('_')[0]


# ---------------------------------------------------------------- lettura obj
def leggi_obj(path):
    V, T, gruppi, ordine, cur, mtllib, nome = [], [], defaultdict(list), [], None, None, None
    commento = ''
    with open(path, encoding='utf-8') as f:
        for r in f:
            if r.startswith('v '):
                V.append(tuple(float(x) for x in r.split()[1:4]))
            elif r.startswith('vt '):
                T.append(tuple(float(x) for x in r.split()[1:3]))
            elif r.startswith('f '):
                fc = []
                for tok in r.split()[1:]:
                    p = tok.split('/')
                    fc.append((int(p[0]) - 1, int(p[1]) - 1 if len(p) > 1 and p[1] else 0))
                gruppi[cur].append(fc)
            elif r.startswith('usemtl'):
                cur = r.split()[1]
                if cur not in gruppi:
                    ordine.append(cur)
                gruppi.setdefault(cur, [])
            elif r.startswith('mtllib'):
                mtllib = r.split(None, 1)[1].strip()
            elif r.startswith('o '):
                nome = r.split(None, 1)[1].strip()
            elif r.startswith('#') and not commento:
                commento = r.strip()
    return dict(V=V, T=T, gruppi=gruppi, ordine=ordine, mtllib=mtllib, nome=nome, commento=commento)


def tri_equiv(gruppi):
    return sum(max(len(fc) - 2, 0) for fs in gruppi.values() for fc in fs)


# ---------------------------------------------------------------- z-fighting
def triangoli_zf(per_mat):
    """per_mat: {materiale: [(p0,p1,p2) ...]} -> lista di tuple (matidx, pts, n, area, bbox)."""
    out = []
    for mi, (mat, tris) in enumerate(per_mat.items()):
        for p in tris:
            n = np.cross(np.subtract(p[1], p[0]), np.subtract(p[2], p[0]))
            ln = float(np.linalg.norm(n))
            if ln < 2e-9 or max(q[1] for q in p) <= 0.002:   # degenere, o sotto il suolo (non si vede)
                continue
            bb = (tuple(min(q[i] for q in p) for i in range(3)), tuple(max(q[i] for q in p) for i in range(3)))
            out.append((mi, p, n / ln, ln / 2, bb))
    return out


def clip_area(sub, clip):
    """Area e centroide 2D dell'intersezione fra due triangoli 2D (Sutherland-Hodgman)."""
    def orient(t):
        a = (t[1][0] - t[0][0]) * (t[2][1] - t[0][1]) - (t[1][1] - t[0][1]) * (t[2][0] - t[0][0])
        return t if a > 0 else [t[0], t[2], t[1]]
    poly, clip = list(orient(sub)), orient(clip)
    for i in range(3):
        a, b = clip[i], clip[(i + 1) % 3]
        if not poly:
            return 0.0, None

        def lato(p):
            return (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0])
        nuovo = []
        for j in range(len(poly)):
            p, q = poly[j], poly[(j + 1) % len(poly)]
            lp, lq = lato(p), lato(q)
            if lp >= 0:
                nuovo.append(p)
            if (lp >= 0) != (lq >= 0):
                t = lp / (lp - lq)
                nuovo.append((p[0] + t * (q[0] - p[0]), p[1] + t * (q[1] - p[1])))
        poly = nuovo
    if len(poly) < 3:
        return 0.0, None
    ar = 0.0
    for j in range(len(poly)):
        p, q = poly[j], poly[(j + 1) % len(poly)]
        ar += p[0] * q[1] - q[0] * p[1]
    return abs(ar) / 2, None


def zfighting(per_mat):
    """Coppie di materiali con facce complanari sovrapposte, stesso verso. -> (area totale, lista ordinata)."""
    nomi = list(per_mat)
    tris = triangoli_zf(per_mat)
    cella, griglia, grandi = 0.5, defaultdict(list), []
    for k, (mi, p, n, ar, bb) in enumerate(tris):
        r = [range(int(math.floor((bb[0][i] - EPS_PIANO) / cella)), int(math.floor((bb[1][i] + EPS_PIANO) / cella)) + 1)
             for i in range(3)]
        if len(r[0]) * len(r[1]) * len(r[2]) > 600:
            grandi.append(k)
            continue
        for ix in r[0]:
            for iy in r[1]:
                for iz in r[2]:
                    griglia[(ix, iy, iz)].append(k)
    coppie, visti = defaultdict(lambda: [0.0, []]), set()

    def prova(a, b):
        if (a, b) in visti:
            return
        visti.add((a, b))
        ma, pa, na, ara, bba = tris[a]
        mb, pb, nb, arb, bbb = tris[b]
        if ma == mb or na @ nb < 0.995:
            return
        if any(bba[1][i] < bbb[0][i] - EPS_PIANO or bbb[1][i] < bba[0][i] - EPS_PIANO for i in range(3)):
            return
        if max(abs(na @ (np.subtract(q, pa[0]))) for q in pb) > EPS_PIANO:
            return
        ax = int(np.argmax(np.abs(na)))
        idx = [i for i in range(3) if i != ax]
        ar, _ = clip_area([(q[idx[0]], q[idx[1]]) for q in pa], [(q[idx[0]], q[idx[1]]) for q in pb])
        if ar < AREA_MIN_ZF:
            return
        chiave = tuple(sorted((nomi[ma], nomi[mb])))
        e = coppie[chiave]
        e[0] += ar
        e[1].append((ar, [round(float(x), 2) for x in np.mean(pa if ara <= arb else pb, axis=0)]))

    for celle in griglia.values():
        for i, a in enumerate(celle):
            for b in celle[i + 1:]:
                prova(min(a, b), max(a, b))
    for g in grandi:
        for k in range(len(tris)):
            if k != g:
                prova(min(g, k), max(g, k))
    lista = []
    for (m1, m2), (ar, pos) in coppie.items():
        pos.sort(key=lambda t: -t[0])
        lista.append(dict(materiali=[m1, m2], area_m2=round(ar, 4), n_coppie_tri=len(pos),
                          dove=[dict(area_m2=round(a, 4), xyz=p) for a, p in pos[:3]]))
    lista.sort(key=lambda d: -d['area_m2'])
    return round(sum(d['area_m2'] for d in lista), 4), lista


# ---------------------------------------------------------------- pulizia per materiale
def componenti(bm):
    visti, comp = set(), []
    for f in bm.faces:
        if f in visti:
            continue
        pila, c = [f], []
        visti.add(f)
        while pila:
            x = pila.pop()
            c.append(x)
            for e in x.edges:
                for y in e.link_faces:
                    if y not in visti:
                        visti.add(y)
                        pila.append(y)
        comp.append(c)
    return comp


def volume(faces):
    v = 0.0
    for f in faces:
        a, b, c = [x.co for x in f.verts]
        v += a.dot(b.cross(c)) / 6
    return v


def pulisci_materiale(mat, facce, V, T, stat):
    """Costruisce il bmesh del materiale, lo ripulisce e lo orienta. Ritorna il bmesh (triangolato)."""
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new('UVMap')
    vmap, uvdi = {}, []
    for fc in facce:
        if len(set(vi for vi, _ in fc)) < 3:
            stat['facce_degeneri'] += 1
            continue
        vs = []
        for vi, _ in fc:
            if vi not in vmap:
                vmap[vi] = bm.verts.new(V[vi])
            vs.append(vmap[vi])
        try:
            f = bm.faces.new(vs)
        except ValueError:      # stessa faccia gia' presente
            stat['facce_doppie'] += 1
            continue
        for lp, (_, ti) in zip(f.loops, fc):
            lp[uvl].uv = T[ti] if ti < len(T) else (0, 0)
    n0 = len(bm.verts)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=EPS_FUSIONE)
    stat['vertici_fusi'] += n0 - len(bm.verts)
    bm.verts.ensure_lookup_table()
    # facce con area nulla o vertici ripetuti dopo la fusione
    brutte = [f for f in bm.faces if f.calc_area() < 1e-9 or len(set(f.verts)) < 3]
    stat['facce_degeneri'] += len(brutte)
    bmesh.ops.delete(bm, geom=brutte, context='FACES')
    # doppioni esatti (stessi vertici, stesso verso); le coppie a verso opposto sono foglie a due lati: restano
    bm.verts.index_update()
    bm.normal_update()
    viste, doppie = {}, []
    for f in bm.faces:
        k = tuple(sorted(v.index for v in f.verts))
        d = viste.get(k)
        if d is not None and f.normal.dot(d.normal) > 0:
            doppie.append(f)
        else:
            viste[k] = f
    stat['facce_doppie'] += len(doppie)
    bmesh.ops.delete(bm, geom=doppie, context='FACES')
    sciolti = [v for v in bm.verts if not v.link_faces]
    stat['vertici_isolati'] += len(sciolti)
    bmesh.ops.delete(bm, geom=sciolti, context='VERTS')
    bmesh.ops.triangulate(bm, faces=bm.faces[:], quad_method='BEAUTY', ngon_method='BEAUTY')
    bm.normal_update()
    # avvolgimento (--verso-originale: superfici gia' orientate dal generatore, il ricalcolo ne rovescerebbe alcune)
    for comp in ([] if VERSO_ORIGINALE else componenti(bm)):
        edges = {e for f in comp for e in f.edges}
        molt = max(len(e.link_faces) for e in edges)
        if molt > 2:
            continue                    # soup non-manifold: non si tocca
        chiuso = all(len(e.link_faces) == 2 for e in edges)
        if chiuso and abs(volume(comp)) < 1e-6:
            continue                    # lamina a due lati: nessun "esterno" definito
        prima = {f: f.normal.copy() for f in comp}
        bmesh.ops.recalc_face_normals(bm, faces=comp)
        bm.normal_update()
        girate = [f for f in comp if f.normal.dot(prima[f]) < 0]
        if not chiuso and len(girate) * 2 > len(comp):
            bmesh.ops.reverse_faces(bm, faces=comp)     # superficie aperta: vince l'orientamento originale
            girate = [f for f in comp if f.normal.dot(prima[f]) < 0]
        stat['triangoli_girati_chiusi' if chiuso else 'triangoli_girati_aperti'] += len(girate)
    bm.normal_update()
    return bm


def imposta_shading(bm, smooth):
    for f in bm.faces:
        f.smooth = smooth
    if not smooth:
        return
    for e in bm.edges:
        lf = len(e.link_faces)
        if lf > 2 or (lf == 2 and e.calc_face_angle(0.0) > ANGOLO):
            e.smooth = False


def estrai_dati(bm, smooth, nome):
    """bm -> (pos[N,3], loops_v[M], uv[M,2], normali[M,3]) con le normali di Blender (weighted se smooth)."""
    me = bpy.data.meshes.new(nome)
    bm.to_mesh(me)
    ob = bpy.data.objects.new(nome, me)
    bpy.context.scene.collection.objects.link(ob)
    if smooth:
        m = ob.modifiers.new('wn', 'WEIGHTED_NORMAL')
        m.mode = 'FACE_AREA_WITH_ANGLE'
        m.keep_sharp = True
        m.weight = 50
    bpy.context.view_layer.update()
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    em = ev.to_mesh()
    nv, nl = len(em.vertices), len(em.loops)
    pos = np.zeros(nv * 3, dtype=np.float32)
    em.vertices.foreach_get('co', pos)
    lv = np.zeros(nl, dtype=np.int32)
    em.loops.foreach_get('vertex_index', lv)
    nrm = np.zeros(nl * 3, dtype=np.float32)
    em.corner_normals.foreach_get('vector', nrm)
    uv = np.zeros(nl * 2, dtype=np.float32)
    em.uv_layers[0].uv.foreach_get('vector', uv)
    assert nl == 3 * len(em.polygons), 'mesh non triangolato'
    ev.to_mesh_clear()
    bpy.data.objects.remove(ob)
    bpy.data.meshes.remove(me)
    return pos.reshape(-1, 3), lv, uv.reshape(-1, 2), nrm.reshape(-1, 3)


# ---------------------------------------------------------------- scrittura
def fmt(x, nd):
    s = ('%.*f' % (nd, x)).rstrip('0').rstrip('.')
    return '0' if s in ('-0', '') else s


def scrivi_obj(path, dati, blocchi):
    """blocchi: lista (materiale, pos, lv, uv, nrm). Scrive v/vt/vn globali e poi usemtl+f."""
    vi, ti, ni = {}, {}, {}
    v_l, t_l, n_l, out_blocchi = [], [], [], []
    for mat, pos, lv, uv, nrm in blocchi:
        base_v = {}
        facce = []
        for k in range(len(lv)):
            a = int(lv[k])
            if a not in base_v:
                p = tuple(fmt(float(x), 5) for x in pos[a])
                base_v[a] = len(v_l) + 1
                v_l.append('v ' + ' '.join(p))
            tk = tuple(fmt(float(x), 5) for x in uv[k])
            if tk not in ti:
                ti[tk] = len(t_l) + 1
                t_l.append('vt ' + ' '.join(tk))
            n = nrm[k] / (np.linalg.norm(nrm[k]) or 1)
            nk = tuple(fmt(float(x), 4) for x in n)
            if nk not in ni:
                ni[nk] = len(n_l) + 1
                n_l.append('vn ' + ' '.join(nk))
            facce.append((base_v[a], ti[tk], ni[nk]))
        out_blocchi.append((mat, facce))
    righe = [dati['commento'] or '# {}'.format(dati['nome']), 'mtllib ' + dati['mtllib'], 'o ' + dati['nome']]
    righe += v_l + t_l + n_l
    for mat, facce in out_blocchi:
        righe.append('usemtl ' + mat)
        for k in range(0, len(facce), 3):
            righe.append('f ' + ' '.join('{}/{}/{}'.format(*facce[k + j]) for j in range(3)))
    tmp = path + '.tmp'
    with open(tmp, 'w', encoding='utf-8', newline='\n') as f:
        f.write('\n'.join(righe) + '\n')
    os.replace(tmp, path)
    return len(v_l), len(t_l), len(n_l)


def bbox_di(V, usati=None):
    P = np.array([V[i] for i in usati] if usati is not None else V, dtype=float)
    return P.min(axis=0), P.max(axis=0)


def mtl_materiali(path_obj, mtllib):
    p = os.path.join(os.path.dirname(path_obj), mtllib or '')
    if not mtllib or not os.path.isfile(p):
        return None
    return {r.split(None, 1)[1].strip() for r in open(p, encoding='utf-8') if r.startswith('newmtl')}


# ---------------------------------------------------------------- un modello
def rifinisci(path, scrivi=True):
    t0 = time.time()
    d = leggi_obj(path)
    V, T = d['V'], d['T']
    usati = {vi for fs in d['gruppi'].values() for fc in fs for vi, _ in fc}
    prima = dict(vertici=len(V), triangoli=tri_equiv(d['gruppi']), vertici_isolati_file=len(V) - len(usati),
                 materiali=len(d['ordine']))
    bb0 = bbox_di(V, usati)
    per_mat_raw = {}    # triangola i quad/poligoni del file originale (z-fighting e area "prima")
    for m, fs in d['gruppi'].items():
        tl = []
        for fc in fs:
            for k in range(1, len(fc) - 1):
                tl.append((V[fc[0][0]], V[fc[k][0]], V[fc[k + 1][0]]))
        per_mat_raw[m] = tl
    zf_area0, zf0 = zfighting(per_mat_raw)
    prima['zfighting_area_m2'] = zf_area0
    prima['zfighting_coppie'] = len(zf0)

    stat = defaultdict(int)
    blocchi, per_mat_dopo = [], {}
    area_prima = defaultdict(float)
    for m, tl in per_mat_raw.items():
        for p in tl:
            area_prima[m] += float(np.linalg.norm(np.cross(np.subtract(p[1], p[0]), np.subtract(p[2], p[0])))) / 2
    for m in d['ordine']:
        smooth = prefisso(m) in SMOOTH
        bm = pulisci_materiale(m, d['gruppi'][m], V, T, stat)
        imposta_shading(bm, smooth)
        stat['smooth_tri' if smooth else 'flat_tri'] += len(bm.faces)
        pos, lv, uv, nrm = estrai_dati(bm, smooth, m)
        bm.free()
        blocchi.append((m, pos, lv, uv, nrm))
        per_mat_dopo[m] = [tuple(tuple(float(x) for x in pos[lv[k + j]]) for j in range(3)) for k in range(0, len(lv), 3)]
    zf_area1, zf1 = zfighting(per_mat_dopo)
    area_dopo = {m: sum(float(np.linalg.norm(np.cross(np.subtract(p[1], p[0]), np.subtract(p[2], p[0])))) / 2
                        for p in tl) for m, tl in per_mat_dopo.items()}

    tmp = path + '.nuovo'
    nv, nt, nn = scrivi_obj(tmp, d, blocchi)
    d2 = leggi_obj(tmp)
    usati2 = {vi for fs in d2['gruppi'].values() for fc in fs for vi, _ in fc}
    bb1 = bbox_di(d2['V'], usati2)
    err_bb = float(max(np.abs(bb0[0] - bb1[0]).max(), np.abs(bb0[1] - bb1[1]).max()))
    tot0, tot1 = sum(area_prima.values()), sum(area_dopo.values())
    avvisi = []
    if err_bb > 1e-3:
        avvisi.append('bbox cambiato di {:.4f} m'.format(err_bb))
    if tot0 and abs(tot1 - tot0) / tot0 > 0.01:
        avvisi.append('area superficie cambiata del {:.1f}%'.format(100 * (tot1 - tot0) / tot0))
    if set(d2['ordine']) != set(d['ordine']):
        avvisi.append('usemtl cambiati')
    mats = mtl_materiali(path, d['mtllib'])
    if mats is None:
        avvisi.append('mtllib mancante: ' + str(d['mtllib']))
    elif set(d['ordine']) - mats:
        avvisi.append('usemtl non definiti nel mtl: ' + ', '.join(sorted(set(d['ordine']) - mats)))
    # sotto zero va bene (fondazione/zoccolo interrato, fino a 1.05 m); sopra zero il modello galleggia
    if bb1[0][1] > 0.01 or bb1[0][1] < -1.05:
        avvisi.append('base a y={:.3f} (attesa 0, o fondazione interrata fino a -1.05)'.format(bb1[0][1]))
    if err_bb > 1e-3 or avvisi and 'usemtl cambiati' in avvisi:
        scrivi = False
        avvisi.append('NON riscritto')
    if scrivi:
        os.replace(tmp, path)
    else:
        os.remove(tmp)
    dopo = dict(vertici=nv, uv=nt, normali=nn, triangoli=sum(len(b[2]) // 3 for b in blocchi),
                zfighting_area_m2=zf_area1, zfighting_coppie=len(zf1))
    return dict(file=os.path.relpath(path, REPO).replace('\\', '/'), prima=prima, dopo=dopo,
                pulizia={k: stat[k] for k in ('vertici_fusi', 'vertici_isolati', 'facce_degeneri', 'facce_doppie',
                                              'triangoli_girati_chiusi', 'triangoli_girati_aperti')},
                shading=dict(flat_tri=stat['flat_tri'], smooth_tri=stat['smooth_tri']),
                bbox_min=[round(float(x), 3) for x in bb1[0]], bbox_max=[round(float(x), 3) for x in bb1[1]],
                bbox_err_m=round(err_bb, 6), area_superficie_prima=round(tot0, 2), area_superficie_dopo=round(tot1, 2),
                zfighting=zf1[:8], avvisi=avvisi, secondi=round(time.time() - t0, 1))


# ---------------------------------------------------------------- main
def raccogli(ingressi):
    out = []
    for p in ingressi:
        p = os.path.abspath(p)
        if os.path.isdir(p):
            for r, _, fs in os.walk(p):
                out += [os.path.join(r, f) for f in fs if f.endswith('.obj')]
        elif p.endswith('.obj'):
            out.append(p)
    return sorted(set(out))


def percorso_rel_nuova(p):
    parti = os.path.normpath(p).split(os.sep)
    return os.path.join(*parti[parti.index('nuova') + 1:]) if 'nuova' in parti else os.path.basename(p)


def scrivi_md(path, righe):
    n = len(righe)
    s = lambda a, b: sum(r[a][b] for r in righe)
    md = ['# Rifinitura Blender degli obj v5', '',
          '{} modelli. Vertici {} -> {}, triangoli {} -> {}, z-fighting (area) {:.3f} -> {:.3f} m2 '
          '({} -> {} coppie di materiali).'.format(
              n, s('prima', 'vertici'), s('dopo', 'vertici'), s('prima', 'triangoli'), s('dopo', 'triangoli'),
              s('prima', 'zfighting_area_m2'), s('dopo', 'zfighting_area_m2'),
              s('prima', 'zfighting_coppie'), s('dopo', 'zfighting_coppie')),
          'Girati: {} triangoli su solidi chiusi, {} su superfici aperte. Fusi {} vertici, tolte {} facce degeneri, {} doppie.'.format(
              sum(r['pulizia']['triangoli_girati_chiusi'] for r in righe), sum(r['pulizia']['triangoli_girati_aperti'] for r in righe),
              sum(r['pulizia']['vertici_fusi'] for r in righe), sum(r['pulizia']['facce_degeneri'] for r in righe),
              sum(r['pulizia']['facce_doppie'] for r in righe)), '']
    avv = [r for r in righe if r['avvisi']]
    if avv:
        md += ['## Avvisi', ''] + ['- `{}`: {}'.format(r['file'], '; '.join(r['avvisi'])) for r in avv] + ['']
    zf = [r for r in righe if r['zfighting']]
    md += ['## Z-fighting (dopo)', '', 'Facce complanari (<4 mm) sovrapposte fra materiali diversi, stesso verso. '
           'Area = somma delle sovrapposizioni; xyz = baricentro del triangolo minore nelle coordinate del modello.', '']
    for r in sorted(zf, key=lambda r: -r['dopo']['zfighting_area_m2']):
        md.append('- `{}` {:.3f} m2'.format(r['file'], r['dopo']['zfighting_area_m2']))
        for z in r['zfighting'][:4]:
            md.append('  - {} / {}: {} m2 (es. a {})'.format(z['materiali'][0], z['materiali'][1], z['area_m2'], z['dove'][0]['xyz']))
    md += ['', '## Tabella', '', '| modello | vert | tri | tri prima | z-fight m2 | girati | bbox min..max |', '|---|---|---|---|---|---|---|']
    for r in righe:
        md.append('| {} | {}->{} | {} | {} | {}->{} | {} | {}..{} |'.format(
            r['file'].split('/nuova/')[-1], r['prima']['vertici'], r['dopo']['vertici'], r['dopo']['triangoli'],
            r['prima']['triangoli'], r['prima']['zfighting_area_m2'], r['dopo']['zfighting_area_m2'],
            r['pulizia']['triangoli_girati_chiusi'] + r['pulizia']['triangoli_girati_aperti'], r['bbox_min'], r['bbox_max']))
    open(path, 'w', encoding='utf-8').write('\n'.join(md) + '\n')


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('ingressi', nargs='+')
    ap.add_argument('--solo', nargs='*', default=[])
    ap.add_argument('--escludi', nargs='*', default=[])
    ap.add_argument('--tutto', action='store_true')
    ap.add_argument('--solo-report', action='store_true')
    ap.add_argument('--report', default=os.path.join(REPO, 'design', 'paese_canolo_nuova', 'confronto', 'blender'))
    ap.add_argument('--copia-in')
    ap.add_argument('--verso-originale', action='store_true')
    a = ap.parse_args(sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else [])
    global VERSO_ORIGINALE
    VERSO_ORIGINALE = a.verso_originale
    esclusi = a.escludi + ([] if a.tutto else IN_LAVORAZIONE)
    righe = []
    for p in raccogli(a.ingressi):
        nome = os.path.splitext(os.path.basename(p))[0]
        if (a.solo and not any(fnmatch.fnmatch(nome, s) for s in a.solo)) or any(fnmatch.fnmatch(nome, s) for s in esclusi):
            continue
        r = rifinisci(p, scrivi=not a.solo_report)
        righe.append(r)
        print('{:60s} v {:>6}->{:<6} tri {:>6}->{:<6} zf {:>7}->{:<7} {}'.format(
            r['file'].split('/nuova/')[-1], r['prima']['vertici'], r['dopo']['vertici'], r['prima']['triangoli'],
            r['dopo']['triangoli'], r['prima']['zfighting_area_m2'], r['dopo']['zfighting_area_m2'],
            '; '.join(r['avvisi'])), flush=True)
        if a.copia_in and not a.solo_report and 'NON riscritto' not in r['avvisi']:
            dst = os.path.join(a.copia_in, percorso_rel_nuova(p))
            if os.path.isdir(os.path.dirname(dst)):
                shutil.copyfile(p, dst)
    if righe:
        os.makedirs(a.report, exist_ok=True)
        json.dump(righe, open(os.path.join(a.report, 'rifinitura_report.json'), 'w', encoding='utf-8'), indent=1)
        scrivi_md(os.path.join(a.report, 'rifinitura_report.md'), righe)


if __name__ == '__main__':
    main()
