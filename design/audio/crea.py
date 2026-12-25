"""Crea i suoni. python design/audio/crea.py [filtro ...]   (senza filtro: tutti). Va in parallelo sui processori."""
import sys, time
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from scipy import signal
from motore import *
import effetti


def pesata_k(x):
    """Filtro K della BS.1770 a 48 kHz."""
    a = signal.lfilter([1.53512485958697, -2.69169618940638, 1.19839281085285], [1, -1.69065929318241, .73248077421585], x)
    return signal.lfilter([1, -2, 1], [1, -1.99004745483398, .99007225036621], a)


def livello(x, finestra):
    p = pesata_k(x) ** 2; k = min(len(p), n(finestra))
    return -.691 + 10 * np.log10(np.max(signal.fftconvolve(p, np.ones(k) / k, 'valid')) + 1e-12)


def fai(lavoro):
    nome, i = lavoro; f, _, liv, loop, bassi = effetti.SUONI[nome]
    x = f(Caso(nome, i)); x = np.asarray(x, float); x -= x.mean()
    if loop:  # il passa-alto gira in tondo: la giuntura resta pulita
        X = np.fft.rfft(x); q = np.fft.rfftfreq(len(x), 1 / HZ); X *= 1 / np.sqrt(1 + (bassi / np.maximum(q, 1e-3)) ** 8); x = np.fft.irfft(X, len(x))
        L = livello(x, 3)
    else:
        x = rifila(alto(np.concatenate([x, np.zeros(n(.02))]), bassi)); L = livello(np.pad(x, (0, n(.1))), .1)
    if not np.all(np.isfinite(x)): return nome, i, 'NON FINITO', 0
    g = liv + (0 if loop else 6) - L  # breve periodo a 100 ms: 6 dB sopra la media percepita del gesto ripetuto
    picco = 20 * np.log10(np.max(np.abs(x)) + 1e-12) + g
    salva(f'{nome}_{i + 1}', x, min(picco, -3.0), True)
    return nome, i, round(min(picco, -3.0), 1), round(min(0, -3.0 - picco), 1)


if __name__ == '__main__':
    t = time.time(); f = sys.argv[1:]
    lavori = [(k, i) for k, v in effetti.SUONI.items() for i in range(v[1]) if not f or any(q in k for q in f)]
    with ProcessPoolExecutor(8) as ex: r = list(ex.map(fai, lavori, chunksize=4))
    print(len(r), 'file,', len({a[0] for a in r}), 'suoni,', round(time.time() - t), 's')
    for a in r:
        if a[2] == 'NON FINITO' or a[3] < -4: print('attenzione', a)
