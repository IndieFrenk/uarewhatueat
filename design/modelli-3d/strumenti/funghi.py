"""Modelli del fine settimana (funghi d'inverno, cestino, ricovero), nello stile di natale.py.
Uso: python funghi.py  -> Assets/Resources/Models/v5/natale/"""
import math
import random

import natale as n
from interni_v5 import B, Cil, Sf, Tu


def cappelli(m, gambo, cappello, sotto, semi):
    """Un cespo da ceppo: gambi storti che partono insieme, cappelli di misure diverse."""
    r = random.Random(semi)
    for i in range(7):
        a, d = i * 2.4, .02 + .012 * i
        x, z, h = math.cos(a) * d, math.sin(a) * d, r.uniform(.05, .11)
        rc = r.uniform(.022, .042)
        Tu(m, 'liscio', gambo, (x * .2, 0, z * .2), (x, h, z), .007, 6, .006)
        Cil(m, 'liscio', sotto, x, z, h - .006, h, rc * .92, 10)
        Sf(m, 'liscio', cappello, x, h + .003, z, rc, rc * .42, rc, 10, 5)


def costruisci():
    # buono: cappello arancio miele, gambo scuro e vellutato
    cappelli(n.modello('natale', 'fungo_buono'), '#3b2414', '#d98a1f', '#efd9a6', 3)
    # cattivo: giallo zolfo, lamelle verdognole, gambo giallo
    cappelli(n.modello('natale', 'fungo_cattivo'), '#c9b94a', '#e3d03c', '#7d8a4a', 5)

    m = n.modello('natale', 'ceppo')
    Cil(m, 'legno', '#4a3524', 0, 0, 0, .28, .24, 11, .19)
    Cil(m, 'legno', '#a98a5e', 0, 0, .28, .29, .185, 11)
    for i in range(5):
        a = i * 1.27
        Tu(m, 'legno', '#3d2b1d', (math.cos(a) * .15, .09, math.sin(a) * .15), (math.cos(a) * .42, 0, math.sin(a) * .42), .06, 6, .02)
    Sf(m, 'liscio', '#e8ecf0', -.05, .29, .03, .11, .025, .09, 9, 4)

    m = n.modello('natale', 'cestino_funghi')
    for i in range(6):
        y, r = .02 + i * .028, .14 + i * .008
        Cil(m, 'legno', '#9c6b34' if i % 2 else '#7f5427', 0, 0, y, y + .028, r, 16, r + .008)
    for i in range(10):
        a0, a1 = math.pi * i / 10, math.pi * (i + 1) / 10
        Tu(m, 'legno', '#6f4820', (math.cos(a0) * .19, .18 + math.sin(a0) * .17, 0),
           (math.cos(a1) * .19, .18 + math.sin(a1) * .17, 0), .012, 6)

    # casotto basso di pietre a secco: porta chiusa da assi, uno spiraglio di lato (fronte verso +Z)
    m = n.modello('natale', 'ricovero')
    r = random.Random(11)

    def muro(x0, x1, z, lungo_x=True):
        for riga in range(7):
            p = x0
            while p < x1 - .05:
                l = min(r.uniform(.25, .55), x1 - p)
                y, s = riga * .24, r.uniform(-.03, .03)
                t = r.choice(['#77736a', '#8a857a', '#65625b'])
                if lungo_x:
                    B(m, 'liscio', t, p + .01, y, z - .16 + s, p + l - .01, y + .23, z + .16 + s)
                else:
                    B(m, 'liscio', t, z - .16 + s, y, p + .01, z + .16 + s, y + .23, p + l - .01)
                p += l

    muro(-2, 2, -1.4)
    muro(-2, -.55, 1.4)
    muro(.55, 1.3, 1.4)
    muro(1.36, 2, 1.4)  # tra 1.30 e 1.36 lo spiraglio
    muro(-1.4, 1.4, -2, False)
    muro(-1.4, 1.4, 2, False)
    for i in range(5):
        x = -.55 + i * .22
        B(m, 'legno', '#4b3a2a', x, 0, 1.36, x + .205, 1.66, 1.42)
    for i in range(12):  # tetto di lastre e neve
        x = -2.25 + i * .375
        B(m, 'legno', '#3e2f22', x, 1.68, -1.65, x + .36, 1.78 + .02 * (i % 3), 1.68)
    for i in range(8):
        Sf(m, 'liscio', '#e8ecf0', r.uniform(-1.8, 1.8), 1.8, r.uniform(-1.2, 1.2), r.uniform(.35, .7), .09, r.uniform(.3, .6), 9, 4)


if __name__ == '__main__':
    costruisci()
    cartelle = {}
    for nome, (sotto, m, quads, pivot) in n.MODELLI.items():
        da, a = n.RADICE / 'obj_v5' / sotto, n.UNITY / sotto
        da.mkdir(parents=True, exist_ok=True)
        cartelle[da] = a
        n.iv.scrivi(nome, da)
        n.copia(da, a, nome)
    for a in cartelle.values():
        n.meta_cartella(a)
    n.texture(cartelle.items())
