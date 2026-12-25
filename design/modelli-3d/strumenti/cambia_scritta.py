"""Cambia una scritta piatta dentro un obj gia' fatto, senza rigenerarlo: ritrova le lettere vecchie, ne ricava la posa, mette le nuove.
python cambia_scritta.py file.obj materiale "TESTI|IN|ORDINE" VECCHIO NUOVO, con la geometria dei testi letta da SCRITTE."""
import sys, numpy as np
from edifici_v5 import piatta

SCRITTE = {  # come nei generatori: testo -> (cx, y, altezza), nell'ordine in cui sono state aggiunte
    'area_picnic': ('liscio_3a2415', [('PINETA', 0, 1.6, .2), ('CANOLO NUOVO', 0, 1.36, .15)]),
    'chiesa_madonna_della_neve': ('liscio_1f1c18', [('A RICORDO', -4.15, 2.22, .13), ('DELLA ALLUVIONE', -4.15, 2.02, .095), ('MCMLI', -4.15, 1.82, .13), ('CANOLO', -4.15, 1.62, .1)]),
}

class Raccogli:
    def __init__(s): s.t = []
    def add(s, mat, tinta, v, f): s.t += [[v[i] for i in q] for q in f]

def lettere(testo, cx, y, h):
    m = Raccogli(); px = h / 7; piatta(m, testo, cx - (len(testo) * 6 * px - px) / 2, y, 0, px, ''); return np.array(m.t)

def cambia(percorso, nome, vecchio, nuovo):
    mat, testi = SCRITTE[nome]
    raw = open(percorso, encoding='utf8', newline='').read(); nl = '\r\n' if '\r\n' in raw else '\n'; R = raw.split(nl)
    V = np.array([[float(q) for q in r.split()[1:4]] for r in R if r.startswith('v ')]); m = ''; F = []
    for i, r in enumerate(R):
        if r.startswith('usemtl'): m = r.split()[1]
        elif r.startswith('f ') and m == mat: F.append((i, [q.split('/') for q in r.split()[1:]]))
    P = np.array([[V[int(q[0]) - 1] for q in f] for _, f in F]); cen = P.mean(1)
    pezzi = [lettere(*t) for t in testi]; tutte = np.concatenate(pezzi); ct = tutte.mean(1)
    print(nome, 'triangoli nel file', len(F), 'attesi', len(tutte))
    # posa: rotazione attorno a y (eventualmente specchiata) + spostamento, cercata sugli estremi e rifinita ai minimi quadrati
    migliore = None
    A = P.reshape(-1, 3); lo, hi = A.min(0), A.max(0); B = tutte.reshape(-1, 3)
    d = np.linalg.svd(A[:, [0, 2]] - A[:, [0, 2]].mean(0))[2][0]
    from scipy.spatial import cKDTree
    K = cKDTree(A)
    for s in (1, -1):
        a = s * d; u = A[:, [0, 2]] @ a; off = (u.min() + u.max()) / 2 - (B[:, 0].min() + B[:, 0].max()) / 2; dy = A[:, 1].min() - B[:, 1].min(); nrm = np.array([-a[1], a[0]]); w = (A[:, [0, 2]] @ nrm).mean()
        def posa(X, a=a, off=off, dy=dy, w=w, nrm=nrm): q = (X[..., :1] + off) * a + w * nrm; return np.stack([q[..., 0], X[..., 1] + dy, q[..., 1]], -1)
        e = K.query(posa(B))[0].max()
        if migliore is None or e < migliore[0]: migliore = (e, posa)
    e, posa = migliore; print('scarto massimo della posa', round(e * 1000, 2), 'mm'); assert e < .004
    k = [t[0] for t in testi].index(vecchio); via = posa(pezzi[k]).mean(1); T = cKDTree(via); togli = {F[i][0] for i in range(len(F)) if T.query(cen[i])[0] < .002}
    print('triangoli tolti', len(togli), 'su', len(pezzi[k])); assert len(togli) >= len(pezzi[k]) - 1
    t = testi[k]; X = posa(lettere(nuovo, *t[1:])); prima = min(togli); modello = next(f for i, f in F if i == prima)
    # verso delle facce come le vecchie
    n0 = np.cross(P[0][1] - P[0][0], P[0][2] - P[0][0]); n1 = np.cross(X[0][1] - X[0][0], X[0][2] - X[0][0]); giro = (0, 1, 2) if n0 @ n1 > 0 else (0, 2, 1)
    coda = '/'.join(modello[0][1:]) if len(modello[0]) > 1 else ''
    vn = []; ff = []; base = len(V)
    for tri in X:
        idx = []
        for j in giro: vn.append('v ' + ' '.join(f'{c:.5f}' for c in tri[j])); idx.append(f'{base + len(vn)}' + ('/' + coda if coda else ''))
        ff.append('f ' + ' '.join(idx))
    ultima = max(i for i, r in enumerate(R) if r.startswith('v ')); out = []
    fatto = False
    for i, r in enumerate(R):
        if i in togli:
            if not fatto: out += ff; fatto = True
            continue
        out.append(r)
        if i == ultima: out += vn
    if ultima > prima:  # modello a piu' oggetti: vertici e facce nuovi in fondo, in un oggetto loro (mai usati prima di essere definiti)
        out = [r for i, r in enumerate(R) if i not in togli]
        while out and not out[-1]: out.pop()
        out += ['o lettere_' + nuovo.lower()] + vn + ['usemtl ' + mat] + ff + ['']
    open(percorso, 'w', encoding='utf8', newline='').write(nl.join(out)); print('fatto', nuovo, len(X), 'triangoli')

if __name__ == '__main__': cambia(*sys.argv[1:5])
