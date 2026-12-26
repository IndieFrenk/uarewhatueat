"""Gli effetti: una funzione per suono, f(c) -> traccia mono, con c = caso ripetibile della variante.
@suono(id, varianti, livello, loop): livello = loudness di breve periodo (dB, pesata K); il picco non supera mai -3 dB."""
import numpy as np
from scipy import signal
from motore import *

SUONI = {}
def suono(nome, varianti=4, livello=-24, loop=False, bassi=60):
    def d(f): SUONI[nome] = (f, varianti, livello, loop, bassi); return f
    return d


# ------------------------------------------------ mattoni
def grani(c, s, quanti, f_a, f_b, ms=(1, 5), forma=None):
    """Rottura a grani: neve, cellophane, brace, carta."""
    y = np.zeros(n(s + .05))
    for _ in range(int(quanti)):
        q = c.u(0, 1) if forma is None else forma(c)
        d = c.u(*ms) / 1000; f = np.exp(c.u(np.log(f_a), np.log(f_b))); k = n(d * 4)
        g = c.g.standard_normal(k) * np.exp(-np.arange(k) / HZ / d)
        g = banda(g, f * .7, min(f * 1.4, 22000), 1) * c.u(.2, 1) ** 2
        i = n(max(0, q) * s); y[i:i + k] += g[:len(y) - i]
    return y

def soffio(c, s, a, b, punti):
    # non un soffio liscio: fibre e carta sfregano a piccoli strappi
    g = np.exp(.75 * np.clip(basso(c.bianco(s), 55, 1) * 21, -2.5, 2.5))
    return banda(c.bianco(s), a, b) * linea(s, punti) * g

def tonfo(c, s, f, scende=.6, dec=.05):
    t = tempo(s); fr = f * (scende + (1 - scende) * np.exp(-t / .03))
    return np.sin(2 * np.pi * np.cumsum(fr) / HZ) * np.exp(-t / dec) * np.clip(t / .002, 0, 1)

def scatto(c, f=2600, s=.05, mat='metallo', forma='piastra', ms=.15):
    return corpo(c, s, c.var(f, .06), forma, mat, ms, .03, -2) * np.exp(-tempo(s) / (s * .3))

def stoffa(c, s, forza=1):
    return soffio(c, s, 350, 3800, [(0, 0), (s * .25, 1), (s * .5, .45), (s * .7, .8), (s, 0)]) * forza

def cigolio(c, s, f0, f1, ruvido=26):
    """Legno o cardine che striscia: attacca e stacca a scatti."""
    t = tempo(s); imp = np.zeros(len(t)); q = .004
    while q < s - .01:  # intervalli irregolari, più fitti a metà corsa, ogni strappo diverso
        imp[n(q)] = np.exp(c.u(-1.6, .2)); q += np.exp(c.g.normal(0, .45)) / (ruvido * 3.2 * (.6 + .9 * np.sin(np.pi * q / s)))
    imp += .02 * c.bianco(s)[:len(t)]
    f = np.linspace(f0, f1, 6); y = np.zeros(len(t))
    for q in f[:3]:
        for k, a in ((1, 1), (2.1, .6), (3.7, .35)): y += signal.fftconvolve(imp, modi(.09, [q * k], [.07], [a]))[:len(t)]
    return y * linea(s, [(0, 0), (s * .2, 1), (s * .8, .7), (s, 0)])

def campanella(c, f, s=1.0, colpi=((0, 1),), t60=.9):
    y = np.zeros(n(s)); r = [1, 2.71, 5.15, 8.1]
    for t0, g in colpi:
        q = modi(s, [f * k for k in r], [t60 / (1 + .8 * i) for i in range(4)], [1, .55, .3, .12], c, .004)
        q += modi(s, [f * 1.006], [t60 * .8], [.4]); i = n(t0) if t0 else 0; y[i:] += q[:len(y) - i] * g
    return y

def rete(s, f=50, arm=((2, 1), (4, .5), (6, .3), (8, .12), (12, .06))):
    t = tempo(s); return sum(a * np.sin(2 * np.pi * f * k * t + k) for k, a in arm)


# ------------------------------------------------ interfaccia: carta, matita, timbro
@suono('ui/scorri', 4, -31, bassi=300)
def _(c): return grani(c, .035, 14, 1800, 6500, (.6, 2))
@suono('ui/cursore', 4, -33, bassi=300)
def _(c): return corpo(c, .05, c.var(1500, .05), 'barra', 'legno', .5)
@suono('ui/conferma', 4, -27, bassi=70)
def _(c): return somma((tonfo(c, .12, c.var(170, .06), .7, .028), 0, .9), (corpo(c, .12, c.var(430, .05), 'scatola', 'legno', 1.2), 0, .7), (grani(c, .05, 16, 1500, 6000), .004, .35))
@suono('ui/indietro', 4, -29, bassi=70)
def _(c): return somma((soffio(c, .13, 900, 5200, [(0, 0), (.03, 1), (.13, 0)]), 0, .55), (corpo(c, .09, c.var(300, .05), 'scatola', 'legno', 2), .07, .7))
@suono('ui/apri', 4, -28, bassi=90)
def _(c): return somma((soffio(c, .22, 700, 7000, [(0, 0), (.06, .5), (.13, 1), (.22, 0)]), 0, .6), (grani(c, .18, 34, 1400, 7000, (.5, 3)), .02, .8))
@suono('ui/chiudi', 4, -29, bassi=80)
def _(c): return somma((soffio(c, .15, 700, 5200, [(0, 0), (.04, 1), (.15, 0)]), 0, .6), (tonfo(c, .09, c.var(140, .07), .8, .022), .09, .8), (grani(c, .04, 14, 1200, 5000), .09, .5))
@suono('ui/errore', 3, -27, bassi=70)
def _(c): return somma((corpo(c, .13, c.var(196, .02), 'scatola', 'legno', 3), 0, 1), (corpo(c, .15, c.var(175, .02), 'scatola', 'legno', 3), .1, 1))
@suono('ui/avviso', 4, -29, bassi=200)
def _(c):  # scontrino che esce: aghi della stampante
    y = np.zeros(n(.26))
    for i in range(int(c.u(9, 12))):
        q = scatto(c, 2300, .02, 'latta'); k = n(.017 * i + c.u(0, .002)); y[k:k + len(q)] += q * c.u(.5, 1)
    return somma((y, 0, .8), (grani(c, .1, 24, 2000, 8000), .17, .7))
@suono('ui/indizio', 2, -26, bassi=60)
def _(c):  # matita sul quaderno, poi una corda di battente che resta
    tr = sum((somma((soffio(c, .09, 1600, 6500, [(0, 0), (.02, 1), (.09, 0)]), .13 * i + c.u(0, .03), 1)) if False else np.pad(soffio(c, .09, 1600, 6500, [(0, 0), (.02, 1), (.09, 0)]), (n(.001 + .13 * i), n(.6 - .13 * i))) for i in range(4)))
    return somma((tr, 0, .35), (corda(c, 1.5, 146.83, .997, .45), .42, 1), (corda(c, 1.4, 220.0, .997, .4), .55, .7))
@suono('ui/quaderno', 3, -28, bassi=90)
def _(c): return somma((soffio(c, .3, 500, 6000, [(0, 0), (.1, .7), (.2, 1), (.3, 0)]), 0, .7), (grani(c, .25, 30, 1200, 6000), .03, .7), (tonfo(c, .1, 120, .8, .03), .27, .7))
@suono('ui/salvataggio', 1, -28, bassi=60)
def _(c): return somma((corda(c, 1.2, 146.83, .9975, .35), 0, 1), (corda(c, 1.2, 220, .9975, .3), .11, .8), (corda(c, 1.3, 293.66, .9975, .3), .23, .7))


# ------------------------------------------------ passi: tallone e punta, due tempi
# Ogni terreno ha un registro, una durata e una coda sua: si devono riconoscere a occhi chiusi.
def passo(c, tacco, punta, dt=.085): return somma((tacco, 0, 1), (punta, c.var(dt, .15), c.u(.55, .8)))
@suono('passi/neve', 6, -27, bassi=90)
def _(c):  # lunga e friabile: cristalli che cedono a strappi, poi lo scricchiolio
    def affondo(q, s): return somma((grani(c, s, q, 1400, 7500, (.8, 4), lambda k: k.u(0, 1) ** 1.3), 0, 1), (tonfo(c, .09, c.var(90, .1), .7, .03), 0, .25), (cigolio(c, s * .8, 900, 1300, 70), .02, .18))
    return passo(c, affondo(170, .2), affondo(130, .18), .15)
@suono('passi/selciato', 6, -28, bassi=120)
def _(c):  # secco e duro: la suola che picchia sul cubetto, senza coda
    k = lambda f: somma((corpo(c, .05, c.var(f, .1), 'scatola', 'pietra', .35, .06), 0, 1), (scatto(c, c.var(3200, .1), .018, 'pietra'), 0, .6), (tonfo(c, .05, c.var(150, .1), .7, .012), 0, .35))
    return passo(c, k(1100), k(1450), .065)
@suono('passi/asfalto', 6, -31, bassi=60)
def _(c):  # sordo e piatto, con un filo di sabbia che striscia
    k = lambda: somma((tonfo(c, .08, c.var(240, .1), .7, .018), 0, 1), (soffio(c, .08, 800, 3000, [(0, 0), (.01, 1), (.08, 0)]), 0, .6), (grani(c, .05, 14, 2500, 7000, (.5, 2)), .005, .5))
    return passo(c, k(), k(), .1)
@suono('passi/ghiaia', 6, -26, bassi=120)
def _(c):  # sassolini che rotolano: tanti colpi staccati, a lungo
    k = lambda s: somma((grani(c, s, 48, 900, 5500, (2, 9)), 0, 1), (grani(c, s, 9, 500, 1600, (6, 14)), 0, .8), (tonfo(c, .07, c.var(100, .1), .7, .02), 0, .4))
    return passo(c, k(.2), k(.17), .14)
@suono('passi/terra', 5, -31)
def _(c):  # sorda: un tonfo basso e qualche foglia
    k = lambda: somma((tonfo(c, .13, c.var(70, .1), .65, .04), 0, 1), (basso(grani(c, .08, 24, 150, 700, (2, 8)), 900), 0, .6))
    return passo(c, k(), k(), .11)
@suono('passi/piastrelle', 6, -28)
def _(c):  # tacco netto e chiaro, con la nota della piastrella
    k = lambda f: somma((corpo(c, .09, c.var(f, .05), 'piastra', 'ceramica', .25, .02), 0, 1), (scatto(c, c.var(4200, .08), .012, 'pietra'), 0, .4), (tonfo(c, .05, c.var(160, .08), .75, .012), 0, .3))
    return stanza(passo(c, k(1900), k(2350), .075), .25, c, .15, .006, 7000)
@suono('passi/legno', 6, -27)
def _(c):  # cavo: la tavola risuona sotto il piede
    k = lambda f: somma((corpo(c, .3, c.var(f, .08), 'scatola', 'legno_cavo', 3, .04), 0, 1), (tonfo(c, .18, c.var(80, .08), .85, .06), 0, .9))
    y = passo(c, k(130), k(175), .1)
    return somma((y, 0, 1), (cigolio(c, .18, 380, 500, 40), .08, .2 * (c.u(0, 1) > .5)))
@suono('passi/pietra', 5, -27)
def _(c):  # la chiesa: colpo sul marmo e coda lunga sotto la volta
    k = lambda f: somma((corpo(c, .12, c.var(f, .06), 'scatola', 'pietra', .6, .04), 0, 1), (tonfo(c, .1, 110, .75, .025), 0, .5))
    return stanza(passo(c, k(520), k(700), .11), 1.0, c, .45, .03, 4000, 2.5)


# ------------------------------------------------ persone
@suono('persone/siediti', 4, -30)
def _(c): return somma((stoffa(c, .32), 0, .7), (corpo(c, .25, c.var(150, .1), 'scatola', 'legno_cavo', 5), .24, .9), (cigolio(c, .25, 330, 260, 30), .27, .22))
@suono('persone/alzati', 3, -31)
def _(c): return somma((cigolio(c, .2, 260, 350, 34), 0, .25), (stoffa(c, .35), .04, .8))
@suono('persone/mano_giulia', 3, -34, bassi=150)
def _(c): return somma((stoffa(c, .2), 0, .8), (soffio(c, .08, 300, 1400, [(0, 0), (.02, 1), (.08, 0)]), .1, .6))


# ------------------------------------------------ porte
@suono('porte/bottega_campanello', 4, -24, bassi=600)
def _(c):  # ottone su molla: rimbalzi irregolari che si stringono
    t0, g, col = 0, 1.0, []
    while t0 < .62: col.append((t0, g)); t0 += c.u(.05, .13); g *= c.u(.6, .9)
    return campanella(c, c.var(2240, .012), 1.3, col, .75)
@suono('porte/vetro_apri', 3, -28)
def _(c): return somma((scatto(c, 1500, .05, 'metallo'), 0, .5), (cigolio(c, .45, 520, 640, 38), .05, .2), (soffio(c, .5, 120, 900, [(0, 0), (.2, 1), (.5, 0)]), .03, .5))
@suono('porte/vetro_chiudi', 3, -27)
def _(c): return somma((corpo(c, .3, c.var(240, .05), 'piastra', 'legno', 2), 0, 1), (corpo(c, .35, c.var(610, .04), 'piastra', 'vetro', .8) * np.exp(-tempo(.35) / .05), .004, .45), (scatto(c, 1700, .05), .06, .4))
@suono('porte/legno_apri', 4, -26)
def _(c): return somma((scatto(c, 900, .06), 0, .6), (corpo(c, .15, 260, 'scatola', 'legno', 1.5), .02, .5), (cigolio(c, c.u(.4, .55), c.var(300, .15), c.var(430, .15), 26), .1, .4), (soffio(c, .5, 90, 500, [(0, 0), (.25, 1), (.5, 0)]), .08, .3))
@suono('porte/legno_chiudi', 4, -25)
def _(c): return somma((tonfo(c, .2, c.var(82, .06), .8, .05), 0, 1), (corpo(c, .3, c.var(140, .06), 'scatola', 'legno_cavo', 2.5), 0, .9), (scatto(c, 950, .06), .035, .55))
@suono('porte/battente', 4, -28)
def _(c): return somma((cigolio(c, .32, c.var(380, .1), c.var(310, .1), 32), 0, .45), (corpo(c, .2, c.var(190, .08), 'scatola', 'legno', 2), .3, .9))
@suono('porte/chiusa', 3, -27)
def _(c): return somma(*[(somma((corpo(c, .15, c.var(210, .05), 'scatola', 'legno', 1.5), 0, 1), (scatto(c, 1100, .05), 0, .6)), t, g) for t, g in ((0, 1), (.13, .8))])
@suono('porte/bussano', 2, -23)
def _(c): return somma(*[(somma((corpo(c, .3, c.var(158, .04), 'scatola', 'legno_cavo', 2.2, .03), 0, 1), (tonfo(c, .12, 96, .8, .03), 0, .6)), t + c.u(0, .015), g) for t, g in ((0, .85), (.29, 1), (.58, .9))])
@suono('porte/cartello_giro', 4, -29, bassi=200)
def _(c): return somma((grani(c, .12, 20, 1200, 5000), 0, .5), *[(corpo(c, .1, c.var(700, .08), 'piastra', 'cartone', .8), .1 + .07 * i, .9 * .6 ** i) for i in range(4)], (campanella(c, 3300, .1, t60=.08), .1, .06))
@suono('porte/serranda', 4, -25)
def _(c):
    y = np.zeros(n(.95)); t0 = 0
    while t0 < .74:
        q = corpo(c, .2, c.var(310, .12), 'piastra', 'latta', .8, .05); i = n(t0 + .0001); y[i:i + len(q)] += q * c.u(.5, 1); t0 += c.u(.045, .075)
    return somma((y, 0, 1), (soffio(c, .85, 200, 2500, [(0, 0), (.1, 1), (.7, .8), (.85, 0)]), 0, .25), (tonfo(c, .2, 75, .8, .05), .74, .7))


# ------------------------------------------------ bottega
@suono('casa/interruttore', 4, -30, bassi=150)
def _(c): return somma((scatto(c, 1900, .025, 'plastica'), 0, .7), (corpo(c, .06, c.var(720, .06), 'scatola', 'plastica', .6), .006, 1))
@suono('bottega/neon_ronzio', 1, -40, True)
def _(c): return rete(4, 50) * (1 + .05 * np.sin(2 * np.pi * 1 * tempo(4))) + .05 * rete(4, 50, ((44, 1), (62, .7)))
@suono('bottega/neon_sfarfallio', 4, -31, bassi=90)
def _(c):
    s = .5; g = np.zeros(n(s)); t0 = 0
    while t0 < .42: d = c.u(.012, .05); g[n(t0 + .0001):n(t0 + d)] = c.u(.4, 1); t0 += d + c.u(.015, .07)
    return somma((rete(s, 50, ((2, 1), (4, .8), (6, .6), (10, .4), (14, .3), (22, .2))) * basso(g, 400), 0, .6), (grani(c, .4, 7, 3000, 9000, (.3, 1)), .01, .9))
@suono('bottega/frigo', 1, -40, True, 40)
def _(c): return anello(somma((rete(6.5, 50, ((1, .5), (2, 1), (3, .3), (4, .35), (6, .15))), 0, 1), (basso(c.bianco(6.5), 260) * 3, 0, .5), (banda(c.bianco(6.5), 700, 1500), 0, .05)), .5)

TOCCHI = {  # materiale: (prendi, posa)
    'cartone': (lambda c: somma((corpo(c, .1, c.var(260, .1), 'scatola', 'cartone', 1.5), 0, .8), (stoffa(c, .14), 0, .4)),
                lambda c: somma((corpo(c, .16, c.var(190, .1), 'scatola', 'cartone', 2.2), 0, 1), (tonfo(c, .1, 115, .8, .022), 0, .5), (corpo(c, .1, 300, 'scatola', 'legno', 2), .002, .35))),
    'vetro': (lambda c: somma((corpo(c, .25, c.var(2100, .07), 'coppa', 'vetro', .5) * np.exp(-tempo(.25) / .035), 0, .6), (stoffa(c, .12), 0, .35)),
              lambda c: somma((corpo(c, .3, c.var(1750, .06), 'coppa', 'vetro', .5) * np.exp(-tempo(.3) / .05), 0, .6), (corpo(c, .15, c.var(250, .06), 'scatola', 'legno', 1), 0, .9), (corpo(c, .2, c.var(2500, .05), 'coppa', 'vetro', .4) * np.exp(-tempo(.2) / .03), c.u(.03, .05), .2))),
    'latta': (lambda c: somma((corpo(c, .14, c.var(980, .08), 'tubo', 'latta', .6), 0, .7), (stoffa(c, .1), 0, .3)),
              lambda c: somma((corpo(c, .18, c.var(760, .07), 'tubo', 'latta', .6), 0, .8), (corpo(c, .14, c.var(270, .06), 'scatola', 'legno', 1), 0, .9))),
}
for _m, (_p, _q) in TOCCHI.items():
    suono('mani/prendi_' + _m, 4, -29)(_p); suono('mani/posa_' + _m, 4, -26)(_q)
@suono('mani/prendi_sacchetto', 4, -29, bassi=300)
def _(c): return grani(c, .24, 90, 1800, 9500, (.4, 2.2), lambda k: k.u(0, 1) ** 1.3)
@suono('mani/prendi_fresco', 4, -31)
def _(c): return somma((soffio(c, .14, 250, 1800, [(0, 0), (.03, 1), (.14, 0)]), 0, .8), (tonfo(c, .08, 130, .8, .02), .01, .5))
@suono('mani/posa_morbido', 4, -28)
def _(c): return somma((tonfo(c, .13, c.var(98, .08), .75, .03), 0, 1), (soffio(c, .12, 250, 1600, [(0, 0), (.01, 1), (.12, 0)]), 0, .5), (grani(c, .1, 14, 1500, 6000), 0, .25))
@suono('mani/lancia', 3, -30, bassi=120)
def _(c):
    s = .24; x = c.bianco(s); y = np.zeros(len(x)); k = 12; L = len(x) // k
    for i in range(k): y[i * L:(i + 1) * L] = banda(x, 260 + 90 * i, 900 + 260 * i, 1)[i * L:(i + 1) * L]
    return y * linea(s, [(0, 0), (.13, 1), (s, 0)])
@suono('mani/impatto', 6, -24)
def _(c):  # 1-2 cose dure (latta, scatole), 3-4 vetro che regge, 5-6 cose morbide
    urto = (tonfo(c, .16, c.var(105, .12), .7, .04), 0, 1); r = c.u(.09, .13)
    if c.i < 2: return somma(urto, (corpo(c, .2, c.var(640, .1), 'tubo', 'latta', .8), 0, .8), (corpo(c, .15, c.var(690, .1), 'tubo', 'latta', .8), r, .35), (corpo(c, .1, c.var(720, .1), 'tubo', 'latta', .8), r * 1.6, .15))
    if c.i < 4: return somma(urto, (corpo(c, .35, c.var(1500, .08), 'coppa', 'vetro', .4) * np.exp(-tempo(.35) / .07), 0, .8), (corpo(c, .2, c.var(1580, .08), 'coppa', 'vetro', .4) * np.exp(-tempo(.2) / .05), r, .35))
    return somma(urto, (soffio(c, .16, 200, 1500, [(0, 0), (.008, 1), (.16, 0)]), 0, .6), (corpo(c, .15, c.var(200, .1), 'scatola', 'cartone', 3), 0, .6))
@suono('mani/butta', 3, -27)
def _(c): return somma((stoffa(c, .18), 0, .4), (corpo(c, .25, c.var(200, .08), 'tubo', 'plastica', 2), .17, .9), (grani(c, .2, 30, 1200, 6000), .17, .5))
@suono('bottega/prezzatrice_scatto', 4, -28, bassi=250)
def _(c): return somma((scatto(c, 2400, .03, 'plastica'), 0, .8), (corpo(c, .04, c.var(1300, .04), 'barra', 'plastica', .4), 0, 1))
@suono('bottega/prezzatrice_stampa', 4, -25, bassi=150)
def _(c): return somma((corpo(c, .08, c.var(620, .05), 'scatola', 'plastica', .7), 0, .9), (scatto(c, 2100, .04), .012, .7), (grani(c, .07, 18, 2200, 8000), .08, .5), (corpo(c, .07, 780, 'scatola', 'plastica', .8), .15, .6))
@suono('bottega/affetta', 5, -29, bassi=90)
def _(c):  # la lama gira, il carrello scorre, la fetta cade
    s = .34; giro = banda(c.bianco(s), 1800, 5200) * linea(s, [(0, .1), (.09, 1), (.2, .7), (s, 0)])
    lama = sum(np.sin(2 * np.pi * f * tempo(s)) * a for f, a in ((c.var(1240, .02), .5), (c.var(2930, .02), .3))) * linea(s, [(0, 0), (.1, 1), (.24, .4), (s, 0)])
    return somma((giro, 0, .5), (lama, 0, .14), (corpo(c, .08, c.var(260, .06), 'scatola', 'metallo', 2), 0, .3), (tonfo(c, .09, c.var(190, .08), .7, .03), .22, .35))
@suono('bottega/incarta', 3, -27, bassi=150)
def _(c): return somma((soffio(c, .5, 1500, 8000, [(0, 0), (.08, 1), (.2, .3), (.33, .9), (.5, 0)]), 0, .7), (grani(c, .45, 40, 2000, 9000), .03, .7), (tonfo(c, .1, 170, .7, .03), .5, .5))
@suono('bottega/camion_consegna', 2, -27, bassi=35)
def _(c):
    s = 3.2; g = linea(s, [(0, 0), (.6, 1), (2.0, .8), (2.7, .25), (s, 0)])
    return somma((motore(c, s, linea(s, [(0, 46), (.8, 38), (2.2, 30), (s, 24)]), .05, 240, 700) * g, 0, 1), (soffio(c, .5, 1200, 8000, [(0, 0), (.02, 1), (.5, 0)]), 2.1, .22), *[(corpo(c, .3, c.var(170, .1), 'scatola', 'cartone', 3), t, .5) for t in (1.2, 1.75)])

def motore(c, s, giri, jitter, ris_a, ris_b, acuti=.3):
    """Monocilindrico: uno scoppio per giro, irregolare; giri = Hz per campione."""
    k = len(giri); fase = np.cumsum(giri * (1 + jitter * basso(c.g.standard_normal(k), 25) * 30)) / HZ; p = fase % 1
    imp = np.exp(-p * 9) * (1 - np.exp(-p * 260)); imp -= imp.mean()
    y = formanti(imp, [(ris_a * .5, ris_a * .4, 1.2), (ris_a, ris_a * .5, 1), (ris_b, ris_b * .5, .7), (ris_b * 2.3, ris_b, .3)])
    return y / np.std(y) + acuti * banda(c.g.standard_normal(k), 900, 4200, 1) * np.exp(-p * 5)


# ------------------------------------------------ cassa: ferro, molla, monete
@suono('cassa/cassetto_apri', 4, -24)
def _(c): return somma((scatto(c, 1300, .06), 0, .8), (campanella(c, c.var(1870, .006), .7, t60=.5), .012, .28), (soffio(c, .22, 250, 2600, [(0, 0), (.08, 1), (.22, .2)]), .03, .45), (corpo(c, .2, c.var(210, .05), 'scatola', 'legno', 2), .23, .8), (monete(c, 3, .1), .24, .22))
@suono('cassa/cassetto_chiudi', 4, -25)
def _(c): return somma((soffio(c, .17, 250, 2300, [(0, .2), (.1, 1), (.17, .4)]), 0, .4), (corpo(c, .25, c.var(180, .05), 'scatola', 'legno', 2), .16, 1), (scatto(c, 1200, .06), .175, .7), (monete(c, 3, .08), .17, .25))
def moneta_(c, f, s=.35):  # disco: modi quasi doppi, rimbalzo che accelera
    q = modi(s, [f, f * 1.012, f * 2.32, f * 4.1], [.3, .28, .16, .08], [1, .7, .5, .25], c, .01); return colpo(q, .12)
def monete(c, quante, sparse): return somma(*[(moneta_(c, c.u(3400, 6200), .25), c.u(0, sparse), c.u(.4, 1)) for _ in range(quante)])
@suono('cassa/moneta', 6, -27, bassi=400)
def _(c):
    f = c.u(3300, 5600); t0, g, st = 0, 1.0, []
    for i in range(int(c.u(2, 4.9))): st.append((moneta_(c, f), t0, g)); t0 += .075 * .6 ** i; g *= .5
    return somma(*st, (corpo(c, .06, 480, 'scatola', 'legno', .8), 0, .25))
@suono('cassa/banconota', 4, -30, bassi=300)
def _(c): return somma((grani(c, .18, 46, 1500, 7500, (.5, 3)), 0, 1), (soffio(c, .2, 900, 5000, [(0, 0), (.05, 1), (.1, .3), (.15, .7), (.2, 0)]), 0, .35))
@suono('cassa/scomparto', 4, -27, bassi=150)
def _(c): return somma((monete(c, 3, .09), 0, .8), (corpo(c, .12, 330, 'scatola', 'legno', 1), .01, .5))
@suono('cassa/resto', 4, -27, bassi=150)
def _(c): return somma((grani(c, .16, 34, 1500, 6500), 0, .45), (monete(c, 5, .22), .16, .7), (stoffa(c, .2), .25, .25))
@suono('cassa/incasso', 4, -24, bassi=90)
def _(c): return somma((corpo(c, .1, c.var(520, .04), 'scatola', 'plastica', 1), 0, .7), (scatto(c, 1500, .05), .05, .6), (campanella(c, c.var(1870, .004), .9, t60=.7), .09, .42), (corpo(c, .18, 200, 'scatola', 'legno', 2), .11, .5))
@suono('cassa/registro', 3, -28)
def _(c): return somma((soffio(c, .3, 500, 5500, [(0, 0), (.15, 1), (.3, 0)]), 0, .6), (tonfo(c, .12, 110, .8, .03), .28, .8), *[(soffio(c, .07, 1700, 6000, [(0, 0), (.02, 1), (.07, 0)]), .42 + .1 * i, .4) for i in range(4)])


# ------------------------------------------------ casa e cucina
def piatto(c, f=None): return corpo(c, .5, f or c.u(1150, 1900), 'coppa', 'ceramica', .5, .02) * np.exp(-tempo(.5) / .09)
@suono('casa/cena_piatti', 4, -27)
def _(c): return somma((piatto(c), 0, .8), (corpo(c, .15, 230, 'scatola', 'legno', 2), 0, .8), (piatto(c), .4, .5), *[(campanella(c, c.u(2700, 3900), .3, t60=.22), t, .16) for t in (.62, .7, 1.05)], (piatto(c), .98, .4))
@suono('casa/letto', 2, -31)
def _(c): return somma((stoffa(c, .6), 0, .8), (cigolio(c, .5, 240, 190, 18), .35, .3), (stoffa(c, .5), .65, .5))
@suono('casa/specchio', 1, -34, bassi=40)
def _(c):  # quasi niente: vetro sfiorato e un Re che appena batte
    s = 2.6; t = tempo(s); e = linea(s, [(0, 0), (1, 1), (s, 0)])
    return (np.sin(2 * np.pi * 146.83 * t) + .8 * np.sin(2 * np.pi * 148.2 * t) + .1 * np.sin(2 * np.pi * 2350 * t)) * e
@suono('casa/specchio_fronte', 3, -34, bassi=200)
def _(c): return soffio(c, .5, 500, 3200, [(0, 0), (.1, 1), (.25, .4), (.35, .8), (.5, 0)])
@suono('casa/tv_accendi', 2, -29)
def _(c): return somma((corpo(c, .08, 640, 'scatola', 'plastica', .8), 0, .9), (tonfo(c, .5, 62, .9, .12), .05, .7), (alto(c.bianco(.7), 1800) * linea(.7, [(0, 0), (.1, 1), (.4, .35), (.7, 0)]), .08, .25))
@suono('casa/tv_tg', 1, -36, True, 150)
def _(c):  # voce d'annunciatore senza parole, dall'altoparlante piccolo
    s = 8.6; y = np.zeros(n(s)); t0 = 0
    while t0 < s - .5:
        for _ in range(int(c.u(5, 11))):
            d = c.u(.08, .17); f = c.u(108, 138) * np.linspace(1, .94, n(d)); F1, F2 = c.u(320, 720), c.u(900, 2100)
            q = formanti(ancia(f, .25), [(F1, 130, 1), (F2, 190, .5), (2700, 300, .16)]) * np.hanning(n(d)); i = n(t0 + .001)
            if i + len(q) < len(y): y[i:i + len(q)] += q
            t0 += d * c.u(.85, 1.1)
            if t0 > s - .5: break
        t0 += c.u(.25, .6)
    return anello(banda(y / (np.std(y) + 1e-9) + .05 * c.bianco(s), 320, 3400), .4)
@suono('casa/tv_spegni', 2, -30)
def _(c): return somma((corpo(c, .08, 600, 'scatola', 'plastica', .8), 0, 1), (np.sin(2 * np.pi * np.cumsum(linea(.25, [(0, 1900), (.25, 60)])) / HZ) * np.exp(-tempo(.25) / .06), .01, .18))
@suono('casa/stufa', 1, -37, True, 50)
def _(c):  # brace: soffio grave e scoppi radi, mai regolari
    s = 12.6; y = somma((colore(c.bianco(s), -6) * (1 + .3 * basso(c.bianco(s), .6) * 60), 0, .35), (banda(c.bianco(s), 200, 700, 1), 0, .1))
    for t0 in c.poisson(s - .2, 2.6): q = grani(c, .03, c.u(2, 6), 900, 6000, (.4, 2)); i = n(t0 + .001); y[i:i + len(q)] += q * c.u(.3, 2.2)
    return anello(y, .6)
@suono('casa/telefono_squillo', 2, -26, bassi=200)
def _(c):
    if c.i == 0: return somma((moneta_(c, 3100), 0, .5), (corpo(c, .2, 420, 'scatola', 'latta', .8), .12, .7), (moneta_(c, 2700), .2, .3), (scatto(c, 1200, .05), .42, .4))  # gettone nella cabina
    s = 1.0; col = [(i / 24.0, 1 if i % 2 else .85) for i in range(24)]
    return somma((campanella(c, 1420, s + .3, col[::2], .25), 0, 1), (campanella(c, 1780, s + .3, col[1::2], .25), 0, .9))
@suono('cucina/impasto', 6, -28)
def _(c): return somma((tonfo(c, .16, c.var(84, .1), .7, .04), 0, 1), (soffio(c, .24, 180, 1300, [(0, 0), (.05, 1), (.24, 0)]), .01, .6), (corpo(c, .15, 170, 'scatola', 'legno_cavo', 6), .01, .5))
@suono('cucina/coltello', 4, -26)
def _(c): return somma((corpo(c, .16, c.var(310, .06), 'scatola', 'legno', .8), 0, 1), (scatto(c, 3100, .05), 0, .35), (grani(c, .04, 10, 700, 3500), 0, .4))
def bolle(c, s, ritmo, a, b):
    y = np.zeros(n(s + .2))
    for t0 in c.poisson(s, ritmo):
        d = c.u(.012, .05); f = np.exp(c.u(np.log(a), np.log(b))); t = tempo(d * 4)
        q = np.sin(2 * np.pi * (f * t + f * 2.2 * t * t)) * np.exp(-t / d) * c.u(.2, 1) ** 1.5; i = n(t0 + .001); y[i:i + len(q)] += q[:len(y) - i]
    return y[:n(s)]
@suono('cucina/acqua', 4, -28, bassi=150)
def _(c): e = linea(1.0, [(0, 0), (.1, 1), (.7, .8), (1, 0)]); return (bolle(c, 1.0, 190, 420, 2600) + .16 * banda(c.bianco(1.0), 900, 6000)) * e
@suono('cucina/frittura', 1, -31, True, 250)
def _(c): s = 6.6; return anello(.16 * banda(c.bianco(s), 1800, 9000, 1) * (1 + .2 * basso(c.bianco(s), 2) * 40) + grani(c, s, 1500, 1200, 8500, (.4, 2.2))[:n(s)], .5)
@suono('cucina/pentola', 1, -33, True, 90)
def _(c): s = 8.6; return anello(bolle(c, s, 30, 160, 720) + .05 * banda(c.bianco(s), 400, 2400, 1), .5)
@suono('cucina/momento', 2, -27, bassi=300)
def _(c): return somma((campanella(c, 1760, .5, t60=.4), 0, .5), (corpo(c, .12, 520, 'barra', 'legno', .8), 0, .8))
@suono('cucina/pronto', 2, -26, bassi=90)
def _(c): return somma((piatto(c, 1380), 0, .7), (corpo(c, .2, 220, 'scatola', 'legno', 2), 0, .8), (corda(c, 1.2, 293.66, .997, .5), .12, .6), (corda(c, 1.2, 369.4, .997, .5), .2, .5))
@suono('casa/barattolo', 3, -28, bassi=150)
def _(c): return somma((soffio(c, .3, 800, 3800, [(0, 0), (.1, 1), (.18, .2), (.25, .8), (.3, 0)]), 0, .4), (corpo(c, .3, c.var(1650, .05), 'coppa', 'vetro', .6) * np.exp(-tempo(.3) / .05), .3, .7))


# ------------------------------------------------ mezzi (loop: il tono lo cambia il gioco)
@suono('mezzi/apecar_motore', 1, -30, True, 40)
def _(c): s = 2.4; return anello(somma((motore(c, s, np.full(n(s), 40.0), .035, 260, 760), 0, 1), (grani(c, s, 90, 700, 2600, (2, 7))[:n(s)], 0, .5)), .4)
@suono('mezzi/vespina_motore', 1, -30, True, 50)
def _(c): s = 2.4; return anello(motore(c, s, np.full(n(s), 52.0), .025, 380, 1150, .22), .4)
@suono('mezzi/urto', 4, -23)
def _(c): return somma((tonfo(c, .2, c.var(80, .1), .7, .05), 0, 1), (corpo(c, .35, c.var(240, .12), 'piastra', 'latta', 1.2, .05), 0, .9), (grani(c, .15, 20, 1500, 6000), .02, .3))
@suono('mezzi/clacson', 2, -23, bassi=200)
def _(c): s = .45; f = np.full(n(s), (349.0, 466.0)[c.i]); return formanti(ancia(f, .2) + .7 * ancia(f * 1.19, .2), [(900, 500, 1), (2100, 900, .8), (3400, 900, .4)]) * linea(s, [(0, 0), (.015, 1), (.4, 1), (s, 0)])
@suono('mezzi/sali_scendi', 4, -28)
def _(c): return somma((stoffa(c, .2), 0, .4), (corpo(c, .2, c.var(200, .1), 'piastra', 'latta', 4), .15, .8), (cigolio(c, .2, 700, 560, 50), .18, .2))


# ------------------------------------------------ paese, clima, animali
def campana(c, f, s, colpi, t=9):
    """Campana fusa: hum, prima, terza minore, quinta, nominale (il Re del paese)."""
    r = [(.5, 1, .55), (1, .8, .6), (1.189, .5, .5), (1.5, .32, .3), (2, .17, .8), (2.52, .1, .4), (3.01, .07, .35), (4.1, .04, .25), (5.4, .025, .15)]
    y = np.zeros(n(s))
    for t0, g in colpi:
        q = sum(modi(s, [f * a, f * a * 1.0015 + .25], [t * d, t * d * .9], [v, v * .5], c, .0) for a, d, v in r) + .12 * colpo(np.pad(c.bianco(.02), (0, n(s) - n(.02))), .8)
        i = n(t0) if t0 else 0; y[i:] += q[:len(y) - i] * g
    return y
@suono('paese/campana_ora', 3, -24, bassi=60)
def _(c): return campana(c, 293.66, 10, [(0, 1), (2.1 + c.u(-.05, .05), .92), (4.2 + c.u(-.07, .07), .97)], 7)
@suono('paese/fontana', 1, -34, True, 150)
def _(c): s = 10.6; return anello(bolle(c, s, 90, 420, 2500) + .1 * banda(c.bianco(s), 700, 5000, 1), .5)
@suono('paese/cabina_ronzio', 1, -42, True, 60)
def _(c): return rete(4, 50, ((2, 1), (4, .4), (6, .2)))
def vento(c, s, base, fischio, raffiche):
    e = 1 + raffiche * np.clip(basso(c.bianco(s), .22) * 160, -.9, 2.2); g = basso(np.clip(e, .1, 3), 2)
    y = basso(colore(c.bianco(s), -5), base) * g
    fr = banda(c.bianco(s), 480, 620, 1) * .5 + banda(c.bianco(s), 830, 960, 1) * .3
    return y + fischio * fr * np.clip(g - 1.1, 0, 3) ** 1.5
@suono('meteo/vento_giorno', 2, -36, True, 40)
def _(c): return anello(vento(c, 42, 520, .25, .35), 2)
@suono('meteo/vento_notte', 2, -35, True, 40)
def _(c): return anello(vento(c, 42, 360, .7, .5), 2)
@suono('meteo/neve_fitta', 1, -37, True, 60)
def _(c): s = 22; return anello(vento(c, s, 900, .3, .45) + .22 * banda(c.bianco(s), 1500, 5200, 1) * (1 + .5 * np.clip(basso(c.bianco(s), .4) * 120, -.9, 2)), 2)
@suono('animali/uccelli', 5, -33, bassi=1200)
def _(c):  # passero o cinciallegra d'inverno: due o tre note
    y = np.zeros(n(1.3)); f0 = c.u(3200, 4600); t0 = .001
    for i in range(int(c.u(2, 6))):
        d = c.u(.05, .13); f = f0 * (c.u(.85, 1.2) + np.linspace(0, c.u(-.25, .25), n(d))); q = np.sin(2 * np.pi * np.cumsum(f) / HZ) * np.hanning(n(d)); k = n(t0); y[k:k + len(q)] += q * c.u(.5, 1); t0 += d + c.u(.03, .12)
    return y
@suono('animali/cane_lontano', 4, -34, bassi=200)
def _(c):  # due o tre latrati, già lontani: niente acuti
    y = np.zeros(n(2.2)); t0 = .001; f0 = c.u(260, 380)
    for i in range(int(c.u(2, 4.5))):
        d = c.u(.13, .2); f = f0 * linea(d, [(0, .75), (.04, 1.2), (d, .7)]); q = formanti(ancia(f, .3) + .5 * c.bianco(d), [(620, 300, 1), (1250, 400, .6)]) * linea(d, [(0, 0), (.015, 1), (.08, .7), (d, 0)]); k = n(t0); y[k:k + len(q)] += q * c.u(.6, 1); t0 += d + c.u(.18, .5)
    return stanza(basso(y, 1500), .8, c, .5)[:n(2.8)]
@suono('animali/galline', 4, -35, bassi=300)
def _(c):
    y = np.zeros(n(1.3)); t0 = .001
    for i in range(int(c.u(3, 7))):
        d = c.u(.05, .1) if i % 4 != 3 else c.u(.18, .3); f = c.u(420, 560) * linea(d, [(0, 1), (d * .5, 1.3), (d, .9)]); q = formanti(ancia(f, .3), [(1000, 350, 1), (2300, 600, .5)]) * np.hanning(n(d)); k = n(t0); q = q[:len(y) - k]; y[k:k + len(q)] += q * c.u(.5, 1); t0 += d + c.u(.05, .16)
        if t0 > 1.0: break
    return y


# ------------------------------------------------ letti d'ambiente (stanza che respira)
def fondo(c, s, taglio, extra=()): return somma((basso(colore(c.bianco(s), -6), taglio), 0, 1), *extra)
@suono('ambiente/bottega', 1, -39, True, 40)
def _(c):
    s = 31; y = fondo(c, s, 420, ((rete(s, 50, ((2, 1), (4, .3), (6, .15))), 0, .2),))
    for t0 in c.poisson(s - 1, .22): q = corpo(c, .2, c.u(170, 340), 'scatola', 'legno_cavo', 3); i = n(t0 + .01); y[i:i + len(q)] += q * c.u(.3, 1)
    return anello(y, 1)
@suono('ambiente/casa', 1, -40, True, 40)
def _(c):  # l'orologio a muro: un secondo vero, tic e tac diversi
    s = 32; y = fondo(c, s, 300)
    for i in range(int(s)):
        q = corpo(c, .09, 1050 if i % 2 else 890, 'scatola', 'legno', .5, .01); k = n(i + .3); q = q[:len(y) - k]; y[k:k + len(q)] += q * .9
    return anello(y, 2)[:n(30)]
@suono('ambiente/bar', 1, -36, True, 60)
def _(c):
    s = 31; y = fondo(c, s, 500, ((mormorio(c, s, 4), 0, .8), (rete(s, 50, ((2, 1), (4, .4))), 0, .15)))
    for t0 in c.poisson(s - 1, .55): q = corpo(c, .3, c.u(1900, 3100), 'coppa', 'vetro', .5) * np.exp(-tempo(.3) / .05); i = n(t0 + .01); y[i:i + len(q)] += basso(q, 5000) * c.u(.3, 1.2)
    return anello(y, 1)
@suono('ambiente/chiesa', 1, -41, True, 35)
def _(c):
    s = 32; y = fondo(c, s, 220)
    for t0 in c.poisson(s - 4, .16):
        q = stanza(corpo(c, .2, c.u(140, 420), 'scatola', 'legno_cavo', 3), 2.2, c, .8); i = n(t0 + .01); q = q[:len(y) - i]; y[i:i + len(q)] += q * c.u(.2, .8)
    return anello(y, 2)
@suono('ambiente/setta', 1, -37, True, 50)
def _(c): s = 31; return anello(fondo(c, s, 380, ((mormorio(c, s, 5), 0, .7), (rete(s, 51.91, ((1, .6), (2, 1), (4, .4), (8, .15))), 0, .35))), 1)  # il ronzio è un La bemolle
@suono('ambiente/botteghe', 3, -39, True, 40)
def _(c):  # 1 macelleria: la cella; 2 panificio: il forno a legna; 3 fioraia: l'acqua nei secchi
    s = 21; y = fondo(c, s, 380)
    if c.i == 0: return anello(somma((y, 0, 1), (rete(s, 50, ((1, .4), (2, 1), (4, .4), (6, .2))), 0, .45)), 1)
    if c.i == 1:
        y = somma((y, 0, 1), (basso(c.bianco(s), 170) * (1 + .3 * np.sin(2 * np.pi * tempo(s) * 3 / 20)) * 8, 0, .6))
        for t0 in c.poisson(s - 1, 1.3): q = grani(c, .03, c.u(2, 5), 900, 5000, (.4, 2)); i = n(t0 + .01); y[i:i + len(q)] += q * c.u(.3, 1.3)
        return anello(y, 1)
    for t0 in c.poisson(s - 2, .7): q = bolle(c, .15, 12, 700, 1700); i = n(t0 + .01); y[i:i + len(q)] += q * c.u(.5, 1.4)
    return anello(y, 1)
def mormorio(c, s, persone):
    """Voci di spalle, senza parole."""
    y = np.zeros(n(s) + HZ)
    for p in range(persone):
        f0 = c.u(95, 215); t0 = c.u(0, 3)
        while t0 < s:
            for _ in range(int(c.u(3, 10))):
                d = c.u(.09, .2); f = f0 * c.u(.88, 1.18) * np.linspace(1, .95, n(d)); q = formanti(ancia(f, .3), [(c.u(300, 700), 140, 1), (c.u(850, 1700), 220, .4)]) * np.hanning(n(d)); k = n(t0 + .001); q = q[:max(0, len(y) - k)]; y[k:k + len(q)] += q; t0 += d * .92
            t0 += c.u(.6, 4)
    y = basso(y[:n(s)], 1400); return y / (np.std(y) + 1e-9)
@suono('voci/brusio', 2, -36, True, 100)
def _(c): return anello(mormorio(c, 10.6, 3), .5)


# ------------------------------------------------ chiesa
@suono('chiesa/acqua_benedetta', 3, -31, bassi=250)
def _(c): return bolle(c, .6, 22, 600, 2200) * linea(.6, [(0, 1), (.6, .2)])
@suono('chiesa/candela', 3, -30, bassi=200)
def _(c): return somma((soffio(c, .12, 2000, 8000, [(0, 0), (.02, 1), (.12, 0)]), 0, .4), (soffio(c, .7, 300, 2600, [(0, 0), (.05, 1), (.2, .3), (.7, 0)]), .1, .8), (grani(c, .5, 10, 1500, 6000), .15, .4))
@suono('chiesa/offerta', 3, -26, bassi=150)
def _(c): return somma((grani(c, .06, 6, 2500, 7000), 0, .3), (moneta_(c, c.u(3400, 4600)), .1, .6), (corpo(c, .3, c.var(330, .04), 'scatola', 'legno_cavo', 1), .27, .9), (moneta_(c, c.u(3000, 3900)), .28, .5), (corpo(c, .2, 340, 'scatola', 'legno_cavo', 1), .4, .3))
@suono('chiesa/confessionale', 2, -28)
def _(c): return somma((corpo(c, .25, 150, 'scatola', 'legno_cavo', 5), 0, .9), (cigolio(c, .35, 240, 200, 20), .15, .3), (stoffa(c, .3), .1, .4))
@suono('chiesa/banchi', 5, -34)
def _(c): return somma((cigolio(c, c.u(.3, .7), c.u(190, 330), c.u(170, 300), c.u(14, 26)), 0, .7), (corpo(c, .2, c.u(130, 220), 'scatola', 'legno_cavo', 4), c.u(.3, .7), .5), (stoffa(c, .3), .1, .3))
@suono('chiesa/risposta_fedeli', 3, -28, bassi=90)
def _(c):  # «Ve-ni-te a-do-re-mus»: mormorato, voci diverse mai a tempo
    sil = [(.0, .26, 420, 1900), (.27, .2, 320, 2200), (.48, .42, 430, 1850), (1.0, .17, 720, 1250), (1.18, .3, 480, 900), (1.5, .3, 430, 1850), (1.82, .55, 330, 820)]; y = np.zeros(n(2.9))
    quanti = (9, 3, 1)[c.i]  # 1 panche piene, 2 pochi, 3 una voce sola
    for p in range(quanti):
        f0 = c.u(98, 150) if p % 3 != 1 and quanti > 1 else c.u(185, 240); rit = c.u(0, .13 if quanti > 1 else .01)
        for t0, d, F1, F2 in sil:
            f = f0 * linea(d, [(0, 1.01), (d, .97)]) * (1.06 if t0 in (.48, 1.5) else 1); q = formanti(ancia(f, .3, .006, 5), [(F1, 120, 1), (F2, 170, .45), (2700, 300, .12)]) * linea(d, [(0, 0), (.04, 1), (d * .7, .8), (d, 0)]); k = n(t0 + rit + .001); y[k:k + len(q)] += q * c.u(.6, 1)
    return y
@suono('chiesa/catino', 2, -30, bassi=200)
def _(c): return (bolle(c, 1.1, 70, 420, 1900) + .06 * banda(c.bianco(1.1), 900, 4500)) * linea(1.1, [(0, 0), (.1, 1), (.5, .5), (.7, .9), (1.1, 0)])


# ------------------------------------------------ altoparlante, eventi, finali
@suono('voci/altoparlante', 3, -26, bassi=300)
def _(c):  # tromba sul tetto dell'auto: gracchio, voce senza parole, gracchio
    s = 4.6; y = np.zeros(n(s)); t0 = .45
    while t0 < 4.0:
        d = c.u(.1, .2); f = c.u(118, 150) * np.linspace(1.03, .94, n(d)); q = formanti(ancia(f, .22), [(c.u(380, 760), 150, 1), (c.u(1000, 2000), 220, .7), (2700, 350, .4)]) * np.hanning(n(d)); k = n(t0); q = q[:len(y) - k]; y[k:k + len(q)] += q; t0 += d * .95 + (c.u(.15, .4) if c.u(0, 1) > .82 else 0)
    y = satura(banda(y / np.std(y) * .5 + .03 * c.bianco(s), 480, 3000, 3), 2.4); g = soffio(c, .18, 700, 3000, [(0, 0), (.01, 1), (.18, 0)])
    return somma((y * linea(s, [(0, .15), (.4, .15), (.5, 1), (4.2, 1), (s, .1)]), 0, 1), (g, .05, .8), (g, 4.3, .8))
@suono('eventi/preso_ronzio', 3, -27, bassi=30)
def _(c):  # la luce nel cielo: il ronzio di rete si mette sul tritono del Re e si spegne di colpo, senza coda
    s = 8.0; t = tempo(s); f = 51.91 * linea(s, [(0, .94), (3, 1), (s, 1.0)]); fa = 2 * np.pi * np.cumsum(f) / HZ
    y = sum(a * np.sin(fa * k + k) * (1 + .3 * np.sin(2 * np.pi * (.7 + .13 * k) * t)) for k, a in ((1, .8), (2, 1), (3, .4), (4, .5), (6, .28), (8, .16), (12, .08)))
    y += .4 * np.sin(2 * np.pi * 146.83 * t) * linea(s, [(0, 0), (2, 1), (5, .5), (s, 0)]) + .05 * banda(c.bianco(s), 1800, 4200, 1) * linea(s, [(0, 0), (6, 1), (s, 1)])
    return y * linea(s, [(0, 0), (3, .45), (7.4, 1), (7.93, 1), (7.96, 0), (s, 0)])
@suono('eventi/risveglio_appello', 2, -31, bassi=60)
def _(c): return somma((corda(c, 2.8, 146.83, .9983, .25), 0, 1), (corda(c, 2.4, 174.61, .998, .2), .5, .7), (basso(campana(c, 293.66, 3, [(0, 1)], 5), 700), .1, .12))
@suono('scene/macello_cella', 1, -33, True, 30)
def _(c):
    s = 21; y = fondo(c, s, 500, ((rete(s, 51.91, ((1, 1), (2, 1), (3, .4), (4, .5), (6, .3), (10, .12), (16, .06))), 0, .7), (banda(c.bianco(s), 900, 2600, 1), 0, .1)))
    for t0 in c.poisson(s - 3, .3): q = stanza(bolle(c, .12, 14, 900, 1900), 1.4, c, .8); i = n(t0 + .01); q = q[:len(y) - i]; y[i:i + len(q)] += q * c.u(.6, 1.6)
    return anello(y, 1)
@suono('scene/macello_gancio', 4, -28, bassi=150)
def _(c): return somma((cigolio(c, .7, c.u(620, 800), c.u(520, 700), 11), 0, .5), (campanella(c, c.u(700, 1100), 1.3, ((0, 1), (.21, .5), (.37, .25)), .8), .35, .4))
@suono('scene/macello_colpo', 1, -22, bassi=30)
def _(c): return somma((tonfo(c, .5, 62, .7, .11), 0, 1), (corpo(c, .5, 150, 'piastra', 'latta', 3), 0, .6), (scatto(c, 700, .1), .02, .4))
@suono('scene/passi_neve_giulia', 6, -31, bassi=200)
def _(c): y = SUONI['passi/neve'][0](c); return alto(signal.resample_poly(y, 4, 5), 260)
@suono('scene/bacio', 2, -34, bassi=300)
def _(c): return somma((soffio(c, .06, 900, 4200, [(0, 0), (.03, 1), (.06, 0)]), 0, .5), (bolle(c, .05, 30, 900, 1700), .05, .5), (stoffa(c, .25), .1, .3))
@suono('prologo/culla', 4, -31)
def _(c): return somma((cigolio(c, .42, c.u(210, 260), c.u(180, 230), 13), 0, .6), (corpo(c, .2, 120, 'scatola', 'legno_cavo', 7), .38, .7))
@suono('prologo/surgelati', 2, -27)
def _(c): return somma((soffio(c, .3, 300, 3000, [(0, 0), (.1, 1), (.3, 0)]), 0, .4), (corpo(c, .25, 180, 'scatola', 'plastica', 4), .3, .9), (grani(c, .4, 70, 1800, 9000), .35, .6), (rete(1.0, 51.91) * linea(1.0, [(0, 0), (.4, 1), (1, 0)]), .1, .12))


@suono('persone/tosse', 4, -25, bassi=130)
def _(c):  # un colpo di tosse di donna, trattenuto: scoppio di gola, coda di fiato
    d = c.u(.3, .36); t = np.arange(n(d)) / (n(1.0))
    f0 = c.u(230, 270) * np.exp(-t * 2.2)
    gola = np.sign(np.sin(2 * np.pi * np.cumsum(f0) / n(1.0))) * .3 * np.exp(-t * 16)
    q = c.bianco(d) * np.exp(-t * 11) + gola[:n(d)]
    q = formanti(q, [(720, 260, 1), (1350, 420, .8), (2800, 900, .45)])
    return q * np.minimum(1, t * 220)


@suono('persone/affanno', 3, -27, bassi=180)
def _(c):  # il fiato di chi corre: dentro stretto e chiaro, fuori largo e scuro, mai regolare
    y = np.zeros(n(4.2)); t0 = .01
    while t0 < 3.4:
        a, b = c.u(.2, .27), c.u(.27, .36)
        for d, F, g in ((a, (900, 1900, 3600), .6), (b, (620, 1350, 2700), 1)):
            q = c.bianco(d); q = formanti(q, [(F[0], 350, 1), (F[1], 600, .7), (F[2], 1200, .35)]) * np.sin(np.pi * np.linspace(0, 1, n(d)) ** .7) ** 1.3 * g * c.u(.8, 1.1)
            k = n(t0); q = q[:len(y) - k]; y[k:k + len(q)] += q; t0 += d + c.u(.01, .05)
    return y * linea(4.2, [(0, 1), (2.4, .8), (4.2, .25)])
