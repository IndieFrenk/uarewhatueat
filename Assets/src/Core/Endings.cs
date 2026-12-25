/// <summary>I testi dei quattro finali. Chi vince lo decide Natale.Decidi; qui c'è solo quello che si legge.</summary>
public static class Endings
{
    public const string TitoloNero = "YOU ARE WHAT YOU EAT";

    public static bool Decoded(GameState s) => s.SymbolFragments >= GameState.FragmentsToDecode;

    public static string Title(Finale f) =>
        f == Finale.Passeggiata ? "La passeggiata" : f == Finale.PrimoDellaLista ? "Il primo della lista"
        : f == Finale.Tavola ? "La tavola" : "La tavola lunga";

    public static string Body(Finale f, GameState s)
    {
        string t;
        switch (f)
        {
            case Finale.Passeggiata:
                t = "Dopo pranzo, la passeggiata. Giulia corre avanti nella neve.\n"
                  + "Poi la luce. Le impronte vanno avanti ancora per sei passi, piccole, e si fermano.\n"
                  + Natale.SettaDopo[0] + "\n"
                  + "Il giorno dopo il telegiornale parla di strade riaperte. Tu guardi la sua foto sul mobile.";
                break;
            case Finale.PrimoDellaLista:
                t = "Ti svegli in un posto freddo e bianco. Ganci, bilance, un banco più lungo del tuo.\n"
                  + "Alla parete una lista con le fotografie, in ordine di consegna. La tua ha già una riga sopra.\n"
                  + "La seconda è di Giulia.";
                break;
            case Finale.Tavola:
                t = "Passeggiate piano, per mano. La luce si ferma su di voi, sulla sua fronte, sulla tua.\n"
                  + "Poi passa oltre.\nIn paese le finestre accese si contano su una mano. A casa c'è il posto di Anna, con la foto.";
                break;
            default:
                t = "La luce passa sopra il paese e non trova niente da prendere.\n"
                  + "Tornati dalla passeggiata bussano: si aggiungono sedie, qualcuno ha portato il pane.\n"
                  + "Il posto di Anna resta il suo.";
                break;
        }
        if (f != Finale.PrimoDellaLista && s.Alleanza == Discorsi.AlleanzaRiuscita)
            t += "\n\nDon Mario e Vittorio litigano ancora, seduti alla stessa tavola.";
        if (Decoded(s)) t += "\n\nSulla fronte degli altri, finalmente leggibile: «non commestibile».";
        return t;
    }
}
