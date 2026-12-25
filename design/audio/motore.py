"""Motore di sintesi dei suoni del gioco: modi di risonanza, rumore filtrato, corde, ance, stanze.
Tutto è generato da qui (nessun campione esterno). Uso: python design/audio/crea.py [cartella/nome ...]"""
import os, wave
import numpy as np
from scipy import signal

HZ = 48000
RADICE = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
USCITA = os.path.join(RADICE, 'Assets', 'Resources', 'Audio')


def n(s): return max(1, int(round(s * HZ)))
def tempo(s): return np.arange(n(s)) / HZ
def db(x): return 10 ** (x / 20)


class Caso:
    """Caso ripetibile: stesso nome e variante, stesso suono."""
    def __init__(self, nome, i=0):
        import zlib
        self.i = i  # alcune varianti sono cose diverse (vedi effetti.py)
        self.g = np.random.default_rng(zlib.crc32(f'{nome}:{i}'.encode()))
    def u(self, a, b): return float(self.g.uniform(a, b))
    def var(self, x, quota): return x * (1 + self.u(-quota, quota))
    def bianco(self, s): return self.g.standard_normal(n(s))
    def poisson(self, s, al_secondo):
        k = self.g.poisson(al_secondo * s)
        return np.sort(self.g.uniform(0, s, k))


def filtro(x, tipo, f, ordine=2):
    sos = signal.butter(ordine, np.clip(np.asarray(f, float), 5, HZ * .49), tipo, fs=HZ, output='sos')
    return signal.sosfilt(sos, x)
def basso(x, f, o=2): return filtro(x, 'low', f, o)
def alto(x, f, o=2): return filtro(x, 'high', f, o)
def banda(x, a, b, o=2): return filtro(x, 'band', [a, b], o)


def colore(x, pendenza_db_ott):
    """Inclina lo spettro (rosa = -3, bruno = -6) da 40 Hz in su."""
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1 / HZ)
    y = np.fft.irfft(X * (np.maximum(f, 40) / 1000) ** (pendenza_db_ott / 6.0206), len(x))
    return y / (np.std(y) + 1e-12)


def inviluppo(s, attacco, decade, curva=1.0):
    t = tempo(s)
    return np.clip(t / max(attacco, 1e-4), 0, 1) * np.exp(-np.maximum(t - attacco, 0) / decade) ** curva


def linea(s, punti):
    """Spezzata [(tempo, valore), ...]."""
    p = np.array(punti, float)
    return np.interp(tempo(s), p[:, 0], p[:, 1])


def colpo(x, ms):
    """Eccita con un contatto lungo ms: più è morbido, meno acuti passano."""
    h = np.hanning(max(3, n(ms / 1000)))
    return signal.fftconvolve(x, h / h.sum())[:len(x)]


def modi(s, freq, t60, amp, caso=None, stona=0.0):
    """Somma di risonanze: freq in Hz, t60 in secondi, amp lineare."""
    t = tempo(s); y = np.zeros(len(t))
    for f, d, a in zip(freq, t60, amp):
        if caso: f = caso.var(f, stona); a = a * np.exp(caso.u(-.75, .75))  # cambia il punto di colpo, non l'oggetto
        if f < HZ * .45: y += a * np.exp(-6.91 * t / d) * np.sin(2 * np.pi * f * t + (caso.u(0, .6) if caso else 0))
    k = min(len(y), max(n(.004), len(y) // 4)); y[-k:] *= np.cos(np.linspace(0, np.pi / 2, k)) ** 2  # mai tagliata di netto
    return y


# rapporti dei modi per forma; smorzamento per materiale: t60(f) = 1 / (a + b * f/1000), più alto b = più sordo
FORME = {
    'barra': [1, 2.756, 5.404, 8.933, 13.34],
    'piastra': [1, 1.59, 2.14, 2.30, 2.65, 2.92, 3.50, 3.60, 4.06, 4.6],
    'scatola': [1, 1.31, 1.72, 2.05, 2.44, 3.1, 3.9],
    'coppa': [1, 2.32, 4.25, 6.63, 9.38],
    'tubo': [1, 2.0, 3.01, 4.02, 5.05],
}
MATERIALI = {'legno': (9, 22), 'legno_cavo': (6, 14), 'vetro': (1.4, .7), 'ceramica': (5, 2.2), 'metallo': (.7, .35),
             'latta': (6, 1.6), 'pietra': (30, 12), 'plastica': (26, 18), 'cartone': (45, 50)}


def corpo(caso, s, f0, forma, materiale, contatto_ms=1.0, stona=.02, pendenza=-4):
    """Un oggetto colpito: modi della forma smorzati dal materiale, contatto più o meno morbido."""
    a, b = MATERIALI[materiale]
    f = np.array(FORME[forma]) * f0
    y = modi(s, f, 1 / (a + b * f / 1000) * 3, (f / f0) ** (pendenza / 6.02), caso, stona)
    y = colpo(y, contatto_ms)
    # il contatto: un soffio di rumore lungo quanto il tocco, più scuro se è morbido
    k = min(len(y), n(.012)); r = basso(caso.g.standard_normal(k), min(16000, 9000 / contatto_ms)) * np.exp(-np.arange(k) / HZ / (contatto_ms * .0012 + .0008))
    y[:k] += r * .11 * np.max(np.abs(y)) / (np.max(np.abs(r)) + 1e-12)
    return y


def somma(*strati):
    """(suono, inizio in s, guadagno) sommati in un'unica traccia."""
    y = np.zeros(max(n(t) + len(x) for x, t, g in strati))
    for x, t, g in strati:
        i = n(t) if t > 0 else 0; k = min(n(.004), len(x) // 2); x = np.array(x, float)
        if k > 1: x[-k:] *= np.linspace(1, 0, k)
        y[i:i + len(x)] += x * g
    return y


def norma(x, picco=1.0): return x * picco / (np.max(np.abs(x)) + 1e-12)


def satura(x, k): return np.tanh(x * k) / np.tanh(k)


def stanza(x, t60, caso, quota=.25, pre=.012, taglio=5000, dim=1.0):
    """Riverbero: riflessioni vicine e coda che perde prima gli acuti."""
    s = t60 * 1.1; r = caso.bianco(s); t = tempo(s)
    coda = basso(r, taglio) * np.exp(-6.91 * t / t60) * .6 + basso(r, taglio * .25) * np.exp(-6.91 * t / (t60 * 1.25))
    h = np.zeros(n(pre) + len(coda)); h[n(pre):] = coda
    for _ in range(9): h[n(caso.u(.004, .035) * dim)] += caso.u(-1, 1) * 9
    h /= np.sqrt(np.sum(h ** 2))
    b = signal.fftconvolve(np.concatenate([x, np.zeros(len(h))]), h)[:len(x) + len(h)]
    y = np.concatenate([x, np.zeros(len(h))]) * (1 - quota * .5)
    return y + b * quota * np.std(x) / (np.std(b) + 1e-12) * np.sqrt(len(b) / max(len(x), 1)) ** .5


def corda(caso, s, f, smorza=.996, lume=.5, pizzico=.18):
    """Corda pizzicata (Karplus-Strong con ritardo frazionario). lume 0..1 = brillantezza."""
    p = HZ / f - .5; m = int(p); fr = p - m
    e = caso.g.uniform(-1, 1, m); e = basso(np.tile(e, 3), 1500 + 9000 * lume)[-m:]
    e -= np.roll(e, int(m * pizzico)) * .9
    x = np.zeros(n(s)); x[:min(m, len(x))] = e[:len(x)]
    # y[i] = x[i] + smorza * (media di due campioni) ritardata di p
    den = np.zeros(m + 3); den[0] = 1
    den[m] -= smorza * .5 * (1 - fr); den[m + 1] -= smorza * .5; den[m + 2] -= smorza * .5 * fr
    y = signal.lfilter([1.0], den, x); k = max(2, len(y) // 5); y[-k:] *= np.cos(np.linspace(0, np.pi / 2, k)) ** 2
    return y


def ancia(f, forma=.32, vibrato=0, vib_hz=5, caso=None):
    """Ancia (zampogna, organetto): impulso a banda limitata. f = vettore di frequenze per campione."""
    if caso is not None: f = f * (1 + .0012 * basso(caso.g.standard_normal(len(f)), 3) * 60)
    t = np.arange(len(f)) / HZ
    fase = np.cumsum(f * (1 + vibrato * np.sin(2 * np.pi * vib_hz * t))) / HZ
    y = np.zeros(len(f)); fm = float(np.max(f))
    for k in range(1, int(min(28, HZ * .42 / fm)) + 1):
        y += np.sin(np.pi * k * forma) / k * np.cos(2 * np.pi * k * fase)
    return y


def formanti(x, lista):
    """Risonanze larghe in parallelo: [(Hz, larghezza, guadagno), ...]."""
    y = np.zeros(len(x))
    for f, w, g in lista: y += banda(x, max(20, f - w / 2), f + w / 2, 1) * g
    return y


def anello(x, incrocio=.5):
    """Rende il suono un loop senza giuntura: la coda sfuma dentro l'inizio, a potenza costante."""
    k = n(incrocio); r = np.linspace(0, np.pi / 2, k)
    y = x[:-k].copy(); y[:k] = x[:k] * np.sin(r) + x[-k:] * np.cos(r)
    return y


def rifila(x, soglia_db=-66, coda=.02):
    """Toglie il silenzio in testa e in coda e chiude con una sfumatura."""
    s = np.max(np.abs(x)) * db(soglia_db); v = np.where(np.abs(x) > s)[0]
    if len(v) == 0: return x
    y = x[max(0, v[0] - 24):v[-1] + n(coda)].copy()
    a, z = min(24, len(y)), min(n(coda), len(y))
    y[:a] *= np.linspace(0, 1, a); y[-z:] *= np.linspace(1, 0, z)
    return y


def salva(nome, x, picco_db=-3.0, loop=False, taglia_bassi=30):
    """Scrive Resources/Audio/<nome>.wav: 48 kHz, 16 bit con dither; x mono (n,) o stereo (n, 2)."""
    x = np.asarray(x, float)
    if x.ndim == 1: x = x[:, None]
    if not loop:
        x = np.stack([alto(c, taglia_bassi) for c in x.T], 1)
    x = x * db(picco_db) / (np.max(np.abs(x)) + 1e-12)
    d = np.random.default_rng(1); x = x + (d.uniform(-.5, .5, x.shape) + d.uniform(-.5, .5, x.shape)) / 32768
    p = os.path.join(USCITA, *nome.split('/')) + '.wav'
    os.makedirs(os.path.dirname(p), exist_ok=True)
    with wave.open(p, 'wb') as w:
        w.setnchannels(x.shape[1]); w.setsampwidth(2); w.setframerate(HZ)
        w.writeframes((np.clip(x, -1, 1 - 1 / 32768) * 32767).astype('<i2').tobytes())
    return p


def leggi(p):
    with wave.open(p, 'rb') as w:
        d = np.frombuffer(w.readframes(w.getnframes()), '<i2').reshape(-1, w.getnchannels()) / 32768
        return d, w.getframerate()
