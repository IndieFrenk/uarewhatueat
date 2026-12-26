"""Muratura per i luoghi: facciate con aperture vere (archi, rosoni, strombature), cornici, falde in coppi, solidi di rotazione.

Si lavora per superfici (solo le facce che si vedono): niente blocchi che si compenetrano. Un "telaio" F(u, v, d) porta il punto della
facciata (u lungo il muro, v in alto, d in fuori) nello spazio del modello.
"""
import math
import random

INF = 1e9


def _sub(a, b): return (a[0] - b[0], a[1] - b[1], a[2] - b[2])


def _cross(a, b): return (a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0])


def _dot(a, b): return a[0] * b[0] + a[1] * b[1] + a[2] * b[2]


def poli(m, mat, tinta, pts, n, e=0):
    """Poligono piano convesso con la normale verso n."""
    pts = [p for i, p in enumerate(pts) if math.dist(p, pts[i - 1]) > 1e-4]
    if len(pts) < 3:
        return
    t = []
    for i in range(1, len(pts) - 1):
        nn = _cross(_sub(pts[i], pts[0]), _sub(pts[i + 1], pts[0]))
        if _dot(nn, nn) < 1e-14:
            continue
        t.append((0, i, i + 1) if _dot(nn, n) > 0 else (0, i + 1, i))
    if t:
        m.add(mat, tinta, pts, t, e=e)


def telaio(origine, u, n):
    """F(u, v, d): origine + u*asse_u + v*Y + d*normale."""
    def F(a, v, d=0.0):
        return (origine[0] + a * u[0] + d * n[0], origine[1] + v, origine[2] + a * u[2] + d * n[2])
    F.n, F.u = n, u
    return F


# --------------------------------------------------------------------------- aperture
class Arco:
    """Apertura ad arco (o rettangolare se piatto): centro uc, davanzale v0 (None = fino a terra), imposta vi, semiluce r, freccia h (None = tutto sesto)."""

    def __init__(self, uc, v0, vi, r, h=None, n=10):
        self.uc, self.v0, self.vi, self.r, self.h, self.n = uc, v0, vi, r, r if h is None else h, n

    def limiti(self, g=0.0):
        return self.uc - self.r - g, self.uc + self.r + g

    def sotto(self, u, g=0.0):
        return -INF if self.v0 is None else self.v0 - g

    def sopra(self, u, g=0.0):
        r, h = self.r + g, self.h + (g if self.h > 0 else g)
        t = max(0.0, 1 - ((u - self.uc) / r) ** 2)
        return self.vi + h * math.sqrt(t)

    def tagli(self):
        return [self.uc - self.r * math.cos(math.pi * i / self.n) for i in range(self.n + 1)]

    def profilo(self, g=0.0):
        """Contorno (u, v): base sinistra, base destra, poi l'arco da destra a sinistra."""
        r, h = self.r + g, self.h + g
        v0 = -0.0 if self.v0 is None else self.v0 - g
        return [(self.uc - r, v0), (self.uc + r, v0)] + [(self.uc + r * math.cos(math.pi * i / self.n), self.vi + h * math.sin(math.pi * i / self.n))
                                                         for i in range(self.n + 1)]


class Tondo:
    def __init__(self, uc, vc, r, n=24):
        self.uc, self.vc, self.r, self.n = uc, vc, r, n

    def limiti(self, g=0.0):
        return self.uc - self.r - g, self.uc + self.r + g

    def sotto(self, u, g=0.0):
        r = self.r + g
        return self.vc - math.sqrt(max(0.0, r * r - (u - self.uc) ** 2))

    def sopra(self, u, g=0.0):
        return 2 * self.vc - self.sotto(u, g)

    def tagli(self):
        return [self.uc - self.r * math.cos(math.pi * i / (self.n // 2)) for i in range(self.n // 2 + 1)]

    def profilo(self, g=0.0):
        r = self.r + g
        return [(self.uc + r * math.cos(2 * math.pi * i / self.n), self.vc + r * math.sin(2 * math.pi * i / self.n)) for i in range(self.n)]


def faccia(m, mat, tinta, F, u0, u1, basso, alto, aperture=(), d=0.0, spess=None, extra=()):
    """Superficie di muro tra le curve basso(u) e alto(u), bucata dalle aperture. spess: aggiunge la faccia posteriore e il coperchio."""
    basso_f = basso if callable(basso) else (lambda u: basso)
    alto_f = alto if callable(alto) else (lambda u: alto)
    us = {u0, u1, *[x for x in extra if u0 < x < u1]}
    for a in aperture:
        us |= {x for x in a.tagli() if u0 < x < u1}
    us = sorted(us)
    for a, b in zip(us, us[1:]):
        if b - a < 1e-4:
            continue
        um = (a + b) / 2
        buchi = sorted((o for o in aperture if o.limiti()[0] < um < o.limiti()[1]), key=lambda o: o.sotto(um))
        giu = (basso_f(a), basso_f(b))
        pezzi = []
        for o in buchi:
            la, lb = o.limiti()
            ca, cb = min(max(a, la), lb), min(max(b, la), lb)
            su = (min(o.sotto(ca), alto_f(a)), min(o.sotto(cb), alto_f(b)))
            pezzi.append((giu, su))
            giu = (max(o.sopra(ca), basso_f(a)), max(o.sopra(cb), basso_f(b)))
        pezzi.append((giu, (alto_f(a), alto_f(b))))
        for (ga, gb), (sa, sb) in pezzi:
            sa, sb = max(sa, ga), max(sb, gb)
            if sa - ga < 1e-4 and sb - gb < 1e-4:
                continue
            q = [(a, ga), (b, gb), (b, sb), (a, sa)]
            poli(m, mat, tinta, [F(u, v, d) for u, v in q], F.n)
            if spess:
                poli(m, mat, tinta, [F(u, v, d - spess) for u, v in q], (-F.n[0], 0, -F.n[2]))
        if spess:       # coperchio
            poli(m, mat, tinta, [F(a, alto_f(a), d), F(b, alto_f(b), d), F(b, alto_f(b), d - spess), F(a, alto_f(a), d - spess)], (0, 1, 0))


def strombo(m, mat, tinta, F, o, prof, rientro, d=0.0, base=True):
    """Spalle dell'apertura: dal filo del muro (d) al filo interno (d - prof), stringendosi di 'rientro'. Restituisce il profilo interno."""
    fuori, dentro = o.profilo(0), o.profilo(-rientro)
    cu = sum(p[0] for p in fuori) / len(fuori)
    cv = sum(p[1] for p in fuori) / len(fuori)
    c = F(cu, cv, d - prof / 2)
    n = len(fuori)
    for i in range(n):
        j = (i + 1) % n
        if not base and i == 0:
            continue
        q = [F(*fuori[i], d), F(*fuori[j], d), F(*dentro[j], d - prof), F(*dentro[i], d - prof)]
        mid = tuple(sum(p[k] for p in q) / 4 for k in range(3))
        poli(m, mat, tinta, q, _sub(c, mid))
    return dentro


def lastra_ap(m, mat, tinta, F, profilo, d, e=0):
    """Riempie un profilo convesso (vetro, anta) a profondita' d."""
    pts = []
    for p in profilo:
        if not pts or math.dist(p, pts[-1]) > 1e-4:
            pts.append(p)
    poli(m, mat, tinta, [F(u, v, d) for u, v in pts], F.n, e)


def ghiera(m, mat, tinta, F, o, largo, sporge, d=0.0, base=True, conci=None, tinta2=None):
    """Cornice attorno all'apertura, larga 'largo' e sporgente 'sporge': fronte, fianco esterno e fianco interno."""
    a, b = o.profilo(0), o.profilo(largo)
    n = len(a)
    cu = sum(p[0] for p in a) / n
    cv = sum(p[1] for p in a) / n
    for i in range(n):
        j = (i + 1) % n
        if (not base and i == 0) or math.dist(a[i], a[j]) < 1e-4:
            continue
        t = tinta2 if (tinta2 and i % 2) else tinta
        poli(m, mat, t, [F(*a[i], d + sporge), F(*a[j], d + sporge), F(*b[j], d + sporge), F(*b[i], d + sporge)], F.n)
        for ring, verso in ((b, 1), (a, -1)):
            q = [F(*ring[i], d), F(*ring[j], d), F(*ring[j], d + sporge), F(*ring[i], d + sporge)]
            um, vm = (ring[i][0] + ring[j][0]) / 2 - cu, (ring[i][1] + ring[j][1]) / 2 - cv
            poli(m, mat, t, q, (F.u[0] * um * verso, vm * verso, F.u[2] * um * verso))


def scatola(m, mat, tinta, F, u0, u1, v0, v1, d0, d1):
    """Parallelepipedo nel telaio (senza la faccia contro il muro se d0 <= 0)."""
    u, n = F.u, F.n
    meno = lambda a: (-a[0], -a[1], -a[2])
    facce = [([(u0, v0, d1), (u1, v0, d1), (u1, v1, d1), (u0, v1, d1)], n),
             ([(u0, v1, d0), (u1, v1, d0), (u1, v1, d1), (u0, v1, d1)], (0, 1, 0)),
             ([(u0, v0, d0), (u1, v0, d0), (u1, v0, d1), (u0, v0, d1)], (0, -1, 0)),
             ([(u0, v0, d0), (u0, v1, d0), (u0, v1, d1), (u0, v0, d1)], meno(u)),
             ([(u1, v0, d0), (u1, v1, d0), (u1, v1, d1), (u1, v0, d1)], u)]
    if d0 > 0.001:
        facce.append(([(u0, v0, d0), (u1, v0, d0), (u1, v1, d0), (u0, v1, d0)], meno(n)))
    for q, nn in facce:
        poli(m, mat, tinta, [F(*p) for p in q], nn)


def fascia(m, mat, tinta, F, u0, u1, v0, v1, sporge, salta=(), d=0.0):
    """Fascia orizzontale sporgente, interrotta sugli intervalli (ua, ub) di 'salta'."""
    iv = [(u0, u1)]
    for a, b in salta:
        iv = [q for x, y in iv for q in ((x, min(y, a)), (max(x, b), y)) if q[1] - q[0] > 0.04]
    for a, b in iv:
        scatola(m, mat, tinta, F, a, b, v0, v1, d, d + sporge)


def colatura(m, F, u, v, lungo, largo, tinta, rng, d=0.008):
    """Striscia di sporco che scende da (u, v): 6 tratti che si restringono e sbandano."""
    pu, pw = u, largo
    for i in range(6):
        nu, nw = pu + rng.uniform(-0.025, 0.025), largo * (1 - (i + 1) / 6.5) * rng.uniform(0.7, 1.15)
        va, vb = v - lungo * i / 6, v - lungo * (i + 1) / 6
        poli(m, 'intonaco', tinta, [F(pu - pw / 2, va, d), F(pu + pw / 2, va, d), F(nu + nw / 2, vb, d), F(nu - nw / 2, vb, d)], F.n)
        pu, pw = nu, nw


def crepa(m, F, punti, largo, tinta, d=0.009):
    for (ua, va), (ub, vb) in zip(punti, punti[1:]):
        du, dv = ub - ua, vb - va
        ln = math.hypot(du, dv) or 1
        ou, ov = -dv / ln * largo / 2, du / ln * largo / 2
        poli(m, 'liscio', tinta, [F(ua + ou, va + ov, d), F(ub + ou, vb + ov, d), F(ub - ou, vb - ov, d), F(ua - ou, va - ov, d)], F.n)


# --------------------------------------------------------------------------- tetti
def falda_coppi(m, g0, g1, c0, c1, tinta, sotto='#5a4332', passo=0.26, tratto=0.55, seme=3, spess=0.12, fascia_t='#4a3a30'):
    """Falda tra la linea di gronda (g0 -> g1) e quella di colmo (c0 -> c1): tavolato sotto, fascia di gronda e file di coppi a rilievo."""
    rng = random.Random(seme)
    mix = lambda a, b, t: tuple(a[i] + (b[i] - a[i]) * t for i in range(3))
    giu = lambda p: (p[0], p[1] - spess, p[2])
    su_n = _cross(_sub(g1, g0), _sub(c0, g0))
    ln = math.sqrt(_dot(su_n, su_n))
    nn = tuple(x / ln * (1 if su_n[1] > 0 else -1) for x in su_n)
    poli(m, 'tegole', tinta[-1], [g0, g1, c1, c0], nn)
    poli(m, 'legno', sotto, [giu(g0), giu(g1), giu(c1), giu(c0)], (-nn[0], -nn[1], -nn[2]))
    mezzo = mix(mix(g0, g1, .5), mix(c0, c1, .5), .5)
    for a, b in ((g0, g1), (g0, c0), (g1, c1), (c0, c1)):
        q = [a, b, giu(b), giu(a)]
        m_ = mix(a, b, .5)
        poli(m, 'legno', fascia_t, q, (m_[0] - mezzo[0], 0, m_[2] - mezzo[2]))
    L = math.dist(g0, g1)
    e = tuple((g1[i] - g0[i]) / L for i in range(3))
    n = max(2, int(L / passo))
    for k in range(n):
        t = (k + 0.5) / n
        a, b = mix(g0, g1, t), mix(c0, c1, t)
        S = math.dist(a, b)
        ns = max(1, int(round(S / tratto)))
        for s in range(ns):
            col = rng.choice(tinta)
            p0, p1 = mix(a, b, s / ns), mix(a, b, (s + 1) / ns)
            r0, r1 = L / n * 0.42, L / n * 0.32
            # mezzo coppo: tre facce, la bocca bassa piu' alta (si accavalla su quello sotto)
            prof = lambda p, r, alza: [tuple(p[i] + e[i] * r * c + nn[i] * (r * s_ * 0.8 + alza) for i in range(3))
                                       for c, s_ in ((-1, 0), (-0.55, 0.85), (0.55, 0.85), (1, 0))]
            A, B = prof(p0, r0, 0.03), prof(p1, r1, 0.008)
            for i in range(3):
                c = mix(A[i], B[i + 1], .5)
                asse = mix(p0, p1, .5)
                poli(m, 'tegole', col, [A[i], A[i + 1], B[i + 1], B[i]], _sub(c, asse))
            if s == 0:
                poli(m, 'tegole', col, A, tuple(p0[i] - p1[i] for i in range(3)))


def giro(m, mat, tinta, cx, cz, profilo, n=10, e=0):
    """Solido di rotazione attorno all'asse verticale in (cx, cz): profilo [(y, r)] dal basso, le normali guardano fuori."""
    for (y0, r0), (y1, r1) in zip(profilo, profilo[1:]):
        for i in range(n):
            a, b = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n
            q = [(cx + r0 * math.cos(a), y0, cz + r0 * math.sin(a)), (cx + r0 * math.cos(b), y0, cz + r0 * math.sin(b)),
                 (cx + r1 * math.cos(b), y1, cz + r1 * math.sin(b)), (cx + r1 * math.cos(a), y1, cz + r1 * math.sin(a))]
            c = (a + b) / 2
            dy, dr = y1 - y0, r1 - r0
            if abs(dy) < 1e-6:      # anello piatto: guarda in su se si stringe salendo, in giu' se si allarga
                nn = (0, 1 if dr < 0 else -1, 0)
            else:
                s = 1 if dy > 0 else -1
                nn = (math.cos(c) * dy * s, -dr * s, math.sin(c) * dy * s)
            poli(m, mat, tinta, q, nn, e)


def scritta_piatta(m, testo, cx, y0, z, h, tinta):
    """Lettere dipinte piatte sul piano z, leggibili da +z."""
    from edifici_v5 import piatta
    px = h / 7
    piatta(m, testo, cx - (len(testo) * 6 * px - px) / 2, y0, z, px, tinta)


MATTONI, MALTA = ('#a46a50', '#b0745a', '#945a44'), '#cfc4a8'


def concio(m, F, q, d, sporge, tinta):
    """Un mattone: il quadrilatero q (u, v) estruso da d a d + sporge."""
    cu, cv = sum(p[0] for p in q) / 4, sum(p[1] for p in q) / 4
    poli(m, 'cemento', tinta, [F(u, v, d + sporge) for u, v in q], F.n)
    for a, b in zip(q, q[1:] + q[:1]):
        du, dv = (a[0] + b[0]) / 2 - cu, (a[1] + b[1]) / 2 - cv
        poli(m, 'cemento', tinta, [F(*a, d), F(*b, d), F(*b, d + sporge), F(*a, d + sporge)], (F.u[0] * du, dv, F.u[2] * du))


def arco_mattoni(m, F, o, largo, sporge, d=0.0, piedritti=None):
    """Arco di mattoni a raggiera sopra l'apertura o (Arco), largo 'largo', coi giunti di malta.
    piedritti = quota da cui salgono anche gli stipiti, a corsi sfalsati (None = solo la curva)."""
    r, h = o.r, o.h
    pt = lambda g, k: (o.uc + (r + k) * math.cos(g), o.vi + (h + k) * math.sin(g))
    ghiera(m, 'intonaco', MALTA, F, Arco(o.uc, o.vi, o.vi, r, h, n=24), largo, sporge * 0.6, d, base=False)
    n = max(7, round(math.pi * ((r + h + largo) / 2) / 0.085))
    giunto = 0.006 / (r + largo / 2)
    for i in range(n):
        g0, g1 = math.pi * i / n + giunto, math.pi * (i + 1) / n - giunto
        concio(m, F, [pt(g0, 0.003), pt(g1, 0.003), pt(g1, largo - 0.003), pt(g0, largo - 0.003)], d, sporge, MATTONI[(i * 5) % 3])
    if piedritti is None:
        return
    corsi = max(1, round((o.vi - piedritti) / 0.087))
    alto = (o.vi - piedritti) / corsi
    rett = lambda u0, v0, u1, v1: [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
    for lato in (-1, 1):
        a, b = sorted((o.uc + lato * r, o.uc + lato * (r + largo)))
        concio(m, F, rett(a, piedritti, b, o.vi), d, sporge * 0.6, MALTA)
        for k in range(corsi):
            v = piedritti + k * alto
            for n_, (u0, u1) in enumerate([(a, b)] if k % 2 else [(a, (a + b) / 2), ((a + b) / 2, b)]):
                concio(m, F, rett(u0 + 0.004, v + 0.006, u1 - 0.004, v + alto - 0.006), d, sporge, MATTONI[(k * 2 + n_) % 3])
