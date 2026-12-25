using System;

/// <summary>Parametri del mese. Stanno in Core per i test; GlobalConfig li espone nell'inspector.</summary>
[Serializable]
public class ParametriMese
{
    // --- prese ---
    public int giorniProtetti = 7;                       // protagonista e figlia al sicuro fino a questo giorno
    public float[] presaPerSettimana = { .02f, .07f, .13f, .3f };
    public int[] maxPresiEntro = { 1, 3, 6, 9 };         // totale cumulato a fine settimana (su 12)
    public float tettoMarchio = .008f;                   // rischio massimo per notte col segno visibile
    public float tettoFamiglia = .002f;
    public int vittorioDalGiorno = 22;                   // prima non lo prendono: serve all'alleanza
    // --- setta e discorsi ---
    public float[] forzaSetta = { .006f, .026f, .034f, .038f };
    public float frenoAlleanza = .3f;
    public float passoDiscorso = .14f;
    public int discorsiAlGiorno = 1;                     // uno in più se si fida molto
    public int fedeliPerAlleanza = 4;
    // --- figlia ---
    public int giornoSincera = 10;
    public int giornoDisegni = 9;
}

/// <summary>L'isolamento: una «malattia» di cui parlano solo i comunicati. Tutto dipende dal giorno.</summary>
public static class Quarantena
{
    public const int GiornoConfini = 9;

    /// <summary>I posti di blocco sono su: dal paese non si esce.</summary>
    public static bool Attiva(int giorno) => giorno >= GiornoConfini;

    /// <summary>0 niente, 1 avvisi, 2 confini chiusi, 3 coprifuoco e niente assembramenti, 4 inasprimento.</summary>
    public static int Livello(int giorno) =>
        giorno < 5 ? 0 : giorno < GiornoConfini ? 1 : giorno < 12 ? 2 : giorno < 19 ? 3 : giorno < 23 ? 4 : giorno < 25 ? 2 : 4;

    public static int MaxClienti(int giorno, int normale) => Livello(giorno) >= 3 ? Math.Min(2, normale) : Livello(giorno) == 2 ? Math.Min(3, normale) : normale;
    public static float ChiusuraNegozio(int giorno, float normale) => Livello(giorno) >= 3 ? Math.Min(19f, normale) : normale;
    public static float ChiusuraBar(int giorno, float normale) => Livello(giorno) >= 3 ? Math.Min(22.5f, normale) : normale;
    /// <summary>Dal blocco passa solo il camion: il fresco rincara di questa quota.</summary>
    public static float RincaroFresco(int giorno) => Attiva(giorno) ? .08f : 0f;
    /// <summary>In chiesa non ci si può radunare. La setta si raduna lo stesso.</summary>
    public static bool ChiesaVietata(int giorno) => Livello(giorno) >= 3;

    static readonly string[] comunicati =
    {
        "Nessun comunicato. Il radiogiornale parla della lira e del campionato.",
        "Voci dal distributore: in città qualcuno si è ammalato. Niente di ufficiale.",
        "La corriera salta una corsa. «Motivi tecnici», dice il cartello.",
        "In farmacia sono finite le mascherine da imbianchino. Nessuno sa perché le cerchino.",
        "ASL: si raccomanda di lavarsi le mani. Non è specificato per quale motivo.",
        "Prefettura: non esiste alcuna malattia. Chi ne parla la diffonde.",
        "Primo avviso: i sintomi della malattia sono stanchezza, inappetenza e altri da definire.",
        "L'altoparlante: evitare spostamenti non necessari. La necessità sarà valutata dopo lo spostamento.",
        "I confini comunali sono chiusi. Posti di blocco sulla provinciale e al ponte. È per la vostra salute.",
        "Il blocco non è un blocco. È un accesso regolamentato al non uscire.",
        "Il camion dei confezionati è autorizzato: la merce sigillata non si ammala.",
        "Coprifuoco al tramonto. Il tramonto è fissato dalla prefettura alle ore 19.",
        "Vietati gli assembramenti di culto. Le riunioni di purificazione non risultano essere culto.",
        "I letti vuoti vanno dichiarati entro le ore 12 come «degenze domiciliari non reperibili».",
        "Il numero dei malati è stabile. Il numero dei residenti è in revisione.",
        "Si consiglia un'alimentazione a lunga conservazione. Il fresco può portare la malattia.",
        "Rettifica: il fresco non porta la malattia. Si sconsiglia comunque di coltivarlo.",
        "I manifesti di ieri sono annullati. Fanno fede quelli di domani.",
        "Inasprimento: in bottega due persone alla volta, compreso chi è preoccupato.",
        "È vietato affacciarsi dopo il coprifuoco. È particolarmente vietato guardare verso la valle.",
        "La popolazione risponde con grande senso di responsabilità. La parte che risponde.",
        "Chi è stanco delle regole è pregato di compilare il modulo sulla stanchezza.",
        "Allentamento! Da oggi si può uscire di casa per rientrarvi.",
        "Allentamento confermato. I posti di blocco restano per celebrarlo.",
        "L'allentamento è sospeso per eccesso di allentati.",
        "La malattia è in regressione. I guariti non sono al momento visibili.",
        "Si prega di non contare le sedie vuote: il conteggio spetta alle autorità.",
        "Ultimo comunicato: la situazione è normale. Restate dove siete. Buon appetito.",
    };

    public static string Comunicato(int giorno) => comunicati[Math.Max(1, Math.Min(giorno, comunicati.Length)) - 1];
}

/// <summary>Un fatto piccolo e diverso ogni giorno del mese. Senza nomi: chiunque può essere già sparito.</summary>
public static class Calendario
{
    static readonly string[] fatti =
    {
        "Lunedì. Il camion lascia un volantino: «confezioni famiglia a metà prezzo».",
        "Il TG trasmette a scatti. Sul ripetitore, dicono, ci sono i corvi.",
        "Il portalettere passa e non lascia niente. Neanche le bollette.",
        "Al distributore la pompa è a secco fino a nuovo avviso.",
        "Sui muri sono comparsi volantini senza firma: «FRONTI PULITE, CUORI LEGGERI».",
        "Al bar gira la voce di due forestieri che offrono da bere a tutti.",
        "Domenica. Le campane suonano. In piazza qualcuno parla più forte delle campane.",
        "Predica in piazza: un uomo vestito di bianco promette il paradiso senza rinunce.",
        "I carabinieri montano due transenne sul ponte. «Esercitazione», dicono.",
        "Il camion arriva scortato. Porta il doppio dei dolci e niente verdura.",
        "Apre la sala delle Fronti Pulite, nell'ex cinema. Stasera musica.",
        "Un funerale senza salma: nella bara ci sono un cappello e una fotografia.",
        "Festa patronale. La statua fa il giro del paese portata da chi è rimasto.",
        "Domenica. All'ex cinema si balla dalle dieci del mattino.",
        "Una donna in bianco passa casa per casa con un vassoio di paste in busta.",
        "In bottega trovi sotto la porta un biglietto: «Non venderci più quella roba». Senza firma.",
        "La cabina telefonica inghiotte il gettone e restituisce un fruscio.",
        "La scuola chiude «per disinfestazione». Il cartello è scritto a mano.",
        "Offerta del camion: tre cartoni di vino al prezzo di uno.",
        "Stanotte la luce sulla valle è passata due volte. I cani non hanno abbaiato.",
        "Domenica. Sul sagrato avanzano sedie. Dall'ex cinema arrivano risate.",
        "In piazza hanno bruciato le vecchie ricette di famiglia: «zavorre», le chiamano.",
        "I manifesti annunciano la riapertura. La gente si veste bene per niente.",
        "La corriera arriva fino al posto di blocco, fa manovra e torna indietro vuota.",
        "Un'intera fila di finestre resta chiusa. Sul davanzale, il latte di ieri.",
        "Le Fronti Pulite annunciano l'ultima festa: «domenica nessuno resterà fuori».",
        "Il camion non riparte. L'autista dorme al volante, col segno che non ha.",
        "Ultima domenica. Il paese trattiene il fiato.",
    };

    public static string Fatto(int giorno) => fatti[Math.Max(1, Math.Min(giorno, fatti.Length)) - 1];
}
