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
        s.DayEnding += OnDayEnding;
        s.PhaseChanged += OnPhase;
    }

    void OnDestroy()
    {
        if (s == null) return;
        s.DayEnding -= OnDayEnding;
        s.PhaseChanged -= OnPhase;
    }

    public override string Prompt => "Parla con Giulia";
    public override bool CanInteract => Data != null && !Data.Taken && s.Phase != GamePhase.Night;

    public override bool UsabileConOggetto => true;

    public override void Interact()
    {
        var mani = WorldAnchors.Player.GetComponent<PlayerInteraction>();
        if (mani.IsHoldingItem()) { Regala(mani); return; }
        string body = Mood() + "\n\n«" + Fumetto.Riga(Data, Contesto.Saluto) + "»";
        UIKit.Choices("Giulia", body, new[] { "Parlate un po'", "Guardale la fronte", "Chiedile cosa ha mangiato", "Dalle un frutto", "Chiudi" }, i =>
        {
            if (i == 0)
            {
                if (!Parlata.Apri("figlia", "Giulia", GetComponent<VillageFigure>())) UIKit.Toast("Disegna zitta. Ne riparlate domani.");
            }
            else if (i == 1) UIKit.Toast(Forehead(Data.Mark), 5f);
            else if (i == 2) { var risposta = WhatAte(); UIKit.Toast(risposta, 5f); Fumetto.Versi(GetComponent<VillageFigure>(), risposta, false); }
            else if (i == 3) GiveFruit();
        },UIKit.Page.Dialogue,UIKit.CloseMenu);
        Fumetto.Versi(GetComponent<VillageFigure>(), body);
    }

    string Mood()
    {
        int nightsHome = s.Day - 1 - s.NightsDaughterAlone;
        string mood = s.NightsDaughterAlone > nightsHome ? "Non ti guarda quasi. Ti aspettava ieri sera." : "Ti racconta della scuola, a pezzi.";
        return $"Giulia, otto anni. {mood}";
    }

    string Forehead(float mark) =>
        mark >= 0.7f ? "Il segno è netto, scuro, come disegnato col pennino." :
        mark >= 0.5f ? (s.Day >= 2 ? "Il segno c'è, ma è più chiaro di ieri." : "Il segno c'è, ma non è molto scuro.") :
        mark >= MarkRules.VisibleThreshold ? "Il segno è quasi sparito. Devi avvicinarti per vederlo." :
        "Non c'è più. La fronte è liscia, pulita. Troppo pulita.";

    string WhatAte()
    {
        if (sweetsLastNight == 0) return "«La pasta, papà. E basta.» Ti sembra vero.";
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
        bool sweetsInShop = false;
        foreach (var kv in s.Stock)
            if (kv.Value > 0 && Catalog.Get(kv.Key)?.Sweet == true) { sweetsInShop = true; break; }
        if (!sweetsInShop) return;
        float p = GlobalConfig.Instance.daughterSweetProbability + 0.1f * s.NightsDaughterAlone;
        if (s.Rng.NextDouble() >= p) return;
        sweetsLastNight = s.Rng.Next(1, GlobalConfig.Instance.daughterSweets + 2);
        sweetsTotal += sweetsLastNight;
        for (int i = 0; i < sweetsLastNight; i++) Data.EatenToday.Add(FoodKind.Industrial);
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
