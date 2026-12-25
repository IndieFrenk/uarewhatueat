/// <summary>Battute di botteghe e chiesa. Solo dati; nessuna rivelazione sul mistero.</summary>
public static class BottegheTesti
{
    public static string Saluto(string id, int atto) => id switch
    {
        "rosa" => atto == 1 ? "«Il pane è di stamattina. Il forno lo tengo io, finché qualcuno non se ne ricorda un altro.»"
            : atto == 2 ? "«Faccio meno pagnotte. Non mi va di buttarle.»" : "«Accendo il forno lo stesso. Se lo lascio freddo è peggio.»",
        "macellaio" => atto == 1 ? "«Salsiccia di casa, finocchietto e peperoncino. Roba che si riconosce.»"
            : atto == 2 ? "«Taglio per chi resta. La mano va da sola.»" : "«Non mi chiedere come dormo. Chiedimi quanta ne vuoi.»",
        "fioraia" => atto == 1 ? "«Fiori per la chiesa, verdura per chi ha fame. È lo stesso orto.»"
            : atto == 2 ? "«Le erbe prendile fresche. Secche non sanno di niente.»" : "«Vendo più fiori che cavoli, questa settimana. Non mi piace.»",
        _ => "«Dite pure.»"
    };

    public static string Cliente(int atto) =>
        atto == 1 ? "«Due cose e scappo.»" : atto == 2 ? "«Faccio la spesa presto, prima che faccia buio.»" : "«Compro per uno. Ancora non mi abituo.»";

    public const string Assente = "Il banco è scoperto. Lasci le lire nella ciotola.";
    public static string Chiuso(string nome, string orari) => $"{nome} è chiuso.\n{orari}";
    public const string Buio = "Luci spente, serranda giù. Nessuno ha cambiato il cartello.";

    // ---------------------------------------------------------------- chiesa

    public static string Predica(int atto, int totaleOfferte, int chiamati)
    {
        string offerte = totaleOfferte == 0 ? "«La cassetta, questa settimana, fa poco rumore. Non vi rimprovero.»"
            : totaleOfferte < 10000 ? "«Grazie a chi ha messo qualcosa. Il tetto non si ripara con le intenzioni.»"
            : "«Qualcuno è stato generoso. Il Signore vede. Ma non fa i conti come noi: non si compra niente, qui.»";
        string parola = chiamati == 0 ? "«Preghiamo per il paese e per chi ha il raccolto nei campi.»"
            : atto < 3 ? "«Preghiamo per chi è stato chiamato. E lasciate il posto sulla panca: è il loro.»"
            : "«Leggo i nomi piano. Sono diventati tanti, e non voglio saltarne nessuno.»";
        return "Don Mario posa le mani sul leggio.\n\n" + parola + "\n\n" + offerte;
    }

    public static string Parroco(int atto) =>
        atto == 1 ? "«La porta è aperta, figliolo. Anche per chi non crede di averne bisogno.»"
        : atto == 2 ? "«Accendi un lume, se ti va. Non cambia i disegni del Signore. Cambia chi lo accende.»"
        : "«Prego ancora. Più piano.»";

    public const string ConfessionaleVuoto = "La tendina è tirata. Dall'altra parte della grata non c'è nessuno.";
    public const string ConfessionaleApre = "Dietro la grata, il respiro di Don Mario. «Ti ascolto.»";
    public static readonly string[] Colpe = { "«Vendo cose che non darei a mia figlia.»", "«Bevo troppo.»", "«Ho paura per Giulia.»" };

    public static string Penitenza(int colpa, int atto) => colpa switch
    {
        0 => "«Ognuno campa del suo banco. Guardati in coscienza cosa ci metti. Tre Ave Maria.»",
        1 => "«Il vino consola mezz'ora. La bambina resta sveglia di più. Torna a casa presto, stasera.»",
        _ => atto < 3 ? "«Chi è segnato dal Signore gli sta a cuore. Guardala, e ringrazia.»"
            : "Silenzio lungo. «Anch'io ho paura, figliolo. Stalle vicino. Altro non so dirti.»"
    };

    public const string Lumino = "Un lumino acceso. Sotto, un biglietto: ";
}
