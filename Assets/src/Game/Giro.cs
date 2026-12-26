using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Il lavoro dei mezzi: le consegne davanti alle porte di chi non puo' uscire e la cassa del fornitore
/// al posto di blocco di ponente, da caricare sul cassone. Le regole stanno in Core/Consegne.cs.
/// </summary>
public sealed class Giro : MonoBehaviour
{
    const float RaggioMezzo = 10f;

    static Giro io;
    List<Consegne.Consegna> oggi = new List<Consegne.Consegna>();
    readonly List<GameObject> casse = new List<GameObject>();
    int giorno;
    Vector3 fornitore;
    bool ritirato, avvisato;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () =>
    {
        if (GameObject.Find("Area giocabile")) io = new GameObject("Giro delle consegne").AddComponent<Giro>();
    };

    static string Nome(string id) => GameState.Current.Find(id)?.Name ?? id;
    static string Riga(Consegne.Consegna c) => $"{Nome(c.Chi)}: {c.Quantita} × {Catalog.Get(c.Prodotto).Name}";

    /// <summary>Quel che resta da portare, per chi sale sull'apecar.</summary>
    public static string Promemoria() => io && io.oggi.Count > 0 ? "\nDa consegnare · " + string.Join(" · ", io.oggi.Select(Riga)) : "";

    /// <summary>Per il quaderno: cosa, a chi, dove.</summary>
    public static string Quaderno() => io ? string.Concat(io.oggi.Select(c => $"\nDa portare · {Riga(c)}, {c.Dove}.")) : "";

    void Start()
    {
        // la cassa del fornitore sta al posto di blocco di ponente, sul ciglio dalla parte del paese
        var posto = Isolamento.Posti[0];
        var fuori = new Vector3(posto.FuoriX, 0, posto.FuoriZ);
        var p = new Vector3(posto.X, 0, posto.Z) - fuori * 2.5f + new Vector3(-fuori.z, 0, fuori.x) * 3.4f;
        p.y = Canolo.GroundAt(p.x, p.z);
        fornitore = p;
        Cassa(p, () => ritirato ? null : $"Ritira la spesa del fornitore  L. {HUD.Lire(Prezzo())}", Ritira);
    }

    GameObject Cassa(Vector3 pos, System.Func<string> scritta, System.Action uso)
    {
        var t = Mezzo.Modello("cassa_consegna", transform, Vector3.zero);
        t.position = pos;
        CounterSpot.Add(t, new Vector3(0, .25f, 0), new Vector3(.7f, .55f, .55f), scritta, uso);
        return t.gameObject;
    }

    void Update()
    {
        var s = GameState.Current;
        if (s == null) return;
        if (giorno != s.Day)
        {
            giorno = s.Day; ritirato = avvisato = false;
            foreach (var c in casse) Destroy(c);
            casse.Clear();
            oggi = Consegne.DelGiorno(GlobalConfig.Instance.villageSeed, s.Day, s.Villagers.Where(v => !v.Taken).Select(v => v.Id).ToList());
            foreach (var c in oggi)
            {
                var casa = VillageRoutine.Homes.First(h => h.Who == c.Chi);
                float x = casa.DoorX + .6f;
                var consegna = c;
                GameObject cassa = null;
                cassa = Cassa(new Vector3(x, Canolo.GroundAt(x, -.75f), -.72f),
                    () => "Bussa e lascia la spesa · " + Riga(consegna), () => Consegna(consegna, cassa));
                cassa.GetComponentInChildren<CounterSpot>().ConOggetto = true; // si può bussare con la spesa in mano
                var lume = new GameObject("Lume alla porta").AddComponent<Light>(); // la casa si riconosce
                lume.transform.SetParent(cassa.transform, false);
                lume.transform.position = new Vector3(casa.DoorX, Canolo.GroundAt(casa.DoorX, -.75f) + 2.3f, -1f);
                lume.type = LightType.Point; lume.color = new Color(1, .7f, .35f); lume.range = 5; lume.intensity = 3;
                casse.Add(cassa);
            }
        }
        if (!avvisato && s.Phase == GamePhase.ShopMorning && oggi.Count > 0)
        {
            avvisato = true;
            UIKit.Toast(string.Join("\n", oggi.Select(c => $"{c.Motivo} Vuole {c.Quantita} × {Catalog.Get(c.Prodotto).Name}.\nSta {c.Dove}. Alla porta c'è il lume acceso.")), 14, true);
        }
    }

    // Vale la merce sul cassone o sul portapacchi fermi li' vicino, o posata accanto alla cassetta.
    void Consegna(Consegne.Consegna c, GameObject cassa)
    {
        var porta = cassa.transform.position;
        var merce = ShopItem.All.Where(i => i.productId == c.Prodotto && i.Freschezza != Freschezza.Scaduto &&
            (i.isBeingHeld || Mezzo.Carico(i) && (i.transform.position - porta).sqrMagnitude < RaggioMezzo * RaggioMezzo ||
             i.isPlaced && (i.transform.position - porta).sqrMagnitude < 4)).Take(c.Quantita).ToList();
        if (merce.Count == 0)
        {
            UIKit.Toast($"Servono {c.Quantita} × {Catalog.Get(c.Prodotto).Name}: in mano, o sul mezzo fermo qui vicino.");
            return;
        }
        var s = GameState.Current;
        var kind = Catalog.Get(c.Prodotto).Kind;
        var chi = s.Find(c.Chi);
        foreach (var item in merce)
        {
            chi.EatenToday.Add(kind);
            if (kind == FoodKind.Natural) s.NaturalSoldTotal++; else s.IndustrialSoldTotal++;
            item.isBeingHeld = false; // se era in mano, PlayerInteraction la lascia
            item.gameObject.SetActive(false);
            Destroy(item.gameObject);
        }
        c.Quantita -= merce.Count;
        ShopStock.Refresh();
        if (c.Quantita > 0) { UIKit.Toast($"{chi.Name} prende. Ne mancano {c.Quantita}."); return; }
        s.Clues.Add($"consegnata:{s.Day}:{c.Chi}");
        PrimoGiorno.Segna(s, PrimoGiorno.Passo.Consegna);
        s.Money.Earn(c.Paga);
        oggi.Remove(c);
        Destroy(cassa);
        UIKit.Toast($"{chi.Name} ringrazia da dietro la porta.   + L. {HUD.Lire(c.Paga)}");
    }

    int Prezzo() => Consegne.Fornitore(giorno).Sum(id => TruckOrders.UnitCost(Catalog.Get(id)));

    void Ritira()
    {
        var ape = Mezzo.Tutti.FirstOrDefault(m => m.Id == "apecar");
        if (!ape || (ape.transform.position - fornitore).sqrMagnitude > RaggioMezzo * RaggioMezzo) { UIKit.Toast("Porta qui l'apecar: c'è da caricare."); return; }
        var lista = Consegne.Fornitore(giorno);
        if (ape.Capienza - ape.Merce.Count() < lista.Count) { UIKit.Toast("Nel cassone non ci sta."); return; }
        var s = GameState.Current;
        int prezzo = Prezzo();
        if (s.Money.Savings < prezzo) { UIKit.Toast("I soldi non bastano."); return; }
        s.Money.Spend(prezzo);
        foreach (var id in lista) ape.Aggiungi(Catalog.Get(id));
        ritirato = true;
        UIKit.Toast($"{lista.Count} {(lista.Count == 1 ? "pezzo" : "pezzi")} nel cassone.   − L. {HUD.Lire(prezzo)}");
    }
}
