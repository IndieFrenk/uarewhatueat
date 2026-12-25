"""Misura i suoni: loudness (EBU R128 via ffmpeg), picco vero, spettro, giuntura dei loop, somiglianza tra varianti; tavole di spettrogrammi.
Uso: python design/audio/misura.py [filtro] [--tavola file.png]"""
import csv, glob, os, re, subprocess, sys
from concurrent.futures import ThreadPoolExecutor
import numpy as np
from motore import USCITA, RADICE, leggi


def ebur(p):
    # sotto 0,4 s la misura integrata non esiste: si ripete il suono fino a 3 s
    r = subprocess.run(['ffmpeg', '-hide_banner', '-nostats', '-stream_loop', '40', '-t', '3' if os.path.getsize(p) < 300000 else '60', '-i', p,
                        '-af', 'ebur128=peak=true', '-f', 'null', '-'], capture_output=True, text=True, errors='replace').stderr
    def v(k):
        m = re.findall(k + r'\s*(-?[\d.]+|-inf)', r)
        return float(m[-1]) if m and m[-1] != '-inf' else -99.0
    return v(r'I:'), v(r'Peak:')


def misura(p):
    x, hz = leggi(p); m = x.mean(1); nome = os.path.relpath(p, USCITA).replace('\\', '/')[:-4]
    I, tp = ebur(p)
    P = np.abs(np.fft.rfft(m * np.hanning(len(m)))) ** 2; f = np.fft.rfftfreq(len(m), 1 / hz); tot = P.sum() + 1e-20
    rms = np.sqrt((m ** 2).mean()) + 1e-12
    fetta = lambda a, b: 100 * P[(f >= a) & (f < b)].sum() / tot
    salto = np.max(np.abs(x[0] - x[-1])) / (np.max(np.abs(np.diff(x, axis=0))) + 1e-9)
    return dict(nome=nome, s=round(len(m) / hz, 3), canali=x.shape[1], LUFS=round(I, 1), TP=round(tp, 1), cresta=round(20 * np.log10(np.abs(m).max() / rms), 1),
                centro=int((f * P).sum() / tot), sotto200=round(fetta(0, 200)), medi=round(fetta(200, 2000)), presenza=round(fetta(2000, 5000)), aria=round(fetta(5000, 24000)),
                giuntura=round(float(salto), 2), attacco_ms=round(1000 * int(np.argmax(np.abs(m) > np.abs(m).max() * .5)) / hz, 1))


def tavola(files, uscita, colonne=6):
    from PIL import Image, ImageDraw
    L, A = 260, 150; righe = -(-len(files) // colonne)
    im = Image.new('RGB', (L * colonne, (A + 16) * righe), (18, 16, 14)); dr = ImageDraw.Draw(im)
    for i, p in enumerate(files):
        x, hz = leggi(p); m = x.mean(1); w = 1024; h = max(64, len(m) // L)
        m = np.pad(m, (0, max(0, w + h - len(m)))); idx = range(0, len(m) - w, h)
        S = np.array([np.abs(np.fft.rfft(m[j:j + w] * np.hanning(w))) for j in idx]).T + 1e-9
        S = 20 * np.log10(S / S.max()); f = np.fft.rfftfreq(w, 1 / hz)
        assi = np.geomspace(60, 20000, A); S = np.array([S[np.argmin(np.abs(f - q))] for q in assi[::-1]])
        g = np.clip((S + 80) / 80, 0, 1); rgb = np.stack([g ** .8, g ** 1.8, g ** 4], -1) * 255
        q = Image.fromarray(rgb.astype('uint8')).resize((L - 4, A)); X, Y = (i % colonne) * L, (i // colonne) * (A + 16)
        im.paste(q, (X, Y + 14)); dr.text((X + 2, Y + 1), os.path.relpath(p, USCITA)[:-4].replace('\\', '/') + f'  {len(x) / hz:.2f}s', fill=(230, 210, 160))
    im.save(uscita)


if __name__ == '__main__':
    arg = [a for a in sys.argv[1:]]; tav = arg.pop(arg.index('--tavola') + 1) if '--tavola' in arg else None
    arg = [a for a in arg if a != '--tavola']; filtro = arg[0] if arg else ''
    files = sorted(p for p in glob.glob(os.path.join(USCITA, '**', '*.wav'), recursive=True) if filtro in p.replace('\\', '/'))
    with ThreadPoolExecutor(8) as ex: righe = list(ex.map(misura, files))
    for r in righe: print(' '.join(f'{k}={v}' if k != 'nome' else f'{v:<34}' for k, v in r.items()))
    if not filtro and righe:
        with open(os.path.join(RADICE, 'Docs', 'Audio', 'misure.csv'), 'w', newline='', encoding='utf8') as c:
            w = csv.DictWriter(c, righe[0].keys(), delimiter=';'); w.writeheader(); w.writerows(righe)
    if tav: tavola(files, tav)
