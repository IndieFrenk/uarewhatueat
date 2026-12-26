/// <summary>Battute di botteghe, chiesa e setta. Solo dati; nessuna rivelazione sul mistero.</summary>
public static class BottegheTesti
{
    public static string Saluto(string id, int atto) => id switch
    {
        "rosa" => atto == 1 ? "«Il pane è di stamattina. Il forno lo tengo io, finché qualcuno non se ne ricorda un altro.»"
            : atto == 2 ? "«Faccio meno pagnotte. Non mi va di buttarle.»" : "«Accendo il forno lo stesso. Se lo lascio freddo è peggio.»",
        "macellaio" => atto == 1 ? "«Salsiccia di casa, finocchietto e peperoncino. Roba che si riconosce.»"
            : atto == 2 ? "«Taglio per chi resta. La mano va da sola.»" : "«Di come dormo non ne parliamo. Quanta ne volevi?»",
        "fioraia" => atto == 1 ? "«Fiori per la chiesa, verdura per chi ha fame. È lo stesso orto.»"
            : atto == 2 ? "«Le erbe prendile fresche. Secche non sanno di niente.»" : "«Vendo più fiori che cavoli, in questi giorni. Non mi piace.»",
        _ => "«Dite pure.»"
    };

    public static string Cliente(int atto) =>
        atto == 1 ? "«Due cose e scappo.»" : atto == 2 ? "«Faccio la spesa presto, prima che faccia buio.»" : "«Compro per uno. Ancora non mi abituo.»";

    public const string Assente = "Il banco è scoperto. Lasci le lire nella ciotola.";
    public static string Chiuso(string nome, string orari)
    {
        string stato = nome.StartsWith("La ") ? "chiusa" : "chiuso";
        return $"{nome} è {stato}.\n{orari}";
    }
    public const string Buio = "Luci spente, serranda giù. Nessuno ha cambiato il cartello.";

    // ---------------------------------------------------------------- chiesa
    // Don Mario resta fedele a Gesù: per lui la «chiamata» è qualcosa di malvagio e falso, non il paradiso.

    public static string Predica(int atto, int totaleOfferte, int chiamati, int presenti, bool vistoDallaSetta)
    {
        string panche = presenti <= 2 ? "Le panche sono quasi tutte vuote. La voce rimbomba.\n\n"
            : presenti <= 5 ? "Ci sono posti vuoti che a novembre non lo erano.\n\n" : "";
        string parola = chiamati == 0 ? "«Gesù non porta via nessuno di notte. Diffidate di chi promette il cielo senza la croce.»"
            : atto < 3 ? "«Dicono che sono andati in paradiso. Io dico di no. Quello che li prende non viene da Dio.»"
            : "«Leggo i nomi piano, per non saltarne nessuno. Non li ha chiamati il Signore. Liberaci dal male.»";
        string offerte = totaleOfferte == 0 ? "«La cassetta fa poco rumore. Non vi rimprovero.»"
            : totaleOfferte < 40000 ? "«Grazie a chi ha messo qualcosa. Il tetto non si ripara con le intenzioni.»"
            : "«Qualcuno è stato generoso. Il Signore vede, ma non si compra niente, qui: manco il perdono.»";
        string setta = vistoDallaSetta ? "\n\nAlza gli occhi su di te.\n\n«E qualcuno porta le sue lire anche a chi predica il falso.»" : "";
        // Pr 23,3 e Gv 6,35 (Diodati, ammodernata)
        string lettura = atto < 3 ? "«Dal Vangelo di Giovanni. Io sono il pane della vita: chi viene a me non avrà fame.»"
            : "«Dai Proverbi. Non desiderare i suoi cibi: sono pane di menzogna.»";
        return panche + "Don Mario posa le mani sul leggio.\n\n" + lettura + "\n\n" + parola + "\n\n" + offerte + setta;
    }

    public static string Parroco(int atto) =>
        atto == 1 ? "«La porta è aperta, figliolo. Quella gente nuova sorride troppo.»"
        : atto == 2 ? "«Accendi un lume, se ti va. Non ferma niente, ma ti ricordi da che parte stai.»"
        : "«Siamo rimasti in pochi. Prego lo stesso, e sorveglio.»";

    public const string ConfessionaleVuoto = "La tendina è tirata. Dall'altra parte della grata non c'è nessuno.";
    public const string ConfessionaleApre = "Dietro la grata, il respiro di Don Mario. «Ti ascolto.»";
    public static readonly string[] Colpe = { "«Vendo cose che non darei a mia figlia.»", "«Bevo troppo.»", "«Ho paura per Giulia.»" };

    public static string Penitenza(int colpa, int atto) => colpa switch
    {
        0 => "«Ognuno campa del suo banco. Guardati in coscienza cosa ci metti. Tre Ave Maria.»",
        1 => "«Il vino consola mezz'ora. La bambina resta sveglia di più. Torna a casa presto, stasera.»",
        _ => atto < 3 ? "«Quelli campano sulla paura. Non dargli retta: tienila vicina e prega con lei.»"
            : "Per un pezzo non parla. «Anch'io ho paura, figliolo. Ma non è Dio che viene la notte. Stalle vicino.»"
    };

    public const string Lumino = "Un lumino per chi è stato portato via. Sul biglietto, di pugno di Don Mario: «Liberaci dal male». ";

    // ---------------------------------------------------------------- setta
    // Solo adulti: qui Giulia non entra e non si nomina. Allusioni, niente di esplicito.

    // [proposta] nomi segnaposto della setta e dei predicatori: si cambiano solo qui
    public const string SettaNome = "Le Fronti Pulite";
    public static readonly string[] Predicatori = { "Fratello Elia", "Signora Nives" };

    public static string PredicaSetta(int atto) =>
        atto == 1 ? "«Quel segno vi pesa, lo so. Si leva: mangiate, bevete, fatevi abbracciare. Chi si nega tutto resta pesante.»"
        : atto == 2 ? "«I primi saliti avevano la fronte pulita, li avete visti. Stringetevi, riempitevi il piatto: il cielo non vuole gente a digiuno.»"
        : "«Restano poche notti. Non fatevi trovare segnati. Venite stasera, c'è il torrone. Il pudore lasciatelo col cappotto.»";

    public static string Predicatore(int atto) =>
        atto < 3 ? "«Benvenuto, fratello. Qui nessuno le chiede di rinunciare a niente.»"
        : "«Lei vende quello che serve a salire, e non sale? Ci pensi.»";

    public const string Rinfresco = "Vassoi di merendine ancora nella plastica, bicchieri di vino già pieni.";
    public const string Festa = "Luci basse, il giradischi gracchia. Si balla stretti. Qualcuno ride troppo forte.";

    public static string InFesta(string nome, int n) => (n % 4) switch
    {
        0 => nome + " ti sfiora il braccio. «Balli, bottegaio? Da vedovo si diventa rigidi.»",
        1 => nome + ": «Qui nessuno chiede con chi torni a casa.»",
        2 => nome + " ha le guance accese. «Mi gira la testa. Dicono che è la grazia.»",
        _ => nome + " sposta il cuscino accanto a sé. «Siediti. Il resto viene da sé.»"
    };

    public const string Catino = "Acqua profumata in un catino di smalto. Attorno, asciugamani usati.";
    public const string Lavato = "Ti bagni la fronte. L'acqua sa di rose e di vino. Nello specchio dell'acqua non cambia niente.";
}
