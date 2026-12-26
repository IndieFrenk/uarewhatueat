using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Il banco del taglio: il cliente chiede due etti di qualcosa, si tiene premuto E sull'affettatrice finché
/// la bilancia segna giusto, si incarta e si porge. Regole e conti in Core/Registro.cs (Servizio).
/// </summary>
public sealed class BancoTaglio : MonoBehaviour
{
    static BancoTaglio io;
    /// <summary>Dove si mette il cliente, dal lato della corsia.</summary>
    internal static readonly Vector3 Posto = new Vector3(2.45f, 0, 4.72f);
    static readonly Vector3 Lama = new Vector3(1.33f, 1.24f, 4.98f), Piatto = new Vector3(1.33f, 1.24f, 4.64f);
    const float OgniFetta = .32f;

    Customer cliente;
    Product cosa;
    int chiesto, pesato, fette;
    float prossima;
    bool affetta;
    CounterSpot lama;
    TextMesh visore;
    Transform mucchio;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => io = new GameObject(nameof(BancoTaglio)).AddComponent<BancoTaglio>();

    static GameState S => GameState.Current;

    void Start()
    {
        lama = CounterSpot.Add(Punto("Affettatrice", Lama), Vector3.zero, new Vector3(.74f, .62f, .36f),
            () => cosa == null ? null : "Affetta " + Nome(cosa), () => { affetta = true; prossima = 0; });
        lama.mossa = Gesto.Posa;
        lama.Tieni = () => chiesto > 0 ? pesato / (float)chiesto : 0;
        CounterSpot.Add(Punto("Bilancia", Piatto), Vector3.zero, new Vector3(.74f, .5f, .3f),
            () => cosa == null || pesato == 0 ? null : $"Incarta e porgi   {pesato} g", Porgi).mossa = Gesto.Resto;

        mucchio = Punto("Fette sulla bilancia", new Vector3(1.3f, .995f, 4.6f));
        var pannello = Punto("Visore bilancia", new Vector3(1.42f, 1.36f, 4.5f));
        pannello.rotation = Quaternion.Euler(12, 82, 0); // guarda chi sta dietro il banco
        CounterTools.Part(pannello, "Cornice", Vector3.zero, new Vector3(.3f, .135f, .04f), BottegaUI.Ink);
        visore = CounterTools.Display(pannello, new Vector3(0, 0, -.024f), .0034f);
        Scrivi();
    }

    bool tiene;

    void OnDestroy() { if (tiene) Braccia.Lascia(); if (io == this) io = null; }

    Transform Punto(string nome, Vector3 pos)
    {
        var t = WorldBuilder.Group(nome, transform);
        t.position = pos;
        return t;
    }

    internal static string Nome(Product p) => p.Id == "formaggio_malga" ? "il formaggio" : p.Id == "prosciutto" ? "il prosciutto" : "la mortadella";
    static string Di(Product p) => p.Id == "formaggio_malga" ? "di formaggio" : p.Id == "prosciutto" ? "di prosciutto" : "di mortadella";

    // ---------------------------------------------------------------- il cliente

    static int Grammi(string id) => S.Registro.Aperti.TryGetValue(id, out var a) ? a.grammi : 0;
    static ShopItem Intero(string id) => ShopItem.All.Find(i => i.productId == id && ShopStock.OnSale(i));

    /// <summary>Si mette al banco, se è libero e c'è qualcosa da tagliare. Null: tira dritto.</summary>
    internal static Product Prenota(Customer c)
    {
        if (!io || io.cliente) return null;
        ButtaScaduti();
        var pronti = Servizio.AlTaglio.Where(id => Grammi(id) >= 300 || Intero(id)).ToList();
        if (pronti.Count == 0) return null;
        io.cliente = c;
        return Catalog.Get(pronti[NPCManager.RInt(0, pronti.Count)]);
    }

    static void ButtaScaduti()
    {
        foreach (var a in S.Registro.Aperti.ToList())
            if (Scorte.Stato(Catalog.Get(a.Key), a.Value.arrivo, S.Day) == Freschezza.Scaduto) S.Registro.Aperti.Remove(a.Key);
    }

    internal static void Chiede(Customer c, Product p)
    {
        if (!io || io.cliente != c) return;
        io.cosa = p;
        io.chiesto = 100 + 50 * NPCManager.RInt(0, 5);
        io.pesato = io.fette = 0;
        io.Scrivi();
        string q = Servizio.InEtti(io.chiesto);
        Fumetto.Di(c.GetComponent<VillageFigure>(), $"{char.ToUpper(q[0])}{q.Substring(1)} {Di(p)}, per piacere.", 2);
    }

    internal static bool Aspetta(Customer c) => io && io.cliente == c && io.cosa != null;
    /// <summary>Lo si sta servendo: la pazienza non scorre.</summary>
    internal static bool InCorso(Customer c) => Aspetta(c) && io.pesato > 0;
    internal static Product Cosa => io ? io.cosa : null;

    /// <summary>Il cliente se ne va dal banco: quello che era tagliato torna nel pezzo aperto.</summary>
    internal static void Lascia(Customer c)
    {
        if (!io || !ReferenceEquals(io.cliente, c)) return;
        if (io.cosa != null && io.pesato > 0 && S.Registro.Aperti.TryGetValue(io.cosa.Id, out var a))
            S.Registro.Aperti[io.cosa.Id] = (a.grammi + io.pesato, a.arrivo);
        io.Libera();
    }

    void Libera()
    {
        cliente = null; cosa = null; affetta = false;
        chiesto = pesato = fette = 0;
        for (int i = mucchio.childCount - 1; i >= 0; i--) Destroy(mucchio.GetChild(i).gameObject);
        Scrivi();
    }

    // ---------------------------------------------------------------- le mani

    void Update()
    {
        if (affetta && (cosa == null || UIKit.MenuOpen || FPSController.InputBlocked || !Tasti.Tenuto(Azione.Usa) || PlayerInteraction.Looking != lama)) affetta = false;
        if (affetta != tiene) // il braccio spinge il carrello avanti e indietro finché si tiene
        {
            tiene = affetta;
            if (tiene) Braccia.Tieni(Gesto.Accarezza, () => Lama + Vector3.up * .08f); else Braccia.Lascia();
        }
        if (!affetta) return;
        prossima -= Time.deltaTime;
        if (prossima > 0) return;
        prossima = OgniFetta;
        if (!Taglia()) affetta = false;
    }

    /// <summary>Una fetta sulla bilancia. False se il pezzo è finito e non ce n'è un altro.</summary>
    internal bool Taglia()
    {
        var aperti = S.Registro.Aperti;
        int peso = cosa.Id == "formaggio_malga" ? Random.Range(24, 37) : Random.Range(13, 22);
        if (Grammi(cosa.Id) < peso)
        {
            var intero = Intero(cosa.Id);
            if (!intero) { UIKit.Toast("Il pezzo è finito.", 3f); return false; }
            aperti[cosa.Id] = (Grammi(cosa.Id) + Servizio.Pezzo, intero.arrivedDay);
            intero.gameObject.SetActive(false);
            Destroy(intero.gameObject);
            ShopStock.Refresh();
            UIKit.Toast($"Apri un pezzo nuovo: {cosa.Name}.", 3f);
        }
        var a = aperti[cosa.Id];
        aperti[cosa.Id] = (a.grammi - peso, a.arrivo);
        pesato += peso;
        Suono.Fai("bottega/affetta", Lama, 1, 7);
        var colore = cosa.Id == "formaggio_malga" ? new Color(.93f, .82f, .5f) : cosa.Id == "prosciutto" ? new Color(.72f, .28f, .26f) : new Color(.9f, .62f, .6f);
        if (fette < 24)
        {
            var f = CounterTools.Part(mucchio, "Fetta", new Vector3(Random.Range(-.02f, .02f), .004f + fette * .0045f, Random.Range(-.02f, .02f)), new Vector3(.13f, .004f, .1f), colore);
            f.localRotation = Quaternion.Euler(0, Random.Range(-25f, 25f), 0);
        }
        fette++;
        Scrivi();
        return true;
    }

    void Scrivi()
    {
        if (!visore) return;
        visore.text = cosa == null ? "0 g" : $"CHIESTI {chiesto} g\nPESO {pesato} g\nL. {HUD.Lire(pesato == 0 ? 0 : Servizio.Conto(S.PriceFor(cosa), chiesto, pesato))}";
    }

    internal void Porgi()
    {
        if (cosa == null || pesato == 0 || !cliente) return;
        var figura = cliente.GetComponent<VillageFigure>();
        var esito = Servizio.Giudica(chiesto, pesato);
        if (esito == Servizio.Peso.Poco) { Fumetto.Di(figura, "Ancora un poco, che siamo in tanti.", 2); return; }
        Suono.Fai("bottega/incarta", Piatto, 1, 6);
        cliente.Incarta(cosa, Servizio.Conto(S.PriceFor(cosa), chiesto, pesato));
        if (esito == Servizio.Peso.Abbondante) Servizio.Offri(cliente.V);
        Fumetto.Di(figura, esito == Servizio.Peso.Abbondante ? "Hai la mano generosa. Grazie." : "Perfetto così.", 2);
        Libera();
    }
}

/// <summary>Quello che si può dire a chi si sta servendo, al banco del taglio o alla cassa.</summary>
internal static class Consigli
{
    static GameState S => GameState.Current;

    static void Dice(Customer c, string testo) => Fumetto.Di(c.GetComponent<VillageFigure>(), testo, 2);

    // tre cose vere e due confezionate, le meno care: niente suggerimenti su quale sia quella giusta
    static List<ShopItem> Proposte(IEnumerable<string> tranne)
    {
        var via = new HashSet<string>(tranne);
        var tutte = ShopItem.All.Where(i => ShopStock.OnSale(i) && !via.Contains(i.productId) && i.Product.Kind != FoodKind.Tobacco)
            .GroupBy(i => i.productId).Select(g => g.First()).OrderBy(i => i.assignedPrice).ToList();
        return tutte.Where(i => i.Product.Kind == FoodKind.Natural).Take(3).Concat(tutte.Where(i => i.Product.Kind != FoodKind.Natural).Take(2))
            .OrderBy(i => i.itemName, System.StringComparer.Ordinal).ToList();
    }

    static void Scegli(string titolo, string corpo, List<ShopItem> cose, System.Action<ShopItem> fa)
    {
        if (cose.Count == 0) { UIKit.Toast("Sugli scaffali non c'è altro."); return; }
        UIKit.Choices(titolo, corpo, cose.Select(i => $"{i.itemName} · L. {HUD.Lire(i.assignedPrice)}").Append("Lascia stare").ToArray(),
            k => { if (k < cose.Count && cose[k]) fa(cose[k]); }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    /// <summary>Il foglio di chi hai davanti. False se in questo momento non c'è niente da dire.</summary>
    internal static bool Apri(Customer c)
    {
        bool taglio = BancoTaglio.Aspetta(c);
        if (!taglio && (!c.AtFront || c.Paid)) return false;
        if (c.ChiedeCredito) { Credito(c); return true; }

        var voci = new List<(string nome, System.Action fa)>();
        if (!c.Dette.Contains("consiglio")) voci.Add(("«Prenda questo, invece.»", () => Consiglia(c, taglio)));
        if (!c.Dette.Contains("nega")) voci.Add((taglio ? "«È finito.»" : "«Questo non te lo posso dare.»", () => Nega(c, taglio)));
        if (!c.Dette.Contains("offri")) voci.Add(("«Offre la casa.»", () => Offri(c)));
        voci.Add(("Fai due parole", () => { if (!Parlata.Apri(c.GetComponent<VillageFigure>())) c.Say(Contesto.Saluto); }));
        voci.Add(("Niente", () => { }));
        string spesa = taglio ? "Aspetta al banco: " + BancoTaglio.Cosa.Name + "."
            : "Sul banco: " + string.Join(", ", c.Spesa.Select(i => i.itemName).Concat(c.Incartati.Select(i => i.p.Name + " al taglio"))) + ".";
        UIKit.Choices(c.V.Name, spesa, voci.Select(v => v.nome).ToArray(), i => { if (c) voci[i].fa(); }, UIKit.Page.Dialogue, UIKit.CloseMenu);
        return true;
    }

    // quale pezzo della spesa: se è uno solo non si chiede
    static void Quale(Customer c, string titolo, System.Action<ShopItem> fa)
    {
        var cose = c.Spesa.GroupBy(i => i.productId).Select(g => g.First()).Take(5).ToList();
        if (cose.Count == 0) UIKit.Toast("È già incartato.");
        else if (cose.Count == 1) fa(cose[0]);
        else Scegli(titolo, "", cose, fa);
    }

    static void Consiglia(Customer c, bool taglio)
    {
        if (taglio)
        {
            var chiesto = BancoTaglio.Cosa;
            Scegli("Al posto di: " + chiesto.Name, "", Proposte(new[] { chiesto.Id }), nuovo => Prova(c, chiesto, nuovo, () => { BancoTaglio.Lascia(c); c.Cambia(null, nuovo); }));
            return;
        }
        Quale(c, "Al posto di cosa?", vecchio => Scegli("Al posto di: " + vecchio.itemName, "", Proposte(c.Spesa.Select(i => i.productId)),
            nuovo => Prova(c, vecchio.Product, nuovo, () => c.Cambia(vecchio, nuovo))));
    }

    static void Prova(Customer c, Product lascia, ShopItem nuovo, System.Action cambia)
    {
        c.Dette.Add("consiglio");
        if (Servizio.Consiglia(S, c.V, lascia.Kind, nuovo.Product.Kind))
        {
            Dice(c, "Dici? Va bene, mi fido.");
            cambia();
        }
        else Dice(c, "No, no. Io voglio quello.");
    }

    static void Nega(Customer c, bool taglio)
    {
        if (taglio) { Prova(null); return; }
        Quale(c, "Che cosa gli neghi?", Prova);

        void Prova(ShopItem via)
        {
            c.Dette.Add("nega");
            if (!Servizio.Nega(S, c.V))
            {
                Dice(c, taglio ? "Finito? Lo vedo da qui." : "Mi prendi in giro? È buono.");
                c.Protesta();
                return;
            }
            Dice(c, taglio ? "Finito? Peccato. Sarà per domani." : "Ah. Allora niente, grazie.");
            if (taglio) BancoTaglio.Lascia(c); else c.Cambia(via, null);
        }
    }

    static void Offri(Customer c) =>
        Scegli("Offre la casa", "", Proposte(new string[0]), dono =>
        {
            c.Dette.Add("offri");
            Servizio.Offri(c.V);
            c.Omaggio(dono);
            Dice(c, "Ma no... Grazie. Non dovevi.");
        });

    static void Credito(Customer c)
    {
        int lire = Cassa.Arrotonda(c.Due);
        UIKit.Choices(c.V.Name, $"«Oggi non ce li ho. Me lo segni?»\n\nSono L. {HUD.Lire(lire)}.", new[] { "Segna sul libretto", "«Mi dispiace, si paga.»" }, i =>
        {
            if (!c) return;
            c.ChiedeCredito = false;
            if (i == 0) { c.PagaACredito(lire); return; }
            if (Servizio.NegaCredito(S, c.V)) Dice(c, "Aspetta... ecco, li ho trovati.");
            else { Dice(c, "Allora lascio tutto qui."); c.Rinuncia(); }
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }
}
