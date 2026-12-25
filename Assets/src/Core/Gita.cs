/// <summary>Il sabato a funghi: lo stato della gita sta tutto negli indizi (così si salva). Senza spazi = non va nel quaderno.</summary>
public static class Gita
{
    public const int Buoni = 4, Cattivi = 2, PerPerderla = 2;

    public const string RigaRifugio = "Nel casotto sopra il paese quelli delle Fronti Pulite provano il sorriso, fermi, tutti uguali.";

    public static string Raccolto(int giorno) => "funghi:" + giorno;
    public static bool Proponibile(GameState s) =>
        s.Day == Giornata.Sabato && s.Phase == GamePhase.Lunch && s.Daughter != null && !s.Daughter.Taken && !Accettata(s);
    public static bool Accettata(GameState s) => s.Clues.Contains("gita:si");
    public static bool Persa(GameState s) => s.Clues.Contains("gita:persa") && !s.Clues.Contains("gita:trovata");
    public static bool VistoRifugio(GameState s) => s.Clues.Contains(RigaRifugio);

    public static void Accetta(GameState s) { if (Proponibile(s)) s.Clues.Add("gita:si"); }

    /// <summary>Un fungo buono nel cestino. Vero se è il momento in cui lei si allontana.</summary>
    public static bool Raccogli(GameState s, int presi)
    {
        s.Clues.Add(Raccolto(s.Day));
        return presi >= PerPerderla && !s.Clues.Contains("gita:persa");
    }

    public static void Perdi(GameState s) => s.Clues.Add("gita:persa");

    public static void Trova(GameState s) { if (Persa(s)) s.Clues.Add("gita:trovata"); }

    /// <summary>Si fa notte, si va lontano o si cambia giorno: torna comunque. Nessun vicolo cieco.</summary>
    public static bool TornaDaSola(GameState s, float distanza) =>
        Persa(s) && (s.Phase != GamePhase.Lunch || s.Day != Giornata.Sabato || distanza > 90);

    public static bool VediRifugio(GameState s) => Persa(s) && s.Clues.Add(RigaRifugio);
}
