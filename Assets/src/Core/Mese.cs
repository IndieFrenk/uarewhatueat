using System;

/// <summary>Parametri dei dieci giorni. Stanno in Core per i test; GlobalConfig li espone nell'inspector.</summary>
[Serializable]
public class ParametriMese
{
    // --- prese, notte per notte (dal 16 al 24 dicembre) ---
    public float[] presaPerNotte = { 0f, .05f, .1f, .16f, .2f, .24f, .28f, .32f, .36f };
    public int[] maxPresiEntro = { 0, 1, 2, 3, 5, 6, 7, 8, 9 };   // totale cumulato (su 12)
    public int[] minSenzaSegno = { 0, 0, 1, 2, 4, 5, 6, 8, 9 };   // chi ha il segno debole non aspetta la sorte
    public float segnoSaldo = .72f;                      // da qui in su il calendario non ti tocca
    public float tettoMarchio = .006f;                   // rischio massimo per notte col segno visibile
    public int maxPresiAlleanza = 4;                     // con la tavola comune riuscita
    public int vittorioDalGiorno = 9;                    // prima non lo prendono: serve all'alleanza
    // --- setta e discorsi ---
    public float[] forzaSetta = { .02f, .06f, .08f, .09f };
    public float frenoAlleanza = .3f;
    public float passoDiscorso = .16f;
    public int discorsiAlGiorno = 1;                     // uno in più se si fida molto
    public int fedeliPerAlleanza = 4;
    // --- figlia ---
    public int giornoSincera = 5;
    public int giornoDisegni = 4;
}

/// <summary>L'isolamento: una «malattia» di cui parlano solo i comunicati. Tutto dipende dal giorno.</summary>
public static class Quarantena
{
    public const int GiornoConfini = 5;

    /// <summary>I posti di blocco sono su: dal paese non si esce.</summary>
    public static bool Attiva(int giorno) => giorno >= GiornoConfini;

    /// <summary>0 niente, 1 avvisi, 2 confini chiusi, 3 coprifuoco e niente assembramenti, 4 inasprimento.</summary>
    public static int Livello(int giorno) =>
        giorno < 4 ? 0 : giorno < GiornoConfini ? 1 : giorno < 7 ? 2 : giorno < 9 ? 3 : 4;

    public static int MaxClienti(int giorno, int normale) => Livello(giorno) >= 3 ? Math.Min(2, normale) : Livello(giorno) == 2 ? Math.Min(3, normale) : normale;
    public static float ChiusuraNegozio(int giorno, float normale) => Livello(giorno) >= 3 ? Math.Min(19f, normale) : normale;
    public static float ChiusuraBar(int giorno, float normale) => Livello(giorno) >= 3 ? Math.Min(22.5f, normale) : normale;
    /// <summary>Dal blocco passa solo il camion: il fresco rincara di questa quota.</summary>
    public static float RincaroFresco(int giorno) => Attiva(giorno) ? .08f : 0f;
    /// <summary>In chiesa non ci si può radunare. La setta si raduna lo stesso.</summary>
    public static bool ChiesaVietata(int giorno) => Livello(giorno) >= 3;

    static readonly string[] comunicati =
    {
        "Nessun comunicato. Il radiogiornale parla della tredicesima e del torrone.",
        "ASL: si raccomanda di consumare prodotti sigillati, di lotto certificato.",
        "Prefettura: non esiste alcuna malattia. I residenti saranno comunque sottoposti a verifica di idoneità.",
        "Primo avviso: la malattia si riconosce da macchie in fronte. Chi le ha è pregato di non preoccuparsi: è non conforme.",
        "I confini comunali sono chiusi per la sicurezza delle feste. La merce in entrata è esente da scadenza. Per quella in uscita vale il termine stabilito.",
        "I letti vuoti vanno dichiarati come «partite già ritirate». Errata: «degenze non reperibili».",
        "Vietati gli assembramenti di culto. Si ricorda ai residenti di conservarsi al fresco e di non agitarsi.",
        "Controllo qualità casa per casa. Presentarsi con la fronte scoperta. Gli idonei riceveranno un omaggio.",
        "Ultimo lotto in preparazione. La scadenza è fissata al 25 dicembre. Buone feste e buon appetito.",
        "Buon Natale. La verifica di conformità si conclude oggi.",
    };

    public static string Comunicato(int giorno) => comunicati[Math.Max(1, Math.Min(giorno, comunicati.Length)) - 1];

    /// <summary>Il comunicato del mattino: da una radio finché non montano gli altoparlanti.</summary>
    public static string Annuncio(int giorno) =>
        giorno <= 1 ? Comunicato(1) : !Attiva(giorno) ? $"Da una finestra, la radio: «{Comunicato(giorno)}»" : $"Altoparlante: «{Comunicato(giorno)}»";
}

/// <summary>Un fatto piccolo e diverso ogni giorno. Senza nomi: chiunque può essere già sparito.</summary>
public static class Calendario
{
    static readonly string[] fatti =
    {
        "Lunedì 16. Comincia la Novena. Il camion lascia un volantino: «cesti di Natale a metà prezzo».",
        "Martedì 17. Al bar girano due forestieri vestiti di bianco che offrono da bere a tutti.",
        "Mercoledì 18. Sui muri volantini senza firma: «FRONTI PULITE, CUORI LEGGERI».",
        "Giovedì 19. Apre la sala delle Fronti Pulite, nell'ex cinema. Luminarie fino a tardi.",
        "Venerdì 20. Due posti di blocco, al ponte e sulla provinciale. «Per la sicurezza delle feste».",
        "Sabato 21. Il camion arriva scortato: il doppio dei panettoni e niente verdura.",
        "Domenica 22. Sul sagrato avanzano sedie. Dall'ex cinema arrivano risate.",
        "Lunedì 23. In piazza bruciano i vecchi ricettari: «zavorre», li chiamano.",
        "Martedì 24, la Vigilia. Nevica. Poche finestre accese.",
        "Mercoledì 25. Natale. Le campane suonano anche per chi non c'è.",
    };

    public static string Fatto(int giorno) => fatti[Math.Max(1, Math.Min(giorno, fatti.Length)) - 1];
}
