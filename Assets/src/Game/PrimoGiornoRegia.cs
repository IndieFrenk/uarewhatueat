using UnityEngine;
using Passo = PrimoGiorno.Passo;

/// <summary>
/// Guarda cosa fa il giocatore il primo giorno (e le consegne il secondo), segna i passi di Core/PrimoGiorno.cs
/// e mette in basso il pensiero del passo corrente: una volta, poi un promemoria se si resta fermi.
/// </summary>
public sealed class PrimoGiornoRegia : MonoBehaviour
{
    const float Mostra = 9, Promemoria = 45, ApertoSenzaClienti = 90;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(PrimoGiornoRegia)).AddComponent<PrimoGiornoRegia>();

    Passo? passo;
    float visto, fermo, aperto; // secondi a comandi liberi
    bool scritto;
    Vector3 sveglia;
    ShopItem inMano;
    NPCManager clienti;

    void Update()
    {
        var s = GameState.Current;
        var p = WorldAnchors.Player;
        if (s == null || s.Day > 2 || !p || GlobalConfig.Instance == null) return;
        if (UIKit.MenuOpen || Regia.InScena || Door.Occupata) { Cancella(); return; }
        Guarda(s, p.position);

        var ora = PrimoGiorno.Corrente(s);
        if (ora != passo) { Cancella(); passo = ora; visto = fermo = 0; sveglia = p.position; }
        if (passo is not Passo corrente) return;
        visto += Time.deltaTime;
        fermo += Time.deltaTime;
        if (fermo > Promemoria) fermo = 0;
        bool promemoria = visto > Promemoria;
        if (fermo < Mostra) Scrivi(PrimoGiorno.Pensiero(corrente, promemoria) + Tasto(corrente));
        else Cancella();
        // i pensieri che dicono soltanto qualcosa passano da soli
        if (visto > Mostra && (corrente == Passo.Campana || corrente == Passo.Camion)) PrimoGiorno.Segna(s, corrente);
    }

    void Guarda(GameState s, Vector3 io)
    {
        void Se(bool fatto, Passo x) { if (fatto && !PrimoGiorno.Fatto(s, x)) PrimoGiorno.Segna(s, x); }
        var cfg = GlobalConfig.Instance;
        if (s.Day == 2) { Se(s.PendingOrder.Count > 0 && s.Phase == GamePhase.Morning, Passo.Ordine); return; }

        Se(passo == Passo.Sveglia && (io - sveglia).sqrMagnitude > 1.5f, Passo.Sveglia);
        Se(s.Clues.Contains("scuola:1"), Passo.Giulia);
        var porta = WorldAnchors.ShopEntrance;
        Se(passo == Passo.Bottega && porta && (io - porta.position).sqrMagnitude < 64, Passo.Bottega);
        Se(cfg.isShopOpen, Passo.Apri);

        var mano = ShopItem.All.Find(i => i.isBeingHeld);
        Se(mano, Passo.Prendi);
        Se(!mano && inMano && inMano.isPlaced && !ShopStock.InStoreroom(inMano.transform.position), Passo.Scaffale);
        inMano = mano;
        Se(PrimoGiorno.Fatto(s, Passo.Scaffale) && !ShopItem.All.Exists(i => i.isPlaced && !i.HasPrice() && !ShopStock.InStoreroom(i.transform.position)), Passo.Prezzo);
        // chi il prezzo non lo mette non resta senza clienti per sempre
        if (cfg.isShopOpen) aperto += Time.deltaTime;
        Se(aperto > ApertoSenzaClienti, Passo.Prezzo);

        if (!clienti) clienti = FindAnyObjectByType<NPCManager>();
        Se(clienti && clienti.Queue.Count > 0 && clienti.Queue[0].AtFront, Passo.Cliente);
        Se(s.Money.EarnedToday > 0, Passo.Resto);
        Se(s.PendingOrder.Count > 0, Passo.Ordine);
        Se(s.Phase == GamePhase.ShopAfternoon && !cfg.isShopOpen, Passo.Chiusura);
        Se(Giornata.Cenato(s), Passo.Cena);
    }

    // il tasto compare a parte, solo dove senza non si capisce
    static string Tasto(Passo p)
    {
        var a = p == Passo.Prendi ? Azione.Usa : p == Passo.Scaffale ? Azione.Posa : p == Passo.Prezzo ? Azione.Prezzo : (Azione?)null;
        return a is Azione azione ? $"   [{Tasti.Nome(azione)}]" : "";
    }

    void Scrivi(string testo) { scritto = true; Regia.Didascalia(testo); }

    // la didascalia è di tutti: si cancella solo quella scritta da qui, e non sotto una scena
    void Cancella()
    {
        if (!scritto) return;
        scritto = false;
        if (!Regia.InScena) Regia.Didascalia("");
    }
}
