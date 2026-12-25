using System.Linq;
using UnityEngine;

// La chiesa: cassetta delle offerte (la moneta si prende in mano e si infila), registro, candele, lumini, confessionale.
public sealed partial class BottegheScena
{
    const int Candele = 12;
    static readonly int[] TagliOfferta = { 9, 0, 2, 3 }; // 500, 1.000, 5.000, 10.000 (indici di Cassa.Tagli)

    readonly GameObject[] fiamme = new GameObject[Candele];
    Light luceCandele;
    Stanza chiesa;
    Transform moneta; // in mano
    int taglio;

    static Vector3 Alto(Stanza s, string punto)
    {
        var p = s.Qui(punto);
        if (p.y < .3f) p.y = 1; // il punto è a terra: la cosa sta sul suo mobile
        return p;
    }

    void ArredaChiesa(Stanza s)
    {
        chiesa = s;
        var p = WorldBuilder.Group("Arredo vivo", s.root);
        bool nuda = !Resources.Load<GameObject>("Models/v5/interni/chiesa_interno");
        if (nuda)
        {
            WorldBuilder.Box("Altare", p, s.Qui("altare") + Vector3.up * .55f, new Vector3(2, 1.1f, .8f), Pietra);
            WorldBuilder.Box("Ambone", p, s.Qui("ambone") + Vector3.up * .55f, new Vector3(.5f, 1.1f, .4f), Legno);
            for (int r = 1; r <= 5; r++)
                for (int k = 1; k <= 3; k += 2)
                {
                    var centro = (s.Qui($"panca_{r}_{k}") + s.Qui($"panca_{r}_{k + 1}")) / 2;
                    WorldBuilder.Box("Panca", p, centro + new Vector3(0, .25f, -.05f), new Vector3(1.5f, .45f, .4f), Legno);
                }
            var confessionale = s.Qui("confessionale");
            WorldBuilder.Box("Confessionale", p, confessionale + Vector3.up * 1.1f, new Vector3(.9f, 2.2f, 1.6f), Legno);
        }

        // cassetta, borsellino e registro
        var cassetta = Alto(s, "offerte");
        var cosa = WorldBuilder.Group("Cassetta delle offerte", p);
        cosa.position = cassetta;
        CounterTools.Part(cosa, "Cassetta", new Vector3(0, -.02f, 0), new Vector3(.3f, .22f, .3f), Legno);
        CounterTools.Part(cosa, "Fessura", new Vector3(0, .095f, 0), new Vector3(.03f, .012f, .18f), Color.black);
        if (nuda) CounterTools.Part(cosa, "Colonnina", new Vector3(0, -cassetta.y / 2 - .06f, 0), new Vector3(.12f, cassetta.y - .12f, .12f), Pietra);
        CounterSpot.Add(cosa, Vector3.zero, new Vector3(.36f, .28f, .36f),
            () => moneta ? $"Infila L. {HUD.Lire(Cassa.Tagli[taglio])}" : "Cassetta delle offerte", Infila);

        var vassoio = WorldBuilder.Group("Borsellino", p);
        vassoio.position = cassetta + Vector3.forward * .62f;
        CounterTools.Part(vassoio, "Vassoio", new Vector3(0, -.02f, 0), new Vector3(.24f, .02f, .74f), new Color(.3f, .1f, .08f));
        for (int i = 0; i < TagliOfferta.Length; i++)
        {
            int t = TagliOfferta[i];
            var pezzo = CounterTools.Money(vassoio, t, new Vector3(0, 0, -.27f + .18f * i));
            CounterSpot.Add(pezzo, new Vector3(0, .02f, 0), new Vector3(.2f, .06f, .14f),
                () => moneta && taglio == t ? "Rimetti nel borsellino" : $"Prendi L. {HUD.Lire(Cassa.Tagli[t])}", () => Prendi(t));
        }

        var leggio = WorldBuilder.Group("Registro delle offerte", p);
        leggio.position = cassetta + Vector3.back * .55f;
        CounterTools.Part(leggio, "Libro", Vector3.zero, new Vector3(.32f, .05f, .42f), new Color(.75f, .7f, .55f));
        CounterSpot.Add(leggio, Vector3.zero, new Vector3(.36f, .16f, .46f), () => "Leggi il registro delle offerte", Registro);

        // candele
        for (int i = 0; i < Candele; i++)
        {
            int n = i;
            var c = WorldBuilder.Group("Candela " + (i + 1), p);
            c.position = Alto(s, "candela_" + (i + 1));
            CounterTools.Part(c, "Cera", new Vector3(0, .06f, 0), new Vector3(.04f, .12f, .04f), new Color(.92f, .88f, .76f));
            var fiamma = CounterTools.Part(c, "Fiamma", new Vector3(0, .145f, 0), new Vector3(.022f, .045f, .022f), Color.white);
            fiamma.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(new Color(1f, .62f, .2f), true);
            fiamme[i] = fiamma.gameObject;
            CounterSpot.Add(c, new Vector3(0, .1f, 0), new Vector3(.12f, .24f, .12f),
                () => S.Botteghe.Candele.Contains(n) ? null : $"Accendi una candela  (L. {HUD.Lire(GlobalConfig.Instance.candelaPrezzo)})",
                () =>
                {
                    if (!S.Botteghe.Accendi(S, n, GlobalConfig.Instance.candelaPrezzo)) UIKit.Toast(StoryTexts.NoMoney);
                    prossimo = 0;
                });
        }
        luceCandele = WorldBuilder.Lamp(p, Alto(s, "candela_" + Candele / 2) + Vector3.up * .4f, new Color(1f, .6f, .25f), 0, 3);

        var grata = WorldBuilder.Group("Grata", p);
        grata.position = s.Qui("confessionale") + Vector3.up * 1.2f;
        CounterSpot.Add(grata, Vector3.zero, new Vector3(1f, 1.6f, 1.4f), () => "Inginocchiati al confessionale", Confessione);
    }

    string FirmaChiesa(float ora) =>
        S.Botteghe.Candele.Count + "|" + S.Villagers.Count(v => v.Taken) + "|" + Botteghe.Messa(Giorno, ora) + Botteghe.Rosario(ora);

    // Quello che cambia: fiamme accese, un lumino per ogni chiamato, la predica.
    void VivaChiesa(Stanza s, float ora)
    {
        for (int i = 0; i < Candele; i++) fiamme[i].SetActive(S.Botteghe.Candele.Contains(i));
        luceCandele.intensity = .12f * S.Botteghe.Candele.Count;

        var chiamati = S.Villagers.Where(v => v.Taken).OrderBy(v => v.TakenOnDay).ToList();
        for (int i = 0; i < chiamati.Count; i++)
        {
            var v = chiamati[i];
            var t = WorldBuilder.Group("Lumino di " + v.Name, s.vivi);
            t.position = Alto(s, "scomparsi") + Vector3.forward * .2f * i;
            CounterTools.Part(t, "Vetro", new Vector3(0, .045f, 0), new Vector3(.07f, .09f, .07f), new Color(.5f, .08f, .06f));
            var f = CounterTools.Part(t, "Fiamma", new Vector3(0, .11f, 0), new Vector3(.018f, .035f, .018f), Color.white);
            f.GetComponent<Renderer>().sharedMaterial = WorldBuilder.Mat(new Color(1f, .5f, .15f), true);
            CounterSpot.Add(t, new Vector3(0, .07f, 0), new Vector3(.16f, .18f, .16f),
                () => "Lumino di " + v.Name, () => UIKit.Toast($"{BottegheTesti.Lumino}«{v.Name}, giorno {v.TakenOnDay}»."));
        }

        if (Botteghe.Messa(Giorno, ora) && !Botteghe.Preso(S, Botteghe.Chiesa) && !UIKit.MenuOpen && S.Botteghe.Segna(S.Day, "predica"))
            ParlaParroco();
    }

    void ParlaParroco()
    {
        int atto = Story.Act(S.Day);
        string testo = Botteghe.Messa(Giorno, Ora)
            ? BottegheTesti.Predica(atto, S.Botteghe.TotaleOfferte, S.Villagers.Count(v => v.Taken))
            : BottegheTesti.Parroco(atto);
        UIKit.Choices("Don Mario", testo, new[] { "Amen" }, _ => { }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    void Confessione()
    {
        if (Botteghe.Preso(S, Botteghe.Chiesa)) { UIKit.Toast(BottegheTesti.ConfessionaleVuoto, 6); return; }
        var scelte = BottegheTesti.Colpe.Append("Alzati").ToArray();
        UIKit.Choices("Il confessionale", BottegheTesti.ConfessionaleApre, scelte, i =>
        {
            if (i < BottegheTesti.Colpe.Length)
                UIKit.Choices("Don Mario", BottegheTesti.Penitenza(i, Story.Act(S.Day)), new[] { "Alzati" }, _ => { }, UIKit.Page.Dialogue, UIKit.CloseMenu);
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    // ---------------------------------------------------------------- offerte

    void Prendi(int t)
    {
        bool stesso = moneta && taglio == t;
        Posa();
        if (stesso) return;
        if (!S.Money.CanAfford(Cassa.Tagli[t])) { UIKit.Toast(StoryTexts.NoMoney); return; }
        taglio = t;
        moneta = CounterTools.Money(Mani.holdPosition, t, Vector3.zero);
        moneta.localRotation = Quaternion.Euler(-70, 0, 0);
    }

    void Posa()
    {
        if (moneta) Destroy(moneta.gameObject);
        moneta = null;
    }

    // le lire si spendono solo infilandole: uscendo di chiesa tornano nel borsellino
    void Moneta()
    {
        if (moneta && (!chiesa.Contiene(WorldAnchors.Player.position) || Mani.IsHoldingItem())) Posa();
    }

    void Infila()
    {
        if (!moneta) { UIKit.Toast("Prima prendi una moneta dal borsellino."); return; }
        if (!S.Botteghe.Offri(S, Cassa.Tagli[taglio])) { UIKit.Toast(StoryTexts.NoMoney); return; }
        Posa();
        UIKit.Toast("Cade sul fondo della cassetta.");
    }

    void Registro()
    {
        var o = S.Botteghe.Offerte;
        string righe = o.Count == 0 ? "La pagina è bianca."
            : string.Join("\n", o.Skip(Mathf.Max(0, o.Count - 10)).Select(x => $"Giorno {x.giorno}    L. {HUD.Lire(x.lire)}"))
              + $"\n\nIn tutto    L. {HUD.Lire(S.Botteghe.TotaleOfferte)}";
        UIKit.Choices("Registro delle offerte", righe, new[] { "Chiudi" }, _ => { }, UIKit.Page.Book, UIKit.CloseMenu);
    }
}
