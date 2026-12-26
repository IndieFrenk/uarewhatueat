using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Giulia, la figlia. Mangia dolci di nascosto (più se ci sono in negozio e se il padre la lascia sola),
/// lascia segnali al mattino, e dal giorno 3 regala disegni delle fronti (pezzi della scritta).
/// </summary>
public class Daughter : Interactable
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(Daughter)).AddComponent<Daughter>();

    GameState s;
    internal int sweetsLastNight, sweetsTotal, drawings;
    int fruitDay;

    Villager Data => s.Daughter;

    void Start()
    {
        s = GameState.Current;
        if (MorningSave.Loaded is MorningSave save)
        {
            sweetsLastNight=save.sweets;
            sweetsTotal=save.totalSweets;
            drawings=save.drawings;
        }
        if (WorldAnchors.HomeSpawn == null) { Destroy(gameObject); return; }
        transform.position = WorldAnchors.HomeSpawn.position + new Vector3(-1.5f, 0f, 1.8f);
        transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(WorldAnchors.HomeSpawn.position-transform.position, Vector3.up));
        VillageFigure.Build(gameObject,Data,true);
        gameObject.AddComponent<PerMano>();
        s.DayEnding += OnDayEnding;
        s.PhaseChanged += OnPhase;
    }

    void OnDestroy()
    {
        if (s == null) return;
        s.DayEnding -= OnDayEnding;
        s.PhaseChanged -= OnPhase;
    }

    public override string Prompt => Aspetta ? "Dalle la mano" : "Parla con Giulia";

    // con la cartella la mattina, col cappotto la sera
    bool Aspetta => !PerMano.Tenuta && (Giornata.AspettaScuola(s) || s.Phase == GamePhase.Evening && Natale.SeraDi(s, s.Day) == null);
    public override bool CanInteract => Data != null && !Data.Taken && s.Phase != GamePhase.Night;

    public override bool UsabileConOggetto => true;

    public override void Interact()
    {
        var mani = WorldAnchors.Player.GetComponent<PlayerInteraction>();
        if (mani.IsHoldingItem()) { Regala(mani); return; }
        if (Aspetta) { PerMano.Prendi(); return; }
        if (PranzoScena.InCorso) { GetComponent<VillageFigure>().Parla(Cose.Seduto ? "Buon Natale, papà." : "Ho fame. Che c'è di buono?"); return; }
        string body = Mood() + "\n\n«" + Fumetto.Riga(Data, Contesto.Saluto) + "»";
        var voci = new List<(string nome, System.Action fa)>
        {
            (PerMano.Tenuta ? "Lasciale la mano" : "Dalle la mano", () => { if (PerMano.Tenuta) PerMano.Lascia(); else PerMano.Prendi(); }),
            (NovenaScena.InCorso ? "Guardala" : "Parlate un po'", () => { if (NovenaScena.InCorso) UIKit.Toast("Si accorge che la guardi e ti fa la linguaccia."); else if (!Parlata.Apri("figlia", "Giulia", GetComponent<VillageFigure>())) UIKit.Toast("Disegna zitta. Ne riparlate domani."); }),
            ("Guardale la fronte", () => UIKit.Toast(Forehead(Data.Mark), 5f)),
            ("Chiedile cosa ha mangiato", () => { var r = WhatAte(); UIKit.Toast(r, 5f); Fumetto.Versi(GetComponent<VillageFigure>(), r, false); }),
            ("Dalle un frutto", GiveFruit),
        };
        // in casa, a bottega chiusa: il tempo per stare insieme
        if (!GlobalConfig.Instance.isShopOpen && !Giulia.FattoOggi(s) && GameFlow.LuogoDi(transform.position) == Luogo.Casa)
            voci.Add(("Facciamo qualcosa insieme", GameFlow.Io.Insieme));
        voci.Add(("Chiudi", () => { }));
        UIKit.Choices("Giulia", body, voci.ConvertAll(v => v.nome).ToArray(), i => voci[i].fa(), UIKit.Page.Dialogue, UIKit.CloseMenu);
        Fumetto.Versi(GetComponent<VillageFigure>(), body);
    }

    string Mood()
    {
        int nightsHome = s.Day - 1 - s.NightsDaughterAlone;
        string mood = Natale.Indisposta(s) ? "Non ti guarda quasi. «Gli altri hanno il panettone.»" : "Ti racconta del presepe, a pezzi.";
        return $"Giulia, otto anni. {mood}";
    }

    string Forehead(float mark) =>
        mark >= 0.7f ? "Il segno è netto, scuro, come disegnato col pennino." :
        mark >= 0.5f ? (Natale.SegnoCambiato(s) < 0 ? "Il segno c'è, ma è più chiaro di ieri." : Natale.SegnoCambiato(s) > 0 ? "Il segno c'è, un po' più scuro di ieri." : "Il segno c'è, ma non è molto scuro.") :
        mark >= MarkRules.VisibleThreshold ? "Il segno è quasi sparito. Devi avvicinarti per vederlo." :
        "Non c'è più. La fronte è liscia, pulita. Troppo pulita.";

    string WhatAte()
    {
        var pasto = Natale.UltimoPasto(s);
        if (sweetsLastNight == 0 && pasto != Natale.Pasto.Rifiutata) // se ha rifiutato il piatto, qualcosa di nascosto l'ha mangiato
            return pasto == Natale.Pasto.Vera ? "«La pasta, papà. E basta.» Ti sembra vero."
                : pasto == Natale.Pasto.Confezionata ? "«Le merendine e il surgelato. Quello che mi hai dato tu.» Ti sembra vero."
                : pasto == Natale.Pasto.Saltata ? "«Una merendina. Non c'era altro.» Lo dice senza guardarti."
                : "«La vaschetta, papà. E basta.» Ti sembra vero."; // la sera del 15, nel prologo
        int nightsHome = s.Day - 1 - s.NightsDaughterAlone;
        bool sincere = s.Day >= s.Par.giornoSincera && nightsHome >= GlobalConfig.Instance.daughterNightsHome;
        return sincere
            ? "Abbassa gli occhi. «Le merendine dello scaffale in fondo. A volte ne prendo una di nascosto.»"
            : "«Niente.» Si pulisce le dita sulla gonna, in fretta.";
    }

    // Il cibo portato a casa: uno al giorno, oltre alla cena.
    void Regala(PlayerInteraction mani)
    {
        var p = mani.GetHeldItem().Product;
        if (p == null || p.Kind == FoodKind.Alcohol || p.Kind == FoodKind.Tobacco) { UIKit.Toast("Non è roba per lei."); return; }
        if (mani.GetHeldItem().Freschezza == Freschezza.Scaduto) { UIKit.Toast("È andato a male."); return; }
        if (!s.Botteghe.Segna(s.Day, "regalo")) { UIKit.Toast("Ha già mangiato quello che le hai portato oggi."); return; }
        mani.Consuma();
        Data.EatenToday.Add(p.Kind);
        UIKit.Toast($"Le dai da mangiare: {p.Name}.");
    }

    void GiveFruit()
    {
        if (fruitDay == s.Day) { UIKit.Toast("Ne ha già avuto uno oggi. Lo tiene sul comodino."); return; }
        fruitDay = s.Day;
        Data.EatenToday.Add(FoodKind.Natural);
        UIKit.Toast("Le dai una mela. La mangia piano, guardandoti.");
        if (s.Day >= s.Par.giornoDisegni && drawings < 3
            && s.Rng.NextDouble() < GlobalConfig.Instance.daughterDrawProbability
            && Story.AddFragment("disegno di Giulia " + (drawings + 1)))
        {
            drawings++;
            s.Clues.Add("disegno_giulia");
            UIKit.Toast("Ti dà un disegno: la fronte della maestra, con dei segni copiati con cura.", 5f);
        }
    }

    void OnDayEnding()
    {
        sweetsLastNight = 0;
        if (Data == null || Data.Taken) return;
        sweetsLastNight = Natale.Dolci(s, GlobalConfig.Instance.daughterSweetProbability);
        sweetsTotal += sweetsLastNight;
    }

    static readonly string[] signs =
    {
        "Nello zaino di Giulia: carte di caramelle, piegate piccole piccole.",
        "La scatola delle merendine in magazzino è più leggera di ieri.",
        "Sul cuscino di Giulia, briciole di cioccolato.",
    };

    void OnPhase(GamePhase p)
    {
        if (p != GamePhase.Morning || Data == null || Data.Taken) return;
        ShowMorningSigns();
    }

    internal void ShowMorningSigns()
    {
        if (sweetsLastNight > 0) UIKit.Toast(signs[(sweetsTotal - 1) % signs.Length], 6f, true);
        else if (!Data.HasVisibleMark) UIKit.Toast("Giulia dorme ancora. Le guardi la fronte: niente segno.", 6f, true);
    }
}
