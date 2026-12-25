using System.Collections.Generic;

// PROVVISORIO: solo per compilare. All'unione viene sostituito dal file vero, non metterci logica.
public enum Sera { Novena, Bar, ExCinema }
public enum Portata { Confezionata, Povera, Vera }
public enum Finale { Passeggiata, PrimoDellaLista, Tavola, TavolaLunga }
public class PiattoTavola { public string Chi, Nome; public bool Presente; }

public static class Natale
{
    public const int UltimoGiorno = 10;
    public const int GiornoEpilogo = 11;
    public static int Data(int giorno) => 15 + giorno;
    public static string DataScritta(int giorno) => Data(giorno) + " dicembre 1996";
    public static void ScegliSera(GameState s, Sera sera) { }
    public static Sera? SeraDi(GameState s, int giorno) => null;
    public static List<string> AllaNovena(GameState s, int giorno) => new List<string>();
    public static List<PiattoTavola> Piatti(GameState s) => new List<PiattoTavola>();
    public static void AggiungiPiatto(GameState s, string chi) { }
    public static Portata Pranzo(GameState s) => Portata.Povera;
    public static void Mangia(GameState s) { }
    public static Finale Decidi(GameState s) => Finale.Passeggiata;
}
