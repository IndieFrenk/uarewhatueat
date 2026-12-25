"""La musica: composta e suonata da qui, in stereo, loop a giuntura esatta (le code rientrano in testa).
python design/audio/musica.py [nome ...]  ->  Resources/Audio/musica/<nome>_1.ogg
Centro: Re. Il vero è accordato sul bordone (intervalli naturali) e respira; la setta è temperata, a griglia, in La bemolle."""
import os, subprocess, sys, tempfile, time
from concurrent.futures import ProcessPoolExecutor
import numpy as np
from motore import *
from scipy import signal
from crea import livello
from effetti import tonfo, rete, campana, corpo

RE = 146.832
GIUSTA = [1, 16 / 15, 9 / 8, 6 / 5, 5 / 4, 4 / 3, 45 / 32, 3 / 2, 8 / 5, 5 / 3, 16 / 9, 15 / 8]
def hz(m): d = m - 50; return RE * 2 ** (d // 12) * GIUSTA[d % 12]          # 50 = Re3
def hz_t(m): return 440 * 2 ** ((m - 69) / 12)


# ---------------------------------------------------------------- strumenti (mono)
def battente(c, m, dur, v=1, lume=.5, giu=True):
    """Coro doppio di corde metalliche, sfalsate di pochi ms e pochi cent, dentro una cassa piccola."""
    f = hz(m); s = min(dur + 1.1, 4.5); y = np.zeros(n(s + .03))
    for k in range(2):
        q = corda(c, s, f * 2 ** (c.u(-3, 3) / 1200), .9965 if m < 62 else .9945, lume * (.6 + .5 * v), c.u(.12, .2)); i = n(.0006 + k * c.u(.004, .011)); y[i:i + len(q)] += q
    y = y + formanti(y, [(210, 90, .8), (430, 160, .6), (1150, 500, .35)])
    return y * v * .5

def organetto(c, m, dur, v=1, musette=11, scuro=1.0):
    f = hz(m); s = dur + .06; k = n(s); e = linea(s, [(0, 0), (.035, .85), (.12, 1), (max(.13, dur - .03), .85), (s, 0)])
    y = ancia(np.full(k, f * 2 ** (musette / 2400)), .3, 0, 5, c) + ancia(np.full(k, f * 2 ** (-musette / 2400)), .3, 0, 5, c)
    y = basso(y, 2600 * scuro) + .5 * formanti(y, [(900, 500, 1), (1900, 700, .5)])
    return y * e * v * .16 * (1 + .03 * np.sin(2 * np.pi * .7 * tempo(s)[:k]))

def lira(c, note, v=1):
    """Arco ruvido su una linea sola: note = [(inizio s, midi, durata s)], legate con piccoli scivoli."""
    s = max(t + d for t, _, d in note) + .5; k = n(s); lf = np.zeros(k) + np.log(hz(note[0][1])); e = np.zeros(k)
    for t0, m, d in note:
        lf[n(t0 + 1e-4):] = np.log(hz(m)); a = n(t0 + 1e-4); z = min(k, a + n(d)); e[a:z] = np.maximum(e[a:z], linea(d, [(0, 0), (min(.5, d * .35), 1), (d * .75, .8), (d, 0)])[:z - a])
    lf = basso(lf - lf[0], 6, 1) + lf[0]; vib = 1 + .004 * np.sin(2 * np.pi * np.cumsum(4.6 + .5 * basso(c.bianco(s), 1)[:k] * 100) / HZ)
    y = ancia(np.exp(lf) * vib, .18, 0, 5, c) + .5 * banda(c.bianco(s)[:k], 900, 3800, 1) * (1 + .6 * np.sin(2 * np.pi * np.cumsum(np.exp(lf)) / HZ))
    return formanti(y, [(330, 160, 1), (720, 260, .8), (1500, 600, .45), (2900, 900, .18)]) * basso(e, 9, 1) * v * .4

def tamburello(c, v=1, tipo='tum'):
    y = np.zeros(n(.4))
    if tipo == 'tum': q = tonfo(c, .3, c.var(90, .012), .816, .07); y[:len(q)] += q * .7  # la pelle si ferma su un Re
    if tipo == 'tac': q = corpo(c, .12, c.var(330, .04), 'piastra', 'cartone', .6); y[:len(q)] += q * .8
    for _ in range(9 if tipo != 'giro' else 26):  # sonagli: latta sottile, sparsi attorno al colpo
        q = modi(.09, [c.u(5200, 8800), c.u(8000, 11500)], [.09, .06], [1, .6]); i = n(c.u(.001, .03 if tipo != 'giro' else .28)); y[i:i + len(q)] += q * c.u(.03, .1)
    return np.tanh(y * v * 1.7) / 1.7  # pelle che satura: meno picco, stesso corpo

def tastiera(m, dur, v=1, timbro=0):
    """Tastiera economica: temperata, identica a ogni nota."""
    f = hz_t(m); s = dur + .08; t = tempo(s); w = 2 * np.pi * f * t
    y = np.sin(w + (1.8 * np.exp(-t * 6)) * np.sin(2 * w)) if timbro == 0 else sum(np.sin(k * w) / k for k in (1, 3, 5, 7)) if timbro == 1 else np.sin(w) + .5 * np.sin(2.76 * w) * np.exp(-t * 7) + .25 * np.sin(5.4 * w) * np.exp(-t * 12)
    return y * (np.exp(-t * (2.2 if timbro != 1 else .4)) * np.clip(t / .004, 0, 1) * np.clip((s - t) / .05, 0, 1)) * v * .4


# ---------------------------------------------------------------- pagina: si scrive a battiti
class Pagina:
    def __init__(self, nome, bpm, battiti, loop=True, umano=.012, coda=6, s=None):
        self.c = Caso(nome); self.q = 60 / bpm; self.L = n(battiti * self.q) if s is None else n(s); self.loop = loop; self.umano = umano
        self.asciutto = np.zeros((self.L + n(coda), 2)); self.manda = np.zeros((self.L + n(coda), 2))
    def metti(self, y, battito=0, pan=0, stanza_=.3, secondi=None):
        t = battito * self.q if secondi is None else secondi
        t = max(0, t + (abs(self.c.g.normal(0, self.umano)) if self.umano else 0)); i = n(t) if t > 0 else 0; y = y[:max(0, len(self.asciutto) - i)]
        a = (pan + 1) * np.pi / 4; lr = np.stack([y * np.cos(a), y * np.sin(a)], 1) * 1.2
        self.asciutto[i:i + len(y)] += lr; self.manda[i:i + len(y)] += lr * stanza_
    def chiudi(self, t60=1.3, taglio=4200):
        out = self.asciutto.copy(); s = t60 * 1.1; t = tempo(s)
        for ch in range(2):
            h = basso(self.c.bianco(s), taglio) * np.exp(-6.91 * t / t60); h[:n(.018)] *= np.linspace(0, 1, n(.018)); h /= np.sqrt((h ** 2).sum())
            out[:, ch] += signal.fftconvolve(.7 * self.manda[:, ch] + .3 * self.manda[:, 1 - ch], h)[:len(out)]
        if self.loop: y = out[:self.L].copy(); r = out[self.L:]; y[:len(r)] += r[:self.L]; return y
        k = n(.4); out[-k:] *= np.linspace(1, 0, k)[:, None]; return out


# ---------------------------------------------------------------- materiale
TEMA = [69, 1, 74, 1, 76, 1, 78, 2, 76, 1, 74, 1, 71, 1, 73, 1, 69, 3, 67, 1, 71, 1, 74, 1, 73, 2, 69, 1, 71, 1, 76, 1, 73, 1, 74, 3]
TEMA_BASSO = [50, 47, 43, 50, 43, 45, 45, 50]; TEMA_TERZA = [4, 3, 4, 4, 4, 4, 4, 4]
def tema():
    b = 0
    for m, d in zip(TEMA[::2], TEMA[1::2]): yield b, m, d; b += d
# accordi: (basso, note alte)
A = {'D': (38, [57, 62, 66]), 'D5': (38, [57, 62, 69]), 'C': (36, [55, 60, 64]), 'G': (43, [55, 59, 62]), 'Am': (45, [57, 60, 64]), 'Dm': (38, [57, 62, 65]), 'F': (41, [57, 60, 65]), 'Bm': (47, [54, 59, 62]), 'Gm': (43, [55, 58, 62]), 'Eb': (39, [55, 58, 63])}
GIRO = ['D', 'D', 'C', 'G', 'D', 'Am', 'C', 'D', 'G', 'G', 'D', 'D', 'C', 'G', 'Am', 'D', 'D', 'C', 'G', 'D', 'Bm', 'G', 'C', 'D']


def bottega_base():
    p = Pagina('bottega_base', 84, 72); c = p.c
    for b, ac in enumerate(GIRO):
        ba, al = A[ac]; pieno = .75 if b % 8 in (6, 7) else 1
        p.metti(battente(c, ba, 2.2, .8, .35), b * 3, -.15)
        ordine = [[0, 1, 2, 1, 0], [1, 2, 1, 0, 1], [0, 2, 1, 2, 1], [2, 1, 0, 1, 2]][b % 4]
        for i, k in enumerate(ordine):
            if c.u(0, 1) < .82 * pieno: p.metti(battente(c, al[k], .8, c.u(.34, .55), .45), b * 3 + .5 * (i + 1), -.15 + .1 * k)
    # risposta della melodia: due frasi in tutto, il resto è aria
    for b0, fr in ((8, [(0, 74, 1.5), (1.5, 71, .5), (2, 69, 1), (3, 67, 2), (5, 69, 1), (6, 66, 3)]), (17, [(0, 67, 1), (1, 69, 1), (2, 71, 1), (3, 74, 2), (5, 72, 1), (6, 69, 1.5), (7.5, 66, .5), (8, 64, 1), (9, 62, 3)])):
        for t, m, d in fr: p.metti(battente(c, m, d * .7, .62, .6), b0 * 3 + t, .3, .45)
    p.metti(basso(ancia(np.full(n(51.4), hz(38)), .3, 0, 5, c), 260) * .035 * linea(51.4, [(0, .3), (10, 1), (40, 1), (51.4, .3)]), 0, 0, .1)
    return p.chiudi(1.1), -26

def bottega_ritmo():
    p = Pagina('bottega_ritmo', 84, 72); c = p.c
    for b, ac in enumerate(GIRO):
        for t, tipo, v in ((0, 'tum', .9), (1, 'tac', .4), (1.67, 'tac', .28), (2, 'tac', .45), (2.67, 'tac', .25)):
            if tipo == 'tum' or c.u(0, 1) < .85: p.metti(tamburello(c, v * c.u(.85, 1.1), tipo), b * 3 + t, .2, .2)
        if b % 8 == 7: p.metti(tamburello(c, .5, 'giro'), b * 3 + 2.3, .2, .2)
        ba, al = A[ac]
        if b % 8 < 6:
            for t in (1, 2):
                for m in al: p.metti(organetto(c, m, .26, .33), b * 3 + t, -.3, .25)
    return p.chiudi(.9), -27

def bottega_tensione():
    p = Pagina('bottega_tensione', 84, 72, umano=.03); c = p.c; q = p.q; s = 72 * q
    for b0, note in ((1, [(0, 62, 5), (5, 63, 3), (8, 62, 6)]), (8, [(0, 57, 6), (6, 58, 2), (8, 57, 5)]), (15, [(0, 62, 4), (4, 65, 2), (6, 63, 3), (9, 62, 8)])):
        p.metti(lira(c, [(t * q, m, d * q * .98) for t, m, d in note], .9), b0 * 3, .15, .6)
    # la rete a 50 Hz: la terza armonica (150) batte col Re del bordone (146,8) circa tre volte al secondo
    e = linea(s, [(0, .2), (12, 1), (24, .4), (38, 1), (s, .2)])
    p.metti((.035 * rete(s, 50, ((1, .5), (2, .8), (3, 1), (6, .3))) + .05 * np.sin(2 * np.pi * RE * tempo(s))) * e, 0, 0, .1)
    return p.chiudi(1.8, 3000), -29

def sera():
    p = Pagina('sera', 84, 96, umano=.02); c = p.c; q = p.q
    giro = ['Dm', 'Dm', 'C', 'C', 'Gm', 'Gm', 'Dm', 'Dm', 'F', 'F', 'C', 'C', 'Gm', 'Am', 'Dm', 'Dm'] * 2
    for b, ac in enumerate(giro):
        ba, al = A[ac]
        p.metti(battente(c, ba, 3, .7, .28), b * 3, -.2, .4)
        for i, k in enumerate((1, 2)):
            if b % 2 == 0 or i == 0: p.metti(battente(c, al[k], 1.6, .38, .32), b * 3 + 1 + i * 1.02, -.2 + .2 * i, .5)
    for b0, note in ((8, [(0, 69, 3), (3, 67, 2), (5, 65, 1), (6, 64, 3), (9, 62, 3)]), (20, [(0, 65, 2), (2, 67, 1), (3, 69, 3), (6, 67, 2), (8, 64, 1), (9, 62, 6)])):
        p.metti(lira(c, [(t * q, m, d * q) for t, m, d in note], .75), b0 * 3, .25, .7)
    return p.chiudi(1.9, 3400), -28

def notte_casa():
    p = Pagina('notte_casa', 84, 72, umano=.028); c = p.c
    for b, ac in enumerate(['D', 'D', 'G', 'D', 'Bm', 'G', 'D5', 'D5'] * 3):
        if b % 8 == 7: continue
        ba, al = A[ac]; p.metti(battente(c, ba + 12, 2.5, .42, .2), b * 3, -.1, .3)
        p.metti(battente(c, al[(b * 2) % 3], 1.8, .3, .25), b * 3 + 1.5, .1, .35)
    for i, (b, m, d) in enumerate(tema()):  # il tema di Anna a brandelli: chi ascolta completa
        if i in (0, 1, 2, 3, 9, 10, 11, 12): p.metti(battente(c, m, d, .5, .3), 24 + b, .2, .5)
        if i in (6, 7, 8, 18): p.metti(battente(c, m, d, .42, .28), 48 + b, .2, .5)
    return p.chiudi(1.0, 3000), -29

def conti():
    p = Pagina('conti', 84, 48, umano=.01); c = p.c
    for b in range(16):
        ba = [38, 38, 41, 36][b // 2 % 4]
        p.metti(battente(c, ba, 1.4, .7, .25), b * 3, 0, .2)
        if b % 2: p.metti(battente(c, ba + 19, .8, .32, .3), b * 3 + 2, .25, .3)
        for t in (0, 1, 2): p.metti(corpo(c, .05, 1500, 'scatola', 'legno', .5) * (.09 if t else .14), b * 3 + t, -.4, .1)  # palline del pallottoliere
    return p.chiudi(.7), -29

def zampogna_frase(c, note, q, f_trasp=0):
    """Canna del canto: mai staccata; ogni nota nuova ha un abbellimento rapido dalla vicina."""
    s = sum(d for _, d in note) * q; k = n(s); f = np.zeros(k); i = 0
    for j, (m, d) in enumerate(note):
        z = min(k, i + n(d * q)); f[i:z] = hz(m + f_trasp)
        if j: g = n(c.u(.035, .055)); f[i:i + g] = hz(note[j][0] + f_trasp + (2 if note[j - 1][0] <= m else -2))
        i = z
    f[i:] = f[i - 1]; f = np.exp(basso(np.log(f) - np.log(f[0]), 45, 1)) * f[0]; return f

# «Tu scendi dalle stelle», Alfonso Maria de' Liguori (1696-1787), pubblico dominio. Solo la melodia, da it.wikipedia.org
# (li' in Mi bemolle), con i ritornelli gia' svolti. Notazione LilyPond relativa a do''.
NATALE_A = "bes8 bes4 c8 bes4 as8 as g4 f8 g as bes bes as g f4. f4 g8"
NATALE_R = "f4 g8 as4 g8 f4. c'4. bes8 c bes as g f"
NATALE_B = "g8 as bes as4 as8 f g as g4 g8 g as bes as4 as8 f g as g4. g4 f8 g as bes bes as g f4. f4 g8"
def natale():
    riga = ' '.join([NATALE_A, NATALE_R, 'g4. g4 g8', NATALE_R, 'es4.', NATALE_B, NATALE_R, 'g4. g4 g8', NATALE_R, 'es2.'])
    out = []; prec = 72; passo_prec = 0; ott = 5; gradi = 'cdefgab'; semi = [0, 2, 4, 5, 7, 9, 11]; dur = 1
    for tok in riga.split():
        i = 0; g = gradi.index(tok[0]); r = tok[1:]
        alt = -1 if r.startswith('es') or (tok[:2] in ('es', 'as')) else 0
        if alt: r = r[2:] if r.startswith('es') else r[1:]
        d = g - passo_prec  # relativo: l'intervallo piu' vicino
        if d > 3: ott -= 1
        if d < -3: ott += 1
        ott += r.count("'") - r.count(','); r = r.replace("'", '').replace(',', ''); passo_prec = g
        if r: dur = {'8': 1, '4': 2, '4.': 3, '2.': 6}[r]
        out.append((12 * (ott + 1) + semi[g] + alt - 1, dur))  # un semitono sotto: dal Mi bemolle al Re
    return out

def novena():
    """La novena degli zampognari sulla melodia che si usa da noi: zampogna sola, poi con la ciaramella."""
    mel = natale(); q = .40; tot = sum(d for _, d in mel); p = Pagina('novena', 60 / q, tot * 2 + 3, umano=0); c = p.c; s = (tot * 2 + 3) * q; k = p.L
    fia = 1 + .06 * basso(c.bianco(s), .4)[:k] * 150
    for m, g, pan, cent in ((38, 1.0, -.25, 0), (45, .7, .1, 3), (50, .6, -.1, -4)):
        y = ancia(np.full(k, hz(m) * 2 ** (cent / 1200)), .22, 0, 5, c); y = formanti(y, [(380, 250, 1), (950, 500, .8), (2100, 900, .35)]); p.metti(y * g * .085 * fia, 0, pan, .5)
    scala = [0, 2, 4, 5, 7, 9, 11]
    def terza(m): d = m - 62; i = scala.index(d % 12) + 7 * (d // 12) - 2; return 62 + scala[i % 7] + 12 * (i // 7)
    for giro in range(2):
        b0 = giro * tot + 1.5
        for note, liv, pan, forma, ris in ((mel, .15, 0, .2, [(700, 400, 1), (1500, 700, .9), (2700, 1000, .5)]), ([(terza(m), d) for m, d in mel], .09, -.15, .24, [(500, 300, 1), (1200, 600, .6)])):
            f = zampogna_frase(c, note, q); y = formanti(ancia(f, forma, 0, 5, c), ris); g = min(n(.12), len(y)); y[:g] *= np.linspace(0, 1, g); y[-g:] *= np.linspace(1, 0, g); p.metti(y * liv * (.8 if giro else 1), b0, pan, .5)
    # ciaramella nel secondo giro, un'ottava sopra: respira dopo le note lunghe
    f = zampogna_frase(c, mel, q, 12); e = np.ones(len(f)); b = 0
    for m, d in mel:
        b += d
        if d >= 3: e[max(0, n(b * q) - n(.28 * q)):n(b * q)] = 0
    y = formanti(ancia(f, .13, .002, 5, c), [(1500, 600, 1), (2600, 900, .9), (3900, 1200, .3)]) * basso(e, 14, 1); p.metti(y * .10, tot + 1.5, .3, .7)
    return p.chiudi(2.4, 4500), -25

def ballabile_disco():
    p = Pagina('ballabile_disco', 120, 64, umano=0); L = 56  # La bemolle; tutto a griglia, tutto uguale
    giro = [(0, [0, 4, 7]), (9, [9, 12, 16]), (5, [5, 9, 12]), (7, [7, 11, 14])] * 4
    for b, (r, ac) in enumerate(giro):
        for t in range(4):
            p.metti(tastiera(L - 24 + r + (7 if t % 2 else 0), .4, .8, 1), b * 4 + t, 0, .05)
            for m in ac: p.metti(tastiera(L + m, .18, .22), b * 4 + t + .5, -.3, .1)
            x = alto(p.c.bianco(.06), 6000) * np.exp(-tempo(.06) / .012); p.metti(x * .07, b * 4 + t + .5, .3, .05)
            if t % 2 == 0: p.metti(tonfo(p.c, .16, 70, .6, .05) * .6, b * 4 + t, 0, 0)
        for t, m in ((0, 24), (1, 28), (1.5, 26), (2, 24), (3, 19)) if b % 4 != 3 else ((0, 23), (1, 26), (2, 31)): p.metti(tastiera(L + m, .5, .5, 2), b * 4 + t, .3, .2)  # campanellini
    y = p.chiudi(.35, 6000); f = p.c.bianco(len(y) / HZ)[:len(y)]
    return np.stack([banda(np.tile(ch, 2), 140, 6500, 1)[len(ch):] + .004 * f for ch in y.T], 1), -26

def menu():
    p = Pagina('menu', 60, 60, umano=.03); c = p.c
    for i, (b, m, d) in enumerate(tema()):
        if i in (4, 7, 13, 16): continue
        p.metti(battente(c, m, d * 1.4, .55, .35), 3 + b * 1.5, .1, .7)
    for b in range(8): p.metti(battente(c, TEMA_BASSO[b], 4, .6, .22), 3 + b * 4.5, -.2, .5)
    p.metti(lira(c, [(0, 62, 6), (6, 60, 3), (9, 57, 7)], .55), 42, .25, .8)
    return p.chiudi(2.6, 3200), -27

def _anna(nome, bpm, giri, melodia, accomp, salta=lambda i: False, liv=-25, t60=1.1):
    p = Pagina(nome, bpm, 24 * giri, umano=.01); c = p.c
    for g in range(giri):
        for i, (b, m, d) in enumerate(tema()):
            if not salta(i): melodia(p, c, g * 24 + b, m, d, g)
        for b in range(8): accomp(p, c, g * 24 + b * 3, TEMA_BASSO[b], TEMA_TERZA[b], g, b)
    return p.chiudi(t60), liv
def _org(v, ott=0): return lambda p, c, b, m, d, g: [p.metti(organetto(c, m + o, d * p.q * .94, v * (1 if o == 0 else .4)), b, .15, .35) for o in ((0, ott) if ott else (0,))]
def _valzer(v, tamb=False):
    def f(p, c, b, r, t, g, bat):
        p.metti(battente(c, r, 1.2, .85 * v, .4), b, -.25, .25)
        for k in (1, 2):
            for i, m in enumerate((r + 12, r + 12 + t, r + 19)): p.metti(battente(c, m, .35, .36 * v, .5), b + k + i * .02, -.25, .25)
            if tamb: p.metti(tamburello(c, .32, 'tac'), b + k, .35, .2)
        if tamb: p.metti(tamburello(c, .6, 'tum'), b, .35, .2)
    return f
def anna_vivace(): return _anna('anna_vivace', 172, 3, _org(1), _valzer(1))
def anna_ballo(): return _anna('anna_ballo', 132, 3, _org(1), _valzer(.9), liv=-26)
def anna_festa(): return _anna('anna_festa', 152, 2, _org(1, 12), _valzer(1, True), liv=-24)
def anna_ninnananna():
    def acc(p, c, b, r, t, g, bat): p.metti(battente(c, r, 2, .45, .2), b, -.15, .4); p.metti(battente(c, r + 12 + t, 1.2, .22, .25), b + 1.5, -.05, .4)
    return _anna('anna_ninnananna', 84, 2, lambda p, c, b, m, d, g: p.metti(battente(c, m, d * p.q + .4, .5, .28), b, .1, .55), acc, liv=-28, t60=1.4)
def anna_lenta():
    def acc(p, c, b, r, t, g, bat): p.metti(battente(c, r, 3, .5, .2), b, -.15, .5)
    return _anna('anna_lenta', 64, 2, lambda p, c, b, m, d, g: p.metti(organetto(c, m, d * p.q * .96, .7, 7, .55), b, .1, .8), acc, lambda i: i % 3 == 1 or i % 7 == 5, -28, 2.2)
def anna_duenote():
    p = Pagina('anna_duenote', 60, 7, False, 0, 1.2); p.metti(battente(p.c, 69, 3, .6, .3), secondi=.02, stanza_=.7); p.metti(battente(p.c, 74, 4.5, .55, .28), secondi=1.8, stanza_=.8)
    return p.chiudi(2.0, 3000), -30

def finale_salvi():
    p = Pagina('finale_salvi', 72, 48, False, .02, 4); c = p.c
    for i, (b, m, d) in enumerate(tema()):
        p.metti(battente(c, m, d, .6, .4), b, .15, .5)
        p.metti(organetto(c, m, d * p.q * .95, .75, 9, .7), 24 + b, .1, .6); p.metti(organetto(c, m - 3 if m % 12 in (2, 9, 6) else m - 4, d * p.q * .95, .35, 9, .6), 24 + b, -.2, .6)
    for b in range(16): r = TEMA_BASSO[b % 8]; p.metti(battente(c, r, 3, .7, .3), b * 3, -.2, .4); p.metti(battente(c, r + 12 + TEMA_TERZA[b % 8], 1.5, .35, .35), b * 3 + 1, -.1, .4); p.metti(battente(c, r + 19, 1.5, .3, .35), b * 3 + 2, -.05, .4)
    return p.chiudi(1.8, 3800), -25

def finale_presi():
    p = Pagina('finale_presi', 60, 20, False, 0, 2); c = p.c; s = 19.5
    e = linea(s, [(0, 0), (3, 1), (11, .8), (s, 0)])
    p.metti((basso(ancia(np.full(n(s), hz(38)), .3, 0, 5, c), 420) * .16 + .07 * rete(s, 51.91, ((2, 1), (3, .6), (4, .3))) * linea(s, [(0, 0), (8, 0), (14, 1), (s, .6)])) * e, 0, 0, .4)
    p.metti(lira(c, [(0, 69, 4), (4.2, 74, 5.5)], .6), 2.5, .2, 1)  # le prime due note del tema, e basta
    return p.chiudi(2.8, 2600), -29


BRANI = [bottega_base, bottega_ritmo, bottega_tensione, sera, notte_casa, conti, novena, ballabile_disco, menu, anna_vivace, anna_ballo, anna_ninnananna, anna_festa, anna_lenta, anna_duenote, finale_salvi, finale_presi]

def fai(nome):
    y, liv = globals()[nome](); y = np.stack([np.fft.irfft(np.fft.rfft(ch) * (1 / np.sqrt(1 + (35 / np.maximum(np.fft.rfftfreq(len(ch), 1 / HZ), 1e-3)) ** 6)), len(ch)) for ch in y.T], 1)
    L = -.691 + 10 * np.log10(sum(10 ** ((livello(ch, 3) + .691) / 10) for ch in y.T)) - 1.5
    g = liv - L; picco = 20 * np.log10(np.abs(y).max()) + g
    w = salva('../../../Temp/audio/m_' + nome, y, min(picco, -4), True)
    out = os.path.join(USCITA, 'musica', nome + '_1.ogg'); os.makedirs(os.path.dirname(out), exist_ok=True)
    subprocess.run(['ffmpeg', '-y', '-loglevel', 'error', '-i', w, '-c:a', 'libvorbis', '-q:a', '6', out], check=True)
    return nome, round(len(y) / HZ, 2), round(min(picco, -4), 1), round(min(0, -4 - picco), 1), w

if __name__ == '__main__':
    t = time.time(); scelti = [b.__name__ for b in BRANI if not sys.argv[1:] or b.__name__ in sys.argv[1:]]
    with ProcessPoolExecutor(8) as ex: r = list(ex.map(fai, scelti))
    for a in r: print(*a[:4])
    print(round(time.time() - t), 's')
