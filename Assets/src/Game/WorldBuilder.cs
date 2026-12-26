using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// Costruisce da codice negozio, casa, bar e la strada e riempie WorldAnchors. Le primitive restano come collider e punti di gioco; i modelli v4/v5 le ricoprono.
/// Luoghi separati nello spazio: negozio vicino all'origine con Viale Europa davanti (a z negativo, la costruisce Canolo da canolo_nuova.json), interno della casa a x=3100, interno del bar a x=3200:
/// le stanze stanno oltre il bordo del Terrain (x > 2,5 km), lontane da strade, edifici e luoghi del paese. I modelli e le primitive si costruiscono in coordinate di stanza (casa a x 100.., bar a 200..)
/// e il gruppo viene poi spostato di RoomsDX.
/// Le porte "Entra in casa" (casa ocra accanto alla bottega) e "Entra al bar" (chiosco di fronte alla bottega) stanno in strada, su coordinate di canolo_nuova.json.
/// </summary>
public static class WorldBuilder
{
    internal const float ShopW = 6f, ShopD = 11.5f;
    static readonly Color Cream = new Color(.85f, .8f, .7f), Wood = new Color(.45f, .33f, .2f), Grey = new Color(.4f, .4f, .42f);
    static readonly Color Warm = new Color(1f, .9f, .7f), Glass = new Color(.6f, .8f, .9f);

    static readonly Dictionary<(Color, bool), Material> mats = new Dictionary<(Color, bool), Material>();
    static readonly List<(Material, Color)> emissiveMats = new List<(Material, Color)>();  // materiali ad emissione, colore originale
    static Shader lit;
    internal const float DoorX = 3.03f; // centro del varco d'ingresso del guscio v4 (x 2.5..3.57)
    const float RoomsDX = 3000f;        // spostamento in x delle stanze di casa e bar (fuori dal Terrain di Canolo)
    const float BarDoorX = 204.6f;      // porta del bar a 4,6 m dal muro ovest (7,6 x 4,2 m, come il chiosco da fuori)
    static Transform root, casaExit, barExit;   // punti d'uscita in strada, davanti alla casa ocra e al chiosco

    public static void Build()
    {
        mats.Clear();
        emissiveMats.Clear();
        root = new GameObject("Mondo").transform;
        var pt = new GameObject("Punti").transform;
        pt.SetParent(root);
        WorldAnchors.ShopEntrance = Pt("ShopEntrance", pt, DoorX, -1.5f, 180); // anche punto d'uscita sul marciapiede (dove compaiono i clienti)
        WorldAnchors.ShopSpawn = Pt("ShopSpawn", pt, DoorX, .8f, 0);
        WorldAnchors.HomeSpawn = Pt("HomeSpawn", pt, 103.5f + RoomsDX, 1.2f, 0);
        WorldAnchors.BarSpawn = Pt("BarSpawn", pt, BarDoorX + RoomsDX, 1.2f, 0);
        Canolo.TryDoor("casa", out _, out _, out var ce, out var cy);   // se canolo_nuova.json manca restano questi punti sul marciapiede
        if (ce == default) { ce = new Vector3(12.2f, 0, -1.5f); cy = 180; }
        Canolo.TryDoor("bar", out _, out _, out var be, out var by);
        if (be == default) { be = new Vector3(37.5f, 0, -13f); by = 0; }
        casaExit = Pt("UscitaCasa", pt, ce.x, ce.z, cy);
        barExit = Pt("UscitaBar", pt, be.x, be.z, by);
        BuildShop();
        BuildHome();
        BuildBar();
        foreach (var room in new[] { "Casa", "Bar" }) root.Find(room).position += Vector3.right * RoomsDX;   // tutto il gruppo (primitive, modelli, luci, posti) e' figlio suo
        EnsurePlayer();
        VillageDressing.Build();
        BuildStreet();
        SurfaceDetail.Apply(root);
        root.gameObject.AddComponent<EmissionController>().Initialize(emissiveMats);
        root.gameObject.AddComponent<WorldAnchorsData>().Save();
    }

    // ---------------- NEGOZIO ----------------

    // Altezza e tipo (0 muro, 1 scaffale, 2 banco/cassa, 3 altro) di ogni ostacolo di negozio_layout.json, nello stesso ordine.
    static readonly float[] ObsH = { 1.8f, 1.6f, 1.1f, 1f, 1.8f, .6f, 3f, 3f, 1.8f, 1.8f, .8f, .9f, 1.2f, 1.2f, 1f };
    static readonly int[] ObsKind = { 1, 1, 2, 2, 1, 3, 0, 0, 1, 1, 3, 2, 3, 3, 3 };

    static void BuildShop()
    {
        var p = Group("Negozio");
        Room(p, 0, 0, ShopW, ShopD, 3f, DoorX, Cream, new Color(.35f, .33f, .3f));
        var asset = Resources.Load<TextAsset>("negozio_layout");
        if (asset == null) { Debug.LogError("WorldBuilder: manca Resources/negozio_layout.json"); return; }

        // ostacoli_xz = [xmin,zmin,xmax,zmax]. Nel json +x è a sinistra di chi entra: lo specchio così la cassa sta a sinistra dell'ingresso.
        string s = asset.text;
        int a = s.IndexOf("ostacoli_xz"), b = s.IndexOf("istanze");
        var n = new List<float>();
        foreach (Match m in Regex.Matches(s.Substring(a, b - a), @"-?\d+(\.\d+)?")) n.Add(float.Parse(m.Value, CultureInfo.InvariantCulture));
        var O = new List<Rect>();
        for (int i = 0; i + 3 < n.Count; i += 4) O.Add(new Rect(ShopW - n[i + 2], n[i + 1], n[i + 2] - n[i], n[i + 3] - n[i + 1])); // y = z
        // la scrivania del magazzino (10) nel json sta a 20 cm dietro la porta e la chiude: la si sposta in fondo al corridoio tra i bancali e il congelatore
        if (O.Count > 10) O[10] = new Rect(1.3f, 10.4f, .9f, .7f);
        // varco della porta 1,1 m (era 0,9: con la capsula del giocatore si passava per 2 cm) e scaffale di fondo che non lo restringe
        if (O.Count > 6) O[6] = new Rect(1.15f, 7.9f, ShopW - 1.15f, .2f);
        if (O.Count > 4) O[4] = new Rect(1.3f, 7.45f, 4.1f, .45f);
        // il bancale 14 lasciava 50 cm tra sé e il 13: spostato a nord, il passo verso la zona di scarico diventa di 1,1 m
        if (O.Count > 14) O[14] = new Rect(2.4f, 10.4f, 1.2f, .7f);
        var cols = new[] { Cream, Wood, new Color(.8f, .8f, .78f), Grey };
        var boxes = new List<GameObject>();
        var slots = new List<Transform>();
        var sp = Group("ShelfSlots", p);
        for (int i = 0; i < O.Count && i < ObsH.Length; i++)
            boxes.Add(Box("Ostacolo" + i, p, new Vector3(O[i].center.x, ObsH[i] / 2, O[i].center.y), new Vector3(O[i].width, ObsH[i], O[i].height), cols[ObsKind[i]]));

        // modelli v4: guscio del negozio e del magazzino al posto di pavimento, muri e soffitto (restano solo i collider); l'esterno è bottega_esterno (qui sotto).
        // L'import .obj specchia già x: il modello sta a x = ShopW + x_modello, quindi senza rotazione combacia con lo specchio di WorldBuilder.
        var shell = Model("negozio_guscio", p, new Vector3(ShopW, 0, 0));
        var shell2 = Model("magazzino", p, new Vector3(ShopW, 0, 0));
        if (shell != null && shell2 != null)
        {
            foreach (var r in p.GetComponentsInChildren<Renderer>()) if (r.transform != shell.transform && r.transform != shell2.transform && !r.transform.IsChildOf(shell.transform) && !r.transform.IsChildOf(shell2.transform)) r.enabled = false;
            var js = asset.text;
            int ia = js.IndexOf('[', js.IndexOf("\"istanze\"")), ie = js.LastIndexOf(']');
            foreach (var it in JsonUtility.FromJson<Instances>("{\"i\":" + js.Substring(ia, ie - ia + 1) + "}").i) PlaceInstance(p, it, O, sp, slots);
        }
        else foreach (var bx in boxes) bx.GetComponent<Renderer>().enabled = true;

        // esterno e arredo davanti alla bottega (Alimentari da Anna: facciata rossa, insegne, tavolini): stesse coordinate locali del negozio, posa con identità.
        // Se mancano resta il ripiego di VillageDressing.
        Model("bottega_esterno", p, Vector3.zero);
        Model("bottega_arredo", p, Vector3.zero);
        // cassette e cartoni fuori, accanto all'ingresso (dentro i collider di StreetFurniture)
        Cibo.Metti("cartone_chiuso", p, new Vector3(4.12f, 0, -.8f), 4);
        Cibo.Metti("cassetta_carote", p, new Vector3(4.12f, .342f, -.8f), -8);
        Cibo.Metti("cassetta_arance", p, new Vector3(4.72f, 0, -.66f), 6);
        Cibo.Metti("cassetta_cavoli", p, new Vector3(5.32f, 0, -.82f), -5);
        Cibo.Metti("cassa_bottiglie", p, new Vector3(3.95f, 0, -1.55f), 3);

        // porta del magazzino a battente nel varco del muro divisorio (x 0.05..1.15, z 8)
        // cardine a ovest: aperta ruota di 90 gradi verso il corridoio e sta contro il muro, lasciando libero tutto il varco
        var hinge = Group("PortaMagazzino", p);
        hinge.position = new Vector3(.05f, 0, 8f);
        hinge.gameObject.AddComponent<SwingDoor>().label = "la porta del magazzino";
        var pannello = Box("Pannello", hinge, new Vector3(.6f, 1.1f, 8f), new Vector3(1.1f, 2.2f, .08f), Wood);
        var portaMod = shell != null ? Model("porta_magazzino", hinge, new Vector3(.9f, 0, 0)) : null; // foglio 0,9 m, cardine ad ovest (il modello ha il suo a est: solo la maniglia cambia lato)
        if (portaMod != null) pannello.GetComponent<Renderer>().enabled = false;
        var serr = Box("Serranda", p, new Vector3(3.8f, 1.1f, 11.45f), new Vector3(1.6f, 2.2f, .08f), Grey);
        if (shell != null && shell2 != null && p.Find("serranda") != null) serr.GetComponent<Renderer>().enabled = false;

        // porte verso la piazza: una per lato del varco
        MakeDoor(new Vector3(DoorX, 1.1f, -.05f), new Vector3(1, 2.2f, .1f), "Esci in strada", WorldAnchors.ShopEntrance, Glass, p);
        MakeDoor(new Vector3(DoorX, 1.1f, -.15f), new Vector3(1, 2.2f, .1f), "Entra nel negozio", WorldAnchors.ShopSpawn, Glass, p);
        // porta a vetri del modello, chiusa nel varco del guscio (world x 2,5..3,57: il json la mette 50 cm a est del varco 2..3 della facciata esterna;
        // i due box sopra restano come collider e interazione, il giocatore passa teletrasportato dalla dissolvenza)
        if (shell != null && Model("porta_vetro", p, new Vector3(3.57f, 0, 0)) != null)
            foreach (var d in p.GetComponentsInChildren<Door>()) d.GetComponent<Renderer>().enabled = false;

        // cassa, fila, punti per i clienti
        WorldAnchors.Register = Pt("Register", p, 2.4f, 1.1f, 270);
        WorldAnchors.QueuePoints = new[] { Pt("Coda0", p, 2.4f, 1.1f, 270), Pt("Coda1", p, 2.4f, 1.8f, 270), Pt("Coda2", p, 2.7f, 2.5f, 270) };
        // consegne sul pavimento davanti alla serranda (zona di scarico, 1,7 x 1,5 m): ci si arriva tra i bancali 13 e 14. Il registro degli ordini sta sulla scrivania.
        WorldAnchors.StoreroomDrop = Pt("StoreroomDrop", p, 3.8f, 9.7f);
        WorldAnchors.OrderBook = Pt("PuntoRegistroOrdini", p, O[10].center.x, O[10].center.y);
        WorldAnchors.OrderBook.position += Vector3.up * ObsH[10];
        var spots = new[] { new Vector2(4.96f, 3), new Vector2(4.96f, 5), new Vector2(4.96f, 6.8f), new Vector2(3f, 3.2f), new Vector2(3f, 4.9f),
                            new Vector2(2f, 7f), new Vector2(3.5f, 7f), new Vector2(4.5f, 7f) };
        WorldAnchors.ShelfSpots = new Transform[spots.Length];
        for (int i = 0; i < spots.Length; i++) WorldAnchors.ShelfSpots[i] = Pt("Spot" + i, p, spots[i].x, spots[i].y);

        // scaffali: senza modelli, mensole e punti dei prodotti da primitive ([0] a muro, [1] isola a due facce, [4] fondo)
        if (slots.Count == 0)
        {
            float[] levels = { .45f, .95f, 1.45f };
            Shelf(sp, slots, levels, new Vector3(O[0].xMin - .08f, 0, 2f), new Vector3(O[0].xMin - .08f, 0, 7.2f), 8);
            Shelf(sp, slots, levels, new Vector3(O[1].xMin - .08f, 0, 2.9f), new Vector3(O[1].xMin - .08f, 0, 5.3f), 4);
            Shelf(sp, slots, levels, new Vector3(O[1].xMax + .08f, 0, 2.9f), new Vector3(O[1].xMax + .08f, 0, 5.3f), 4);
            Shelf(sp, slots, levels, new Vector3(1.4f, 0, O[4].yMin - .08f), new Vector3(5f, 0, O[4].yMin - .08f), 5);
        }
        WorldAnchors.ShelfSlots = slots.ToArray();

        // luci a soffitto
        var pos = new[] { new Vector3(3, 2.7f, 1.5f), new Vector3(3, 2.7f, 4), new Vector3(3, 2.7f, 6.5f), new Vector3(3, 2.3f, 9) };
        var lights = new Light[pos.Length];
        for (int i = 0; i < pos.Length; i++)
        {
            lights[i] = Lamp(p, pos[i], Warm);
            Box("Plafoniera", p, new Vector3(pos[i].x, 2.95f, pos[i].z), new Vector3(1, .05f, .3f), Warm, true);
        }
        WorldAnchors.ShopLights = lights;
    }

    [System.Serializable] class Inst { public string modello; public float x, y, z, rotY, scala; }
    [System.Serializable] class Instances { public Inst[] i; }

    // Posa un'istanza di negozio_layout.json con la specchiatura x_unity = ShopW - x_json, rotY -> -rotY (l'import .obj specchia già la mesh).
    // Scrivania e bancale c2 del magazzino stanno dove li ha messi il playtest 2 (O[10], O[14]) per tenere liberi i passaggi.
    static void PlaceInstance(Transform p, Inst it, List<Rect> O, Transform sp, List<Transform> slots)
    {
        string m = it.modello;
        if (m == "magazzino" || m.StartsWith("porta_")) return; // guscio già posato, le porte sono in BuildShop (a battente / chiusa nel varco)
        m = m == "bancale_c1" ? "bancale" : m == "rack_mag_dx1" ? "rack_mag_dx0" : m.StartsWith("cestone") ? "cestone" : m;
        var pos = new Vector3(ShopW - it.x, it.y, it.z);
        float yaw = -it.rotY;
        if (m == "scrivania_mag" && O.Count > 10) pos = new Vector3(O[10].xMax, 0, O[10].yMin);
        else if (m == "sgabello" && it.z > 8) pos = new Vector3(O[10].center.x, 0, O[10].yMin - .4f);
        else if (m == "bancale_c2" && O.Count > 14) pos = new Vector3(O[14].center.x, 0, O[14].center.y);
        var g = Model(m, p, pos, yaw, it.scala);
        if (g == null || !m.StartsWith("sc_")) return;
        // prodotti sui ripiani del modello: ripiani misurati dalle mesh a 0,60 / 1,05 / 1,50 (isola 1,55), profondità 0,23 dal retro, due punti per ripiano
        foreach (float y in new[] { .6f, 1.05f, m.StartsWith("sc_is") ? 1.55f : 1.5f })
            foreach (float x in new[] { -.375f, -1.125f })
            {
                var t = new GameObject("Slot").transform;
                t.SetParent(sp);
                t.position = g.transform.TransformPoint(new Vector3(x, y, .23f));
                slots.Add(t);
            }
    }

    // Ripiani lungo una linea: per ogni livello una mensola e n punti equidistanti.
    static void Shelf(Transform sp, List<Transform> slots, float[] levels, Vector3 from, Vector3 to, int n)
    {
        float len = (to - from).magnitude;
        bool alongZ = Mathf.Approximately(from.x, to.x);
        foreach (float y in levels)
        {
            Box("Ripiano", sp, (from + to) / 2 + Vector3.up * (y - .04f), alongZ ? new Vector3(.16f, .04f, len + .4f) : new Vector3(len + .4f, .04f, .16f), Wood);
            for (int i = 0; i < n; i++)
            {
                var t = new GameObject("Slot").transform;
                t.SetParent(sp);
                t.position = Vector3.Lerp(from, to, n == 1 ? .5f : i / (n - 1f)) + Vector3.up * y;
                slots.Add(t);
            }
        }
    }

    // ---------------- CASA ----------------

    static void BuildHome()
    {
        var p = Group("Casa");
        Room(p, 100, 0, 107, 5, 2.6f, 103.5f, new Color(.8f, .75f, .6f), new Color(.45f, .35f, .25f));
        MakeDoor(new Vector3(103.5f, 1.1f, -.05f), new Vector3(1, 2.2f, .1f), "Esci di casa", casaExit, Wood, p);
        Box("CucinaPiano", p, new Vector3(102, .45f, 4.65f), new Vector3(3, .9f, .6f), new Color(.8f, .8f, .75f));
        Box("Frigo", p, new Vector3(100.57f, .9f, 4.6f), new Vector3(.8f, 1.8f, .7f), new Color(.9f, .9f, .9f));
        Box("Tavolo", p, new Vector3(104.5f, .4f, 3.2f), new Vector3(1.6f, .8f, 1), Wood);
        // oltre il muro est: camera da letto (x 107,2..111,4, z 0..3,1) e bagno (x 107,2..110, z 3,3..5); stesse misure in interni_v5.py
        Object.DestroyImmediate(p.Find("MuroE").gameObject);
        void Muro(float x0, float z0, float x1, float z1, float y0 = 0, float y1 = 2.6f) =>
            Box("Muro", p, new Vector3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vector3(x1 - x0, y1 - y0, z1 - z0), new Color(.8f, .75f, .6f));
        Muro(107, -.2f, 107.2f, 1.5f); Muro(107, 2.55f, 107.2f, 3.55f); Muro(107, 4.55f, 107.2f, 5.2f);
        Muro(107, 1.5f, 107.2f, 2.55f, 2.15f); Muro(107, 3.55f, 107.2f, 4.55f, 2.15f); // architravi dei due varchi
        Muro(107.2f, -.2f, 111.6f, 0); Muro(107.2f, 3.1f, 111.6f, 3.3f); Muro(111.4f, 0, 111.6f, 3.1f);
        Muro(110, 3.3f, 110.2f, 5.2f); Muro(107.2f, 5, 110.2f, 5.2f);
        Muro(107.2f, -.2f, 111.6f, 5.2f, -1.5f, 0); Muro(107.2f, -.2f, 111.6f, 5.2f, 2.6f, 2.8f); // pavimento e soffitto
        Block("Pavimento del bagno", p, new Vector3(108.6f, -.04f, 4.15f), new Vector3(2.8f, .09f, 1.7f)); // il nome serve ai passi
        // specchio (quad con cornice) sopra il lavandino del bagno: qui il giocatore vede la propria fronte
        Box("CorniceSpecchio", p, new Vector3(108.2f, 1.6f, 4.97f), new Vector3(.95f, 1.15f, .04f), Wood);
        var m = GameObject.CreatePrimitive(PrimitiveType.Quad);
        m.name = "Specchio";
        m.transform.SetParent(p);
        m.transform.position = new Vector3(108.2f, 1.6f, 4.94f);
        m.transform.localScale = new Vector3(.8f, 1, 1);
        m.GetComponent<Renderer>().sharedMaterial = Mat(new Color(.75f, .82f, .85f));
        Box("MobileTV", p, new Vector3(100.35f, .25f, 2f), new Vector3(.5f, .5f, 1.4f), Wood);
        Box("TV", p, new Vector3(100.3f, .85f, 2f), new Vector3(.15f, .6f, 1f), new Color(.3f, .4f, .5f), true);
        Box("Letto", p, new Vector3(109.3f, .25f, 1.1f), new Vector3(1.45f, .5f, 2.1f), new Color(.5f, .3f, .3f));
        Lamp(p, new Vector3(103.5f, 2.3f, 2.5f), Warm);
        Lamp(p, new Vector3(109.3f, 2.3f, 1.6f), Warm);
        Lamp(p, new Vector3(108.5f, 2.3f, 4.15f), Warm);
        // modello v5 (guscio con finestre e porte, arredi delle tre stanze): nel file sta in coordinate della stanza, quindi a (100, 0, 0) senza rotazione.
        // Le primitive restano come collider e oggetti di gioco ("Specchio" e "TV" li cercano per nome) ma non si vedono; il quad dello specchio resta visibile.
        var model = Model("casa_interno", p, new Vector3(100, 0, 0));
        if (model == null) return;
        Block("Credenza", p, new Vector3(101.4f, .5f, .25f), new Vector3(2.2f, 1f, .48f));
        Block("Comodino", p, new Vector3(108.25f, .3f, .25f), new Vector3(.45f, .6f, .45f));
        Block("Lettino", p, new Vector3(110.7f, .25f, .88f), new Vector3(.85f, .5f, 1.7f));
        Block("Armadio", p, new Vector3(107.5f, 1f, .7f), new Vector3(.57f, 2f, 1.34f));
        Block("Lavandino", p, new Vector3(108.2f, .45f, 4.79f), new Vector3(.6f, .9f, .42f));
        Block("Water", p, new Vector3(108.6f, .45f, 3.62f), new Vector3(.46f, .9f, .62f));
        Block("Vasca", p, new Vector3(109.65f, .3f, 4.15f), new Vector3(.7f, .6f, 1.7f));
        var tv = p.Find("TV");
        if (tv != null) { tv.position = new Vector3(100.35f, .82f, 2f); tv.localScale = new Vector3(.4f, .56f, .9f); } // stessa sagoma del televisore a tubo del modello
        HideBut(p, model.transform, "Specchio");
        // le sedie stanno a parte dal modello: si scostano dal tavolo (Sedia.cs)
        foreach (var c in new[] { new Vector3(103.4f, 3.2f, 90), new Vector3(105.6f, 3.2f, 270), new Vector3(104.5f, 2.4f, 0), new Vector3(104.5f, 4f, 180) })
        {
            var sedia = Group(Sedia.Nome, p);
            sedia.SetPositionAndRotation(new Vector3(c.x, 0, c.y), Quaternion.Euler(0, c.z, 0));
            var bc = sedia.gameObject.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, .25f, 0); bc.size = new Vector3(.4f, .5f, .4f);
            Model("casa_sedia", sedia, Vector3.zero);
        }
    }

    // ---------------- BAR ----------------

    static void BuildBar()
    {
        // Il bar e' l'interno del chiosco di fronte alla bottega: 7,6 x 4,2 m come fuori (R1 N5). Il banco di mescita e' il vano nel muro sud (x 0,6..3,7), il bancone gli sta dietro;
        // la porta e' a 4,6 m dal muro ovest. Il muro e' chiuso dal collider: il vano e' una vetrata sul piazzale. Stesse misure in interni_v5.py (BW, BD, BAN_X, PORTA_X...).
        var p = Group("Bar");
        Room(p, 200, 0, 207.6f, 4.2f, 2.9f, BarDoorX, new Color(.35f, .22f, .18f), new Color(.3f, .25f, .2f));
        MakeDoor(new Vector3(BarDoorX, 1.1f, -.05f), new Vector3(1, 2.2f, .1f), "Esci dal bar", barExit, Wood, p);
        Box("Bancone", p, new Vector3(202.15f, .55f, .7f), new Vector3(3.4f, 1.1f, .8f), Wood);
        Box("Mensola", p, new Vector3(202.15f, 1f, 4.05f), new Vector3(3.4f, 2f, .3f), new Color(.25f, .18f, .12f));
        Box("StriscaLuce", p, new Vector3(202.15f, 1.9f, 3.88f), new Vector3(3.2f, .05f, .05f), new Color(1f, .7f, .3f), true);
        var seats = new List<Transform>();
        // 2 tavolini con 2 sedie a destra della porta, poi i 2 sgabelli del banchetto a muro (nord); l'ultimo posto e' l'ovest: Vittorio sta oltre, nello spazio libero del retro-banco (BarScene)
        foreach (float z in new[] { 1.5f, 2.6f })
        {
            Box("Tavolino", p, new Vector3(206.1f, .4f, z), new Vector3(.9f, .4f, .9f), Wood, false, PrimitiveType.Cylinder);
            Stool(p, seats, 205.3f, z, 90);
            Stool(p, seats, 206.9f, z, 270);
        }
        Stool(p, seats, 205.9f, 3.35f, 180);
        Stool(p, seats, 204.9f, 3.35f, 180);
        WorldAnchors.BarSeats = seats.ToArray();
        Lamp(p, new Vector3(202.15f, 2.5f, 1.9f), new Color(1f, .75f, .45f)); // sotto le campane del modello (bordo a 2,56)
        Lamp(p, new Vector3(206.1f, 2.5f, 2.05f), new Color(1f, .75f, .45f));
        // modello v5 del bar (guscio, bancone, retro-banco con bottiglie, tavolini, flipper, gelati, TV, insegna al neon): coordinate della stanza, posato a (200, 0, 0).
        var model = Model("bar_interno", p, new Vector3(200, 0, 0));
        if (model == null) return;
        Block("Banchetto", p, new Vector3(205.4f, .45f, 4f), new Vector3(2.2f, .9f, .4f));
        Block("Flipper", p, new Vector3(207.1f, .45f, 3.58f), new Vector3(.6f, .9f, 1.2f));
        Block("FrigoGelati", p, new Vector3(207.2f, .9f, .5f), new Vector3(.7f, 1.8f, .7f));
        HideBut(p, model.transform);
    }

    static void Stool(Transform p, List<Transform> seats, float x, float z, float yaw)
    {
        Box("Sgabello", p, new Vector3(x, .3f, z), new Vector3(.35f, .3f, .35f), Grey, false, PrimitiveType.Cylinder);
        seats.Add(Pt("Posto", p, x, z, yaw));
    }

    // Collider invisibile (primitiva senza renderer) per un arredo che nel modello non aveva una primitiva.
    internal static void Block(string name, Transform p, Vector3 center, Vector3 size) => Box(name, p, center, size, Grey).GetComponent<Renderer>().enabled = false;

    // Spegne i renderer delle primitive di un luogo, tranne quelli del modello 'model' e gli oggetti con i nomi in 'keep'; i collider restano.
    internal static void HideBut(Transform p, Transform model, params string[] keep)
    {
        foreach (var r in p.GetComponentsInChildren<Renderer>())
            if (r.transform != model && !r.transform.IsChildOf(model) && System.Array.IndexOf(keep, r.name) < 0) r.enabled = false;
    }

    // ---------------- STRADA ----------------

    // Porte di gioco in strada (box invisibili: la porta vera è nel modello): "Entra in casa" sulla casa ocra accanto alla bottega, "Entra al bar" sul chiosco di fronte.
    // Posizioni da canolo_nuova.json; la quota viene dal Terrain di Canolo (già costruito), che aggiorna anche i punti d'uscita.
    static void BuildStreet()
    {
        var p = Group("Strada");
        StreetDoor("casa", "Entra in casa", WorldAnchors.HomeSpawn, casaExit, p);
        StreetDoor("bar", "Entra al bar", WorldAnchors.BarSpawn, barExit, p);
    }

    static void StreetDoor(string which, string label, Transform target, Transform exit, Transform p)
    {
        if (!Canolo.TryDoor(which, out var door, out _, out var ex, out _)) return;
        exit.position = new Vector3(ex.x, Canolo.GroundAt(ex.x, ex.z) + .05f, ex.z);
        float y = which == "casa" ? Canolo.GroundAt(door.x, door.z - 2.2f) + .15f : Canolo.GroundAt(door.x, door.z);   // casa: sul marciapiede (+15 cm); bar: sul terreno
        MakeDoor(new Vector3(door.x, y + 1.1f, door.z), new Vector3(1, 2.2f, .1f), label, target, Wood, p);
        p.GetChild(p.childCount - 1).GetComponent<Renderer>().enabled = false;
    }

    // ---------------- GIOCATORE ----------------

    static void EnsurePlayer()
    {
        var go = GameObject.FindGameObjectWithTag("Player");
        if (go == null)
        {
            go = new GameObject("Player") { tag = "Player" };
            var cc = go.AddComponent<CharacterController>();
            cc.height = 2; cc.radius = .3f; cc.center = Vector3.up; cc.stepOffset = .3f;
            var cam = new GameObject("Camera") { tag = "MainCamera" };
            cam.transform.SetParent(go.transform, false);
            cam.transform.localPosition = new Vector3(0, 1.65f, 0);
            var c = cam.AddComponent<Camera>();
            c.nearClipPlane = .05f;
            cam.AddComponent<AudioListener>();
            go.AddComponent<FPSController>().SetCamera(cam.transform);
            go.AddComponent<PlayerInteraction>().playerCamera = c;
        }
        WorldAnchors.Player = go.transform;
        Door.Place(WorldAnchors.HomeSpawn); // la partita comincia al mattino, a casa
    }

    // ---------------- ATTREZZI ----------------

    internal static Transform Group(string name, Transform parent = null)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent != null ? parent : root);
        return t;
    }

    static Transform Pt(string name, Transform parent, float x, float z, float yaw = 0)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent);
        t.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0));
        return t;
    }

    internal static Material Mat(Color c, bool emit = false)
    {
        if (!mats.TryGetValue((c, emit), out var m) || m == null)
        {
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit");
            m = new Material(lit) { color = c };
            m.SetFloat("_Smoothness", .08f);          // suolo, muri e primitive opachi: a luce radente non riflettono il cielo (R1 A4)
            if (!emit) { m.SetFloat("_SpecularHighlights", 0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); }
            if (emit) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 2f); if (c == VillageDressing.Lit) emissiveMats.Add((m, c * 2f)); } // solo finestre: luci interne, insegne e lampioni restano accesi
            mats[(c, emit)] = m;
        }
        return m;
    }

    // Materiale ad emissione dei modelli (finestre accese, vetro dei lampioni): EmissionController lo accende solo dalla sera. 'c' = colore di emissione da accesi.
    internal static void RegisterEmissive(Material m, Color c) => emissiveMats.Add((m, c));

    internal static GameObject Box(string name, Transform p, Vector3 center, Vector3 size, Color c, bool emit = false, PrimitiveType type = PrimitiveType.Cube)
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(p);
        g.transform.position = center;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = Mat(c, emit);
        return g;
    }

    // Istanzia Resources/Models/v4/<name> (poi v3, poi v5/interni) (pos e yaw locali a parent). center: pos = centro in pianta e piede del modello (altrimenti pos = origine).
    // collider: BoxCollider dai bounds. Ritorna null se il modello manca: il chiamante tiene la primitiva.
    internal static GameObject Model(string name, Transform parent, Vector3 pos, float yaw = 0, float scale = 1, bool collider = false, bool center = false)
    {
        var prefab = Resources.Load<GameObject>("Models/v4/" + name) ?? Resources.Load<GameObject>("Models/v3/" + name) ?? Resources.Load<GameObject>("Models/v5/interni/" + name) ?? Resources.Load<GameObject>("Models/v5/nuova/" + name);
        if (prefab == null) return null;
        var g = Object.Instantiate(prefab, parent, false);
        g.name = name;
        foreach (var c in g.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        Bounds b = default;
        bool any = false;
        foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null) continue;
            var mb = mf.sharedMesh.bounds;
            for (int i = 0; i < 8; i++)
            {
                var corner = mb.center + Vector3.Scale(mb.extents, new Vector3(i & 1, (i >> 1) & 1, (i >> 2) & 1) * 2 - Vector3.one);
                var q = g.transform.InverseTransformPoint(mf.transform.TransformPoint(corner));
                if (any) b.Encapsulate(q); else { b = new Bounds(q, Vector3.zero); any = true; }
            }
        }
        var rot = Quaternion.Euler(0, yaw, 0);
        g.transform.localScale = Vector3.one * scale;
        g.transform.localRotation = rot;
        g.transform.localPosition = center && any ? pos - rot * (new Vector3(b.center.x, b.min.y, b.center.z) * scale) : pos;
        if (collider && any) { var bc = g.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size; }
        return g;
    }

    internal static Light Lamp(Transform p, Vector3 pos, Color c, float intensity = -1, float range = -1)
    {
        var l = new GameObject("Luce").AddComponent<Light>();
        l.transform.SetParent(p);
        l.transform.position = pos;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = intensity >= 0 ? intensity : GlobalConfig.Instance.shopLightIntensity;
        l.range = range >= 0 ? range : GlobalConfig.Instance.shopLightRange;
        l.shadows = LightShadows.None;
        return l;
    }

    static void MakeDoor(Vector3 center, Vector3 size, string label, Transform target, Color c, Transform p)
    {
        var d = Box("Porta", p, center, size, c).AddComponent<Door>();
        d.label = label;
        d.target = target;
    }

    // Stanza rettangolare (x0..x1, z0..z1) con pavimento spesso (serve al controllo "a terra" di FPSController), soffitto e muri.
    // Il muro sud (z0) ha un varco largo 1 m a doorX alto 2,2 m.
    internal static void Room(Transform p, float x0, float z0, float x1, float z1, float h, float doorX, Color wall, Color floor)
    {
        const float t = .2f;
        float cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, w = x1 - x0 + 2 * t, d = z1 - z0 + 2 * t;
        Box("Pavimento", p, new Vector3(cx, -.75f, cz), new Vector3(w, 1.5f, d), floor);
        Box("Soffitto", p, new Vector3(cx, h + t / 2, cz), new Vector3(w, t, d), wall);
        Box("MuroO", p, new Vector3(x0 - t / 2, h / 2, cz), new Vector3(t, h, d), wall);
        Box("MuroE", p, new Vector3(x1 + t / 2, h / 2, cz), new Vector3(t, h, d), wall);
        Box("MuroN", p, new Vector3(cx, h / 2, z1 + t / 2), new Vector3(w, h, t), wall);
        float a = doorX - .5f, b = doorX + .5f;
        Box("MuroS1", p, new Vector3((x0 - t + a) / 2, h / 2, z0 - t / 2), new Vector3(a - x0 + t, h, t), wall);
        Box("MuroS2", p, new Vector3((b + x1 + t) / 2, h / 2, z0 - t / 2), new Vector3(x1 + t - b, h, t), wall);
        Box("Architrave", p, new Vector3(doorX, (2.2f + h) / 2, z0 - t / 2), new Vector3(1, h - 2.2f, t), wall);
    }
}
