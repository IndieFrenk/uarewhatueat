"""Musica da chiesa: canti di pubblico dominio (fonti in design/audio/fonti), arrangiati e suonati da qui.
python design/audio/chiesa.py [nome ...]"""
import os, re, sys, time
from concurrent.futures import ProcessPoolExecutor
import musica as M
from musica import *

FONTI = os.path.join(os.path.dirname(os.path.abspath(__file__)), 'fonti')
VOCALI = {'a': (720, 1180), 'e': (460, 1850), 'i': (300, 2150), 'o': (450, 880), 'u': (330, 760)}


def gabc(nome, inizio, fine, finale):
    """Legge il gregoriano: [(midi, durata in note semplici, vocale, inizio sillaba)]; None = respiro. finale: nota (midi) su cui portare l'ultima."""
    t = open(os.path.join(FONTI, nome + '.gabc'), encoding='utf8').read().split('%%')[1]
    chiave, bem, riga = re.match(r'\s*\((c)(b?)(\d)\)', t).groups(); do = 'dfhj'.index('dfhj'[int(riga) - 1]) * 2 + 3
    t = re.sub(r'<sp>.*?</sp>|<[^>]+>|\[[^\]]*\]', '', t[t.index(')') + 1:]); t = t[t.index(inizio):]; t = t[:t.index(fine)] if fine else t
    out = []; scala = [0, 2, 4, 5, 7, 9, 11]; voc = 'a'
    for testo, note in re.findall(r'([^()]*)\(([^)]*)\)', t):
        v = [q for q in testo.lower().replace('æ', 'e').translate(str.maketrans('áéíóúý', 'aeioui')) if q in 'aeiou']
        if testo.strip().lower().endswith(('gau',)): v = ['a']
        if v: voc = v[0]
        if re.fullmatch(r'[,;:\s]+', note): out.append((None, {',': .8, ';': 1.4}.get(note.strip()[0], 2.2), '', True)); continue
        molli = set(re.findall(r'([a-m])x', note)); note = re.sub(r'[a-m]x', '', note); prima = True
        for m in re.finditer(r"([a-mA-M])([^a-mA-M]*)", note):
            p = 'abcdefghijklm'.index(m[1].lower()) - do; g = p % 7; semi = scala[g] + 12 * (p // 7)
            if (bem and g == 6) or m[1].lower() in molli: semi -= 1
            out.append((60 + semi, 2.0 if '.' in m[2] else 1.6 if '_' in m[2] else 1.0, voc, prima)); prima = False
    ult = [x[0] for x in out if x[0]][-1]; return [(None if a is None else a + finale - ult, b, c, d) for a, b, c, d in out]


def ly(voce):
    t = open(os.path.join(FONTI, 'adeste_fideles.ly'), encoding='utf8').read(); r = next(x for x in t.split('\n') if x.startswith(voce + ' = '))
    r = re.sub(r'\\key \w \\major|\\time \d/\d|\\partial \d', '', r.split('=', 1)[1]); out = []; d = 1.0
    for n_, alt, ott, du, pt in re.findall(r"(?<![\\\w])([a-gr])(is|es)?([',]*)(\d*)(\.*)(?!\w)", r):
        if du: d = 4 / int(du) * (1.5 if pt else 1)
        out.append((None if n_ == 'r' else 48 + {'c': 0, 'd': 2, 'e': 4, 'f': 5, 'g': 7, 'a': 9, 'b': 11}[n_] + {'is': 1, 'es': -1}.get(alt, 0) + 12 * (ott.count("'") - ott.count(',')), d))
    return out


# ---------------------------------------------------------------- strumenti
_canne = {}
def canna(m):  # ogni canna ha la sua stonatura, sempre quella
    if m not in _canne: _canne[m] = Caso('canna', m).u(-6, 6)
    return hz_t(m) * 2 ** (_canne[m] / 1200)

def organo(c, m, dur, v=1, registro='flauto'):
    s = dur + .12; t = tempo(s); k = len(t); f = canna(m); arm = {'flauto': [1, .12, .22, .03, .06], 'principale': [1, .55, .4, .26, .18, .12, .08, .05], 'pedale': [1, .3, .08, .04]}[registro]
    e = np.clip(t / .05, 0, 1) ** .7 * np.clip((s - t) / .09, 0, 1); aria = 1 + .012 * np.sin(2 * np.pi * 5.1 * t + m) + .02 * basso(c.bianco(s)[:k], 1.5) * 90
    y = sum(a * np.sin(2 * np.pi * f * (i + 1) * t + i) for i, a in enumerate(arm) if f * (i + 1) < 15000)
    soffio_ = banda(c.bianco(s)[:k], f * 1.8, min(f * 5, 15000), 1); return (y * e * aria + soffio_ * (.05 * e + .35 * np.exp(-t / .025))) * v * .22

def voce(c, linea_, stile):
    """Una persona che canta: linea_ = [(inizio s, durata s, midi, vocale, sillaba nuova)]."""
    f_min, stona, rit, fiato, g = stile; s = max(a + d for a, d, *_ in linea_) + .5; k = n(s); lf = np.full(k, np.log(hz_t(linea_[0][2]))); e = np.zeros(k); y = np.zeros(k)
    for a, d, m, v, nuova in linea_:
        i, z = n(a + rit + .001), min(k, n(a + d + rit)); lf[i:] = np.log(hz_t(m) * 2 ** ((stona + c.u(-9, 9)) / 1200)); e[i:z] = 1
        if nuova: e[i:min(k, i + n(.045))] = .15
    lf = basso(lf - lf[0], 9, 1) + lf[0]; e = basso(e, 11, 1); vib = 1 + .005 * np.sin(2 * np.pi * np.cumsum(5.2 + 60 * basso(c.bianco(s)[:k], 1)) / HZ) * np.clip(basso(e, 2, 1), 0, 1)
    src = ancia(np.exp(lf) * vib, .3, 0, 5, c); src = src + .7 * alto(src, 900, 1) + fiato * banda(c.bianco(s)[:k], 700, 5000, 1); pesi = {}
    for a, d, m, v, _ in linea_: w = pesi.setdefault(v, np.zeros(k)); w[n(a + rit + .001):min(k, n(a + d + rit))] = 1
    for v, w in pesi.items():
        F1, F2 = VOCALI[v]; q = f_min; y += formanti(src, [(F1 * q, 140, 1), (F2 * q, 240, .9), (2750 * q, 420, .5), (3500 * q, 500, .22)]) * np.clip(basso(w, 14, 1), 0, 1)
    return y * e * g * .5

def persone(nome, quante):
    c = Caso(nome); out = []
    for i in range(quante):
        donna = i % 2 == 1; out.append((c.u(1.1, 1.2) if donna else c.u(.95, 1.03), c.u(-14, 14) if quante > 1 else 0, c.u(0, .075) if quante > 1 else 0, c.u(.03, .09), c.u(.7, 1), donna))
    return out

def linea_da(note, unita, t0=0):
    out = []; t = t0
    for m, d, v, nuova in note:
        if m is not None: out.append((t, d * unita, m, v, nuova))
        t += d * unita
    return out, t


# ---------------------------------------------------------------- brani
def organo_domenica():
    """«Rorate caeli», introito della quarta domenica d'Avvento: prima sola sul bordone, poi a due voci."""
    note = gabc('rorate_caeli', 'RO', 'E(i)', 62); u = .47; tot = sum(x[1] for x in note) * u; p = Pagina('organo_domenica', 60, 1, umano=.006, s=2 * tot + 5); c = p.c; t = .2
    scala = [0, 2, 3, 5, 7, 9, 10]
    def sotto(m): d = m - 62; i = min(range(-14, 15), key=lambda j: abs(scala[j % 7] + 12 * (j // 7) - d)); i -= 2 if i > 0 else 5 if i < 0 else 7; return 62 + scala[i % 7] + 12 * (i // 7)
    frasi = []; ini = 0
    for giro in range(2):
        a = t; f0 = t
        for m, d, _, _ in note:
            if m is None:
                frasi.append((f0, t - f0 + d * u * .6, giro)); t += d * u; f0 = t; continue
            p.metti(organo(c, m + 12, d * u * 1.02, .8, 'flauto'), secondi=t, pan=.1, stanza_=.6)
            if giro: p.metti(organo(c, m, d * u * 1.02, .4, 'principale'), secondi=t, pan=0, stanza_=.6); p.metti(organo(c, sotto(m), d * u * 1.02, .42, 'principale'), secondi=t, pan=-.15, stanza_=.6)
            t += d * u
        t += 1.6
    for i, (a, d, giro) in enumerate(frasi):
        b = 38 if not giro else [38, 45, 41, 43, 45, 38][i % 6]
        p.metti(organo(c, b, d, .75, 'pedale'), secondi=a, stanza_=.4)
        if not giro: p.metti(organo(c, 57, d, .22, 'flauto'), secondi=a, pan=-.2, stanza_=.5)
    return p.chiudi(2.6, 4200), -27

def _canto(nome, quante, liv):
    note = gabc('veni_emmanuel', 'VE', '2. Ve', 62); u = .40; p = Pagina(nome, 60, 1, False, 0, 3.5, s=sum(x[1] for x in note) * u + .6); c = p.c; lin, _ = linea_da(note, u, .2)
    for i, (q, st, rit, fi, g, donna) in enumerate(persone(nome, quante)):
        if quante == 1: q, donna = 1.15, True
        lin2 = [(a, d, m + (12 if donna else 0) - (0 if quante > 1 else 0), v, nu) for a, d, m, v, nu in lin]
        p.metti(voce(Caso(nome + 'v', i), lin2, (q, st, rit, fi, g)) * (1.1 if not donna else .8), secondi=0, pan=(-.7 + 1.4 * i / max(1, quante - 1)) if quante > 1 else -.1, stanza_=.55)
    return p.chiudi(2.4, 3600), liv
def canto_pieno(): return _canto('canto_pieno', 9, -25)
def canto_pochi(): return _canto('canto_pochi', 3, -28)
def canto_solo(): return _canto('canto_solo', 1, -31)

# vocale di ogni nota del soprano: Adeste fideles laeti triumphantes / venite venite in Bethlehem / natum videte Regem angelorum / venite adoremus (3) Dominum
CANTATE = "aeeieeeiiuae" + "eieeieieeeee" + "auieeeeaeoou" + "eieaoeu" * 3 + "oiiuu"
def _adeste(q, pedaggio=0): return [(None if m is None else m - 5, d) for m, d in ly(q)]
BPM = 76
def _pagina_notte(nome):
    tot = sum(d for _, d in ly('Soprano')); return Pagina(nome, BPM, tot + 4, umano=0), tot
def mezzanotte_base():
    """«Adeste fideles» spoglio: un flauto d'organo e una voce sola."""
    p, tot = _pagina_notte('mezzanotte_base'); c = p.c; b = 0
    for m, d in _adeste('Soprano'):
        if m: p.metti(organo(c, m + 12, d * p.q * .97, .7, 'flauto'), b, .1, .6)
        b += d
    b = 0
    for m, d in _adeste('Bass'):
        if m: p.metti(organo(c, m, d * p.q * .97, .4, 'pedale'), b, -.1, .5)
        b += d
    p.metti(voce(Caso('notte', 0), _parole(_adeste('Soprano'), p.q), (1.0, 0, 0, .05, .8)), 0, -.05, .55)
    return p.chiudi(2.6, 4000), -26
def _parole(mel, q):
    """Le altre parti dicono la vocale che il soprano dice in quel momento."""
    tempi = []; b = 0; i = 0
    for m, d in _adeste('Soprano'):
        if m: tempi.append((b, CANTATE[i])); i += 1
        b += d
    assert i == len(CANTATE)
    out = []; b = 0
    for m, d in mel:
        if m: out.append((b * q, d * q * .97, m, [v for s, v in tempi if s <= b + 1e-6][-1], True))
        b += d
    return out
def mezzanotte_pieno():
    """Lo strato di chi c'è: coro a quattro parti, organo pieno, bordone di zampogna."""
    p, tot = _pagina_notte('mezzanotte_pieno'); c = p.c
    for parte, pan, ott in (('Soprano', .35, 12), ('Alto', .1, 12), ('Tenor', -.2, 0), ('Bass', -.4, 0)):
        mel = _adeste(parte); b = 0
        for m, d in mel:
            if m: p.metti(organo(c, m + ott, d * p.q * .97, .28, 'principale'), b, pan * .5, .6)
            b += d
        for i, (q, st, rit, fi, g, _) in enumerate(persone(parte, 3)):
            q = c.u(1.12, 1.2) if ott else c.u(.93, 1.0); p.metti(voce(Caso(parte, i), [(a, d, m + ott, v, nu) for a, d, m, v, nu in _parole(mel, p.q)], (q, st, rit, fi, g)) * .8, 0, pan + .12 * (i - 1), .6)
    s = p.L / HZ; k = p.L; e = linea(s, [(0, 0), (3, 1), (s - 4, 1), (s, 0)])[:k]
    for m, g in ((38, .7), (45, .45)): p.metti(formanti(ancia(np.full(k, hz_t(m)), .22, 0, 5, c), [(380, 250, 1), (950, 500, .7)]) * .07 * g * e, 0, 0, .5)
    return p.chiudi(2.8, 4200), -24

BRANI = [organo_domenica, canto_pieno, canto_pochi, canto_solo, mezzanotte_base, mezzanotte_pieno]
def fai(nome): setattr(M, nome, globals()[nome]); return M.fai(nome)
if __name__ == '__main__':
    t = time.time()
    if '--note' in sys.argv:
        N = 'do do# re mib mi fa fa# sol lab la sib si'.split(); g = lambda q: ' '.join('|' if x[0] is None else N[x[0] % 12] + str(x[0] // 12 - 1) for x in q)
        print('Rorate:', g(gabc('rorate_caeli', 'RO', 'E(i)', 62))); print('Veni:', g(gabc('veni_emmanuel', 'VE', '2. Ve', 62)))
        for v in ('Soprano', 'Alto', 'Tenor', 'Bass'): q = ly(v); print(v, len(q), 'battiti', sum(d for _, d in q), g(q))
        sys.exit()
    scelti = [b.__name__ for b in BRANI if not sys.argv[1:] or b.__name__ in sys.argv[1:]]
    with ProcessPoolExecutor(6) as ex:
        for a in ex.map(fai, scelti): print(*a[:4])
    print(round(time.time() - t), 's')
