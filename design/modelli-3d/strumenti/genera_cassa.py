# Banco: cassetto, banconote, monete in lire e prezzatrice, in stile v5.
# Coordinate Unity (metri); il file .obj ha x cambiata di segno, come vuole l'importatore.
# Uso: python design/modelli-3d/strumenti/genera_cassa.py
import math, os, re, uuid

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", "..", ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "Models", "v5", "cassa")
V5 = os.path.join(ROOT, "Assets", "Resources", "Models", "v5")

faces = []  # (materiale, [punti]) con normale verso l'esterno


def loft(mat, rings):
    """Solido convesso tra anelli di punti con lo stesso numero di vertici, con i due tappi."""
    pts = [p for r in rings for p in r]
    c = [sum(p[i] for p in pts) / len(pts) for i in range(3)]
    n = len(rings[0])
    polys = [list(rings[0]), list(rings[-1])]
    for a, b in zip(rings, rings[1:]):
        polys += [[a[i], a[(i + 1) % n], b[(i + 1) % n], b[i]] for i in range(n)]
    for f in polys:
        nx = [0, 0, 0]  # Newell
        for i, p in enumerate(f):
            q = f[(i + 1) % len(f)]
            for k in range(3):
                u, v = (k + 1) % 3, (k + 2) % 3
                nx[k] += (p[u] - q[u]) * (p[v] + q[v])
        m = [sum(p[i] for p in f) / len(f) for i in range(3)]
        if sum(nx[i] * (m[i] - c[i]) for i in range(3)) < 0:
            f = f[::-1]
        faces.append((mat, f))


def place(axis, c, u, v, w):
    p = [0, 0, 0]
    p[axis], p[(axis + 1) % 3], p[(axis + 2) % 3] = c[axis] + w, c[(axis + 1) % 3] + u, c[(axis + 2) % 3] + v
    return tuple(p)


def box(mat, c, size, bev=.002, axis=1):
    """Scatola con spigoli smussati."""
    su, sv, sw = size[(axis + 1) % 3], size[(axis + 2) % 3], size[axis]
    bev = min(bev, su * .45, sv * .45, sw * .45)

    def ring(w, inset):
        a, b, k = su / 2 - inset, sv / 2 - inset, bev
        quad = [(a, b - k), (a - k, b), (-a + k, b), (-a, b - k), (-a, -b + k), (-a + k, -b), (a - k, -b), (a, -b + k)]
        return [place(axis, c, u, v, w) for u, v in quad]

    loft(mat, [ring(-sw / 2, bev), ring(-sw / 2 + bev, 0), ring(sw / 2 - bev, 0), ring(sw / 2, bev)])


def disc(mat, c, r, h, axis=1, n=24, reed=0.0, bev=.0004, ry=None):
    def ring(w, k):
        out = []
        for i in range(n):
            a = 2 * math.pi * i / n
            rr = k - (reed if i % 2 else 0)
            out.append(place(axis, c, rr * math.cos(a), rr * (ry or r) / r * math.sin(a), w))
        return out

    loft(mat, [ring(-h / 2, r - bev), ring(-h / 2 + bev, r), ring(h / 2 - bev, r), ring(h / 2, r - bev)])


def meta(path, template):
    if os.path.exists(path + ".meta"):
        return
    text = open(template, encoding="utf-8", newline="").read()
    text = re.sub(r"guid: \w+", "guid: " + uuid.uuid4().hex, text)
    open(path + ".meta", "w", encoding="utf-8", newline="").write(text)


def save(name, colors):
    obj = ["mtllib %s.mtl" % name, "o %s" % name]
    count, last = 0, None
    for mat, f in sorted(faces, key=lambda x: x[0]):
        if mat != last:
            obj.append("usemtl %s_%s" % (mat, colors[mat]))
            last = mat
        for x, y, z in f:
            obj.append("v %.5f %.5f %.5f" % (-x, y, z))
        obj.append("f " + " ".join(str(count + i) for i in range(len(f), 0, -1)))
        count += len(f)
    mtl = []
    for mat, hexa in colors.items():
        r, g, b = (int(hexa[i:i + 2], 16) / 255 for i in (0, 2, 4))
        mtl += ["newmtl %s_%s" % (mat, hexa), "Kd %.3f %.3f %.3f" % (r, g, b)]
    for ext, lines in (("obj", obj), ("mtl", mtl)):
        path = os.path.join(OUT, name + "." + ext)
        open(path, "w", encoding="utf-8", newline="\n").write("\n".join(lines) + "\n")
        meta(path, os.path.join(V5, "prodotti", "birra." + ext + ".meta"))
    faces.clear()


os.makedirs(OUT, exist_ok=True)
meta(OUT, os.path.join(V5, "prodotti.meta"))

# --- cassetto: fronte verso -x (il bottegaio), banconote dietro, monete davanti ---
box("legno", (0, -.008, 0), (.33, .014, .49))
for z in (-.242, .242):
    box("legno", (0, .018, z), (.33, .042, .012))
box("legno", (.162, .018, 0), (.012, .042, .49))
box("frontale", (-.17, .016, 0), (.016, .082, .51), .006)
box("frontale", (-.180, .016, 0), (.006, .052, .46), .002)  # pannello in rilievo
for z in (-.06, .06):
    box("ottone", (-.192, .022, z), (.024, .012, .012), .004)
disc("ottone", (-.204, .022, 0), .007, .14, axis=2, n=12)
disc("ottone", (-.185, .042, .0), .008, .004, axis=0, n=16)  # serratura
box("metallo", (-.045, .010, 0), (.006, .026, .472))
for i in range(1, 6):  # sei scomparti per le banconote
    box("metallo", (.057, .010, .235 - .47 * i / 6), (.198, .026, .004), .001)
for i in range(6):     # molletta ferma-banconote
    z = .235 - .47 * (i + .5) / 6
    disc("ottone", (.135, .019, z), .0022, .056, axis=2, n=8)
    box("metallo", (.150, .010, z), (.006, .022, .014), .001)
for j in range(1, 4):  # quattro vaschette per le monete
    box("metallo", (-.101, .008, .235 - .47 * j / 4), (.108, .022, .004), .001)
for j in range(4):
    box("panno", (-.101, -.0005, .235 - .47 * (j + .5) / 4), (.10, .002, .106), .0005)
save("cassetto", {"legno": "4a3322", "frontale": "5d6156", "metallo": "2e302b", "ottone": "c29a4a", "panno": "23352c"})

# --- banconote: lato lungo lungo x ---
for value, paper, ink in ((1000, "d8b7b0", "8a4a55"), (2000, "cbb89a", "6f5138"), (5000, "b7c49a", "4d6a3a"),
                          (10000, "a9bccb", "36506e"), (50000, "c3aecb", "5f4272"), (100000, "d5bf82", "7a5a1c")):
    box("carta", (0, 0, 0), (.13, .0012, .064), .0004)
    for z in (-.028, .028):
        box("inchiostro", (0, .0008, z), (.122, .0004, .0022), .0001)
    for x in (-.060, .060):
        box("inchiostro", (x, .0008, 0), (.0022, .0004, .054), .0001)
    disc("inchiostro", (.036, .0008, 0), .017, .0004, ry=.021, bev=.0001)
    disc("carta", (.036, .0011, 0), .013, .0004, ry=.017, bev=.0001)
    disc("inchiostro", (.036, .0014, .001), .007, .0003, ry=.009, bev=.0001)  # ritratto
    disc("filigrana", (-.040, .0009, 0), .012, .0003, ry=.016, bev=.0001)
    box("inchiostro", (-.018, .0008, 0), (.0015, .0004, .050), .0001)  # filo di sicurezza
    save("banconota_%d" % value, {"carta": paper, "inchiostro": ink, "filigrana": "efe8d6"})

# --- monete con bordo zigrinato ---
for value, r, rim, core in ((50, .016, "b9bdb8", "cfd2cd"), (100, .018, "a7aaa4", "c3c6c0"),
                            (200, .020, "b28f45", "c9a75c"), (500, .023, "bcc0ba", "c49a4c")):
    disc("bordo", (0, 0, 0), r, .0028, n=48, reed=r * .035)
    disc("fondo", (0, .0015, 0), r * .82, .0004, bev=.0001)
    disc("cuore", (0, .0019, 0), r * .62, .0005, bev=.0002)
    save("moneta_%d" % value, {"bordo": rim, "fondo": "6f716c" if value != 200 else "7a6030", "cuore": core})

# --- prezzatrice: visore verso -z (chi la impugna), etichette in uscita a +z ---
box("scocca", (0, 0, 0), (.20, .112, .15), .022, axis=2)
box("scocca", (0, -.008, .092), (.13, .066, .05), .014, axis=2)
box("gomma", (0, 0, -.078), (.188, .098, .010), .006, axis=2)    # cornice del visore
box("vetro", (0, 0, -.0845), (.170, .082, .004), .001, axis=2)
box("gomma", (0, -.030, .120), (.092, .014, .012), .002)          # bocchetta
box("carta", (0, -.028, .132), (.070, .0016, .030), .0005)        # etichetta che sporge
disc("metallo", (0, .075, .012), .030, .15, axis=0, n=16, bev=.002)
disc("carta", (0, .075, .012), .039, .11, axis=0, n=24, bev=.003)  # rotolo
for x in (-.080, .080):
    box("scocca", (x, .060, .012), (.010, .046, .036), .004)
loft("gomma", [[(x, y, z) for x, z in ((-w, c - d), (w, c - d), (w, c + d), (-w, c + d))]   # impugnatura inclinata
               for y, w, c, d in ((-.200, .030, -.055, .028), (-.190, .037, -.054, .034), (-.052, .034, -.004, .032))])
box("metallo", (0, -.078, .040), (.030, .046, .012), .005)         # grilletto
box("metallo", (0, -.112, .028), (.026, .008, .052), .002)         # paramano
for x in (-.101, .101):
    disc("metallo", (x, -.004, -.02), .012, .006, axis=0, n=16)
save("pistola", {"scocca": "94392c", "gomma": "22231f", "vetro": "16261c", "metallo": "8c8f88", "carta": "f1e5c7"})
print("ok", len(os.listdir(OUT)), "file in", OUT)
