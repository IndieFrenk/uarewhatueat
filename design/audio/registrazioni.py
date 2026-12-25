"""Misura le registrazioni del gioco (ProvaAudio). python design/audio/registrazioni.py file.wav ..."""
import sys, numpy as np
from motore import leggi
import misura
for p in sys.argv[1:]:
    x, hz = leggi(p); m = x.mean(1); I, tp = misura.ebur(p); k = hz // 2
    lev = [20 * np.log10(np.sqrt((m[i:i + k] ** 2).mean()) + 1e-9) for i in range(0, len(m) - k, k)]
    P = np.abs(np.fft.rfft(m)) ** 2; f = np.fft.rfftfreq(len(m), 1 / hz); t = P.sum()
    q = lambda a, b: round(100 * P[(f >= a) & (f < b)].sum() / t)
    clip = int((np.abs(x) > .999).sum())
    print(f'{p.split("/")[-1]:<14}{len(m)/hz:5.1f}s LUFS {I} TP {tp} clip {clip} | <120:{q(0,120)} 120-500:{q(120,500)} 500-2k:{q(500,2000)} 2-5k:{q(2000,5000)} >5k:{q(5000,24000)} | ogni 0,5 s:', ' '.join(f'{a:.0f}' for a in lev))
