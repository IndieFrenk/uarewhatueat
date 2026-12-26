public enum Luogo { Fuori, Casa, Chiesa, Bar, ExCinema }

/// <summary>
/// La giornata a spostamenti fisici: l'orologio, il cartello, dove comincia la sera, la scuola, la cena, il letto.
/// Logica pura: il giocatore ci va da solo, qui si dice cosa succede quando arriva. Lo stato sta in GameState.Clues.
/// </summary>
public static class Giornata
{
    // --- il fine settimana: sabato 21 mezza giornata, domenica 22 chiuso ---
    public const int Sabato = 6, Domenica = 7;
    /// <summary>Affitto e bollette del giorno: metà il sabato, niente la domenica. Il riposo non deve punire chi gioca bene.
    /// Niente nemmeno i primi tre giorni: i clienti sono pochi (Clientela) e il mese deve rendere come prima.</summary>
    public static int CostiFissi(int giorno, int base_) => giorno <= 3 || giorno == Domenica ? 0 : giorno == Sabato ? base_ / 2 : base_;

    public static bool BottegaAperta(int giorno, GamePhase p) =>
        giorno != Domenica && !(giorno == Sabato && p != GamePhase.Morning && p != GamePhase.ShopMorning);

    public const float FineOrologio = 23.9f;     // il giorno cambia solo andando a letto
    public const float RitardoMessa = .75f;      // ore di gioco dopo la campana
    public const float RientroTardi = 2.5f;      // dopo, Giulia a casa dorme già

    /// <summary>La giornata dura il doppio in tempo reale: l'orologio va a metà, e chi conta in secondi veri (i clienti) divide per questo.</summary>
    public const float Passo = .5f;

    /// <summary>Velocità dell'orologio: piena a bottega aperta, lenta nei momenti di respiro.</summary>
    public static float Ritmo(GamePhase p, int giorno, float ora, bool aperto)
    {
        if (ora >= FineOrologio || giorno >= GameState.LastDay) return 0;
        if (giorno == 1 && p == GamePhase.Morning) return .1f * Passo; // la prima mattina si guarda in giro con calma
        switch (p)
        {
            case GamePhase.ShopMorning:
            case GamePhase.ShopAfternoon: return (aperto ? 1 : .5f) * Passo;
            case GamePhase.Bar: return .5f * Passo;
            default: return .2f * Passo;
        }
    }

    static bool DiGiorno(GamePhase p) =>
        p == GamePhase.Morning || p == GamePhase.ShopMorning || p == GamePhase.Lunch || p == GamePhase.ShopAfternoon;

    /// <summary>Le sole cose che succedono da sole, a orario: nessuno resta fermo perché non ha fatto qualcosa.</summary>
    public static GamePhase Scadenza(GamePhase p, int giorno, float ora, float pranzo, float riapertura, float chiusura)
    {
        if (giorno >= GameState.LastDay || !DiGiorno(p)) return p;
        if (ora >= chiusura) return GamePhase.Evening;
        if (giorno == Sabato && p == GamePhase.ShopMorning && ora >= pranzo) return GamePhase.Lunch;
        if (p == GamePhase.Morning && ora >= pranzo) return GamePhase.Lunch;
        if (p == GamePhase.ShopMorning && ora >= riapertura) return GamePhase.ShopAfternoon; // pranzo saltato
        return p;
    }

    /// <summary>Si gira il cartello sulla porta: fase che ne segue. Null se a quest'ora non serve a niente.</summary>
    /// <remarks>Chiudere di buon mattino non è il pranzo: si resta in mattina, altrimenti riaprendo l'orologio salta alle 15:30.</remarks>
    public static GamePhase? Cartello(GamePhase p, bool aperto, int giorno, float ora = 24, float pranzo = 0)
    {
        if (giorno >= GameState.LastDay || !DiGiorno(p) || !BottegaAperta(giorno, p)) return null;
        switch (p)
        {
            case GamePhase.Morning: return GamePhase.ShopMorning;
            case GamePhase.ShopMorning: return aperto && ora >= pranzo - 1 ? GamePhase.Lunch : GamePhase.ShopMorning;
            default: return GamePhase.ShopAfternoon;
        }
    }

    // ---------- la sera ----------
    public static bool Serale(GamePhase p) => p == GamePhase.Evening || p == GamePhase.Bar;

    /// <summary>La serata che comincia perché il giocatore è arrivato lì. Null se non ne comincia nessuna.</summary>
    public static Sera? SeraDelLuogo(GameState s, Luogo l, bool conLei)
    {
        if (s.Phase != GamePhase.Evening || s.Day >= GameState.LastDay || Natale.SeraDi(s, s.Day) != null) return null;
        if (l == Luogo.Chiesa && conLei) return Sera.Novena;
        if (l == Luogo.Bar) return Sera.Bar;
        if (l == Luogo.ExCinema && !conLei && s.Day >= Fede.GiornoApertura) return Sera.ExCinema;
        return null;
    }

    /// <summary>Perché la porta non si apre. Null se si entra.</summary>
    public static string Rifiuto(GameState s, Luogo l, bool conLei)
    {
        if (l == Luogo.ExCinema && conLei) return "Giulia si ferma sulla soglia. Ti tira via per la mano.";
        var sera = Natale.SeraDi(s, s.Day);
        if (!Serale(s.Phase) || sera == null || l == Luogo.Casa || l == Luogo.Fuori) return null;
        var stesso = sera == Sera.Novena ? Luogo.Chiesa : sera == Sera.Bar ? Luogo.Bar : sera == Sera.ExCinema ? Luogo.ExCinema : Luogo.Casa;
        return l == stesso ? null : "È tardi: stanno chiudendo.";
    }

    // ---------- la messa: si vive, non si guarda ----------
    /// <summary>Quanto dura, in ore di gioco. Chi arriva tardi ne ha già persa un pezzo; mai oltre la fine dell'orologio.</summary>
    public static float DurataMessa(float inizio, bool mezzanotte) =>
        System.Math.Max(.05f, System.Math.Min(mezzanotte ? 1.3f : 1f, FineOrologio - .05f - inizio));

    /// <summary>La frase che conta arriva quando ti siedi, o comunque a metà della funzione.</summary>
    public static bool OraDellaFrase(float avanzamento, bool seduto) => seduto || avanzamento >= .5f;

    // ---------- cena e letto ----------
    public static bool Cenato(GameState s) => s.Clues.Contains($"cena:{s.Day}");

    public static bool GiuliaDorme(float ora, float campana, bool conLei) => !conLei && ora >= campana + RientroTardi;

    /// <summary>La cena di stasera, una volta sola. Se la sera non è ancora di nessuno, è di Giulia.</summary>
    public static string Cenare(GameState s, Cena cena)
    {
        if (!s.Clues.Add($"cena:{s.Day}")) return null;
        Natale.ScegliSera(s, Sera.Giulia);
        return Natale.Cenare(s, cena);
    }

    /// <summary>Si va a letto: chi non ha cenato ha saltato la cena.</summary>
    public static void Coricarsi(GameState s)
    {
        Natale.ScegliSera(s, Sera.Giulia);
        Cenare(s, Cena.Saltata);
    }

    // ---------- la scuola ----------
    /// <summary>Giulia ha la cartella e aspetta di essere accompagnata.</summary>
    public static bool AspettaScuola(GameState s) =>
        s.Day <= Giulia.UltimoGiornoScuola && s.Daughter != null && !s.Daughter.Taken
        && (s.Phase == GamePhase.Morning || s.Phase == GamePhase.ShopMorning) && !s.Clues.Contains($"scuola:{s.Day}");

    /// <summary>È a scuola: per mano (contenta) o da sola (un po' delusa).</summary>
    public static bool VaAScuola(GameState s, bool daSola)
    {
        if (!AspettaScuola(s) || !s.Clues.Add($"scuola:{s.Day}")) return false;
        s.Daughter.Fiducia = Fede.Limita(s.Daughter.Fiducia + (daSola ? -.01f : .01f), 0, 1);
        return true;
    }

    /// <summary>Dove sta Giulia quando non è per mano.</summary>
    public static Giulia.Posto DoveGiulia(GameState s)
    {
        if (s.Day <= Giulia.UltimoGiornoScuola && (s.Phase == GamePhase.Morning || s.Phase == GamePhase.ShopMorning))
            return s.Clues.Contains($"scuola:{s.Day}") ? Giulia.Posto.Scuola : Giulia.Posto.Casa;
        return Giulia.Dove(s.Day, s.Phase);
    }

    /// <summary>La riga del quaderno: cosa resta da fare, senza segnaposto in giro.</summary>
    public static string Appunto(GameState s, bool aperto)
    {
        if (s.Day >= GameState.LastDay) return "È Natale. Cucinare quello che si può, poi sedersi a tavola.";
        if (PrimoGiorno.Riga(s) is string passo) return passo;
        if (AspettaScuola(s)) return "Portare Giulia a scuola, giù per Via Manzoni.";
        if (Serale(s.Phase))
            return Natale.SeraDi(s, s.Day) == null ? "È suonata la campana. La sera è dove vai; Giulia viene se le dai la mano."
                : Cenato(s) ? "A letto." : "La cena, poi a letto.";
        if (!BottegaAperta(s.Day, s.Phase))
            return s.Day == Domenica ? "Domenica. La bottega resta chiusa: messa, Giulia, chi vuoi tu."
                : "Sabato pomeriggio: la bottega è chiusa. Il tempo è vostro.";
        return aperto ? "La bottega è aperta. Si chiude dal cartello sulla porta." : "La bottega è chiusa. Si apre dal cartello sulla porta.";
    }
}
