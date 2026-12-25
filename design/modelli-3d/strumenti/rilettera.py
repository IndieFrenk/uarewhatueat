#!/usr/bin/env python3
"""Porta lettere e usura nuove nei modelli gia' committati senza rigenerarli (i generatori da soli non ridanno gli stessi file).

Uso: python rilettera.py <commit con gli strumenti di prima> [generatori...]
Genera due volte (strumenti del commit / strumenti attuali) e applica agli .obj solo la differenza: le facce 'liscio'.
"""
import collections
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

RADICE = Path(__file__).resolve().parents[3]
GENERATORI = ['canolo_resto_edifici', 'laghetto_nuova', 'bottega_nuova', 'interni_v5', 'viale_europa_nuova',
              'luoghi_nuova', 'mezzi_nuova', 'canolo_nuova_edifici', 'natale']


def facce(p):
    """{chiave geometrica: [(materiale, vertici)]} delle sole facce senza texture (liscio)."""
    v, mat, ris = [None], '', collections.defaultdict(list)
    for r in p.read_text().split('\n'):
        if r.startswith('v '):
            v.append(tuple(round(float(x), 3) + 0.0 for x in r.split()[1:4]))
        elif r.startswith('usemtl '):
            mat = r[7:].strip()
        elif r.startswith('f ') and mat.startswith('liscio_'):
            q = [v[int(c.split('/')[0])] for c in r.split()[1:]]
            ris[(mat,) + tuple(sorted(q))].append(q)
    return ris


def applica(p, via, nuove, mtl_b):
    righe = p.read_text().split('\n')
    v, mat, fuori, tolte = [None], '', [], 0
    for r in righe:
        if r.startswith('v '):
            v.append(tuple(round(float(x), 3) + 0.0 for x in r.split()[1:4]))
        elif r.startswith('usemtl '):
            mat = r[7:].strip()
        elif r.startswith('f ') and mat.startswith('liscio_'):
            k = (mat,) + tuple(sorted(v[int(c.split('/')[0])] for c in r.split()[1:]))
            if via[k] > 0:
                via[k] -= 1
                tolte += 1
                continue
        fuori.append(r)
    while fuori and not fuori[-1]:
        fuori.pop()
    nv, nt = len(v) - 1, sum(r.startswith('vt ') for r in righe)
    mtl = p.with_suffix('.mtl')
    testo = mtl.read_text()
    for i, (mat, lista) in enumerate(sorted(nuove.items())):
        fuori += ['o lettere_{:03d}'.format(i), 'usemtl ' + mat]
        fuori += ['v {:.4f} {:.4f} {:.4f}'.format(*a) for q in lista for a in q]
        fuori += ['vt 0 0'] * (3 * len(lista))
        for q in lista:
            fuori.append('f {0}/{3} {1}/{4} {2}/{5}'.format(nv + 1, nv + 2, nv + 3, nt + 1, nt + 2, nt + 3))
            nv, nt = nv + 3, nt + 3
        if 'newmtl ' + mat + '\n' not in testo:
            testo = testo.rstrip('\n') + '\nnewmtl ' + mtl_b[mat] + '\n'
    p.write_text('\n'.join(fuori) + '\n', newline='\n')
    mtl.write_text(testo, newline='\n')
    return tolte


def blocchi_mtl(p):
    return {b.split('\n')[0].strip(): b.strip() for b in p.read_text().split('newmtl ')[1:]}


def main(commit, *solo):
    generatori = solo or GENERATORI
    with tempfile.TemporaryDirectory() as tmp:
        a, b = Path(tmp, 'a'), Path(tmp, 'b')
        for dove in (a, b):
            dove.mkdir()
            subprocess.run('git archive {} design Assets/Resources Assets/src | tar -x -C "{}"'.format(commit, dove.as_posix()),
                           shell=True, check=True, cwd=RADICE)
            # i generatori copiano le png per nome da obj_v3/v4: le varianti li' non ci sono
            for n in ('legno_chiaro', 'legno_verniciato', 'legno_trave', 'pietra_liscia'):
                for t in ('obj_v3/texture', 'obj_v4/texture'):
                    shutil.copy(dove / 'design/modelli-3d' / t / 'legno.png', dove / 'design/modelli-3d' / t / (n + '.png'))
        shutil.copytree(Path(__file__).parent, b / 'design/modelli-3d/strumenti', dirs_exist_ok=True)
        for dove in (a, b):
            for g in generatori:
                r = subprocess.run([sys.executable, str(dove / 'design/modelli-3d/strumenti' / (g + '.py'))],
                                   capture_output=True, text=True, errors='replace', cwd=dove)
                if r.returncode:
                    # a meta' sarebbe un danno: le lettere vecchie sparirebbero senza le nuove
                    sys.exit('{} {} ERRORE {}'.format(dove.name, g, r.stderr.strip()[-600:]))
        tot = collections.Counter()
        for pa in (a / 'design/modelli-3d/obj_v5').rglob('*.obj'):
            rel = pa.relative_to(a / 'design/modelli-3d/obj_v5')
            fa, fb = facce(pa), facce(b / 'design/modelli-3d/obj_v5' / rel)
            via = collections.Counter({k: len(x) - len(fb.get(k, [])) for k, x in fa.items() if len(x) > len(fb.get(k, []))})
            piu = {k: x[len(fa.get(k, [])):] for k, x in fb.items() if len(x) > len(fa.get(k, []))}
            if not via and not piu:
                continue
            mtl_b = blocchi_mtl((b / 'design/modelli-3d/obj_v5' / rel).with_suffix('.mtl'))
            nuove = collections.defaultdict(list)
            for k, x in piu.items():
                nuove[k[0]] += x
            for dest in (RADICE / 'design/modelli-3d/obj_v5' / rel, RADICE / 'Assets/Resources/Models/v5' / rel):
                if not dest.exists():
                    continue
                attuali = facce(dest)
                # se le lettere vecchie non ci sono (modello rifinito dopo) non si aggiunge niente, per non sovrapporle
                trovate = sum(min(n, len(attuali.get(k, []))) for k, n in via.items())
                if via and trovate < 0.9 * sum(via.values()):
                    print('SALTATO', dest.relative_to(RADICE).as_posix(), trovate, '/', sum(via.values()))
                    continue
                applica(dest, collections.Counter(via), nuove, mtl_b)
                if dest.parts[-len(rel.parts) - 2] == 'obj_v5' or 'design' in dest.parts:
                    tot[rel.as_posix()] += sum(map(len, nuove.values())) - trovate
        print(len(tot), 'modelli aggiornati, triangoli', sum(tot.values()))
        for n, d in sorted(tot.items(), key=lambda x: x[1])[:40]:
            print(n, d)


if __name__ == '__main__':
    main(*sys.argv[1:])
