using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Ingressi di prova (in Play): ogni scena da sola, con giorno, finale e piatti forzabili.</summary>
public static class Prove
{
    static void Ricomincia() => SceneManager.LoadSceneAsync(SceneManager.GetActiveScene().buildIndex);

    static void Giorno(int g) { UIKit.CloseMenu(); GameState.Current.Day = g; }

    /// <summary>Porta l'orologio alla campana: la sera poi si fa a piedi.</summary>
    public static void Sera(int giorno = 5) { Giorno(giorno); TimeManager.SetClock(GameFlow.Campana); }

    public static void Novena(int giorno = 1) 
    {
        Sera(giorno);
        if (!BottegheScena.DaScena(Botteghe.Chiesa, out _, out _, out var dentro, out _, out _)) return;
        GameState.Current.SetPhase(GamePhase.Evening);
        PerMano.Prendi();
        Door.TeleportPlayer(dentro); // la messa comincia perché si è arrivati, come nel gioco
    }

    public static void ExCinema(int giorno = 6)
    {
        Sera(giorno);
        if (!BottegheScena.DaScena(Botteghe.Setta, out _, out _, out var dentro, out _, out _)) return;
        GameState.Current.SetPhase(GamePhase.Evening);
        PerMano.Lascia();
        Door.TeleportPlayer(dentro);
    }

    /// <summary>presenti = quante delle cinque ricette sono riuscite.</summary>
    public static void SabatoNelBosco() => FineSettimana.Prova(false);
    public static void Rifugio() => FineSettimana.Prova(true);

    public static void Pranzo(int presenti = 3, Finale? finale = null)
    {
        Giorno(Natale.UltimoGiorno);
        var nomi = new[] { "Pane di grano", "Maccheroni al ferretto", "Stocco alla mammolese", "Cicoria di campo", "Nacatole" };
        var piatti = GameState.Current.Villagers.Take(5).Select((v, i) => new PiattoTavola { Chi = v.Id, Nome = nomi[i], Presente = i < presenti }).ToList();
        Regia.Avvia(PranzoScena.Pranzo(Ricomincia, piatti, finale));
    }

    public static void Passeggiata(Finale finale = Finale.Passeggiata) { Giorno(Natale.UltimoGiorno); Regia.Avvia(PasseggiataScena.Passeggia(finale, Ricomincia)); }

    public static void Macello() { Giorno(6); Regia.Avvia(FinaleScena.Macello(Ricomincia)); }

    public static void Epilogo(Finale finale = Finale.Passeggiata) { Giorno(Natale.UltimoGiorno); Regia.Avvia(FinaleScena.Epilogo(finale, Ricomincia)); }

#if UNITY_EDITOR
    const string M = "Prove Natale/";
    [UnityEditor.MenuItem(M + "Sabato nel bosco")] static void SB() { if (Application.isPlaying) SabatoNelBosco(); }
    [UnityEditor.MenuItem(M + "Rifugio")] static void RF() { if (Application.isPlaying) Rifugio(); }
    [UnityEditor.MenuItem(M + "Sera")] static void A() { if (Application.isPlaying) Sera(); }
    [UnityEditor.MenuItem(M + "Novena giorno 1")] static void B() { if (Application.isPlaying) Novena(); }
    [UnityEditor.MenuItem(M + "Novena mezzanotte")] static void C() { if (Application.isPlaying) Novena(9); }
    [UnityEditor.MenuItem(M + "Ex cinema giorno 6")] static void I() { if (Application.isPlaying) ExCinema(); }
    [UnityEditor.MenuItem(M + "Pranzo")] static void D() { if (Application.isPlaying) Pranzo(); }
    [UnityEditor.MenuItem(M + "Passeggiata (persa)")] static void E() { if (Application.isPlaying) Passeggiata(); }
    [UnityEditor.MenuItem(M + "Passeggiata (tavola)")] static void F() { if (Application.isPlaying) Passeggiata(Finale.Tavola); }
    [UnityEditor.MenuItem(M + "Passeggiata (tavola lunga)")] static void G() { if (Application.isPlaying) Passeggiata(Finale.TavolaLunga); }
    [UnityEditor.MenuItem(M + "Primo della lista")] static void H() { if (Application.isPlaying) Macello(); }
#endif
}
