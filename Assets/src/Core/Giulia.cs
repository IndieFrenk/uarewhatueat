using System;
using System.Linq;

/// <summary>Le giornate di Giulia: dov'è, chi è rimasto a giocare, cosa si fa insieme. Logica pura, stato in GameState.Clues.</summary>
public static class Giulia
{
    public enum Posto { Letto, Scuola, Compiti, Bottega, Strada, Casa }
    /// <summary>Parla: si ascolta. Ritmo: E a tempo. Tieni: E premuto. Momento: E al momento giusto.</summary>
    public enum Tipo { Parla, Ritmo, Tieni, Momento }

    public class Passo
    {
        public Tipo Tipo; public string Cosa, Lei; public float Secondi;
    }

    public class Attivita
    {
        public string Id, Nome; public bool Cucina; public Passo[] Passi;
        public float Secondi => Passi.Sum(p => p.Secondi);
    }

    public const int UltimoGiornoScuola = 6; // sabato 21
    public const float FiduciaInsieme = .06f, FiduciaSaltata = .02f;

    // ---------- la giornata ----------
    public static Posto Dove(int giorno, GamePhase fase)
    {
        bool scuola = giorno <= UltimoGiornoScuola;
        switch (fase)
        {
            case GamePhase.Night: return Posto.Letto;
            case GamePhase.Morning: return Posto.Casa;
            case GamePhase.ShopMorning: return scuola ? Posto.Scuola : giorno % 2 == 0 ? Posto.Bottega : Posto.Strada;
            case GamePhase.Lunch: return Posto.Casa;
            case GamePhase.ShopAfternoon: return giorno % 3 == 0 ? Posto.Strada : giorno % 3 == 1 ? Posto.Compiti : Posto.Bottega;
            default: return Posto.Casa;
        }
    }

    public static string CosaFa(GameState s)
    {
        switch (Dove(s.Day, s.Phase))
        {
            case Posto.Letto: return "Dorme.";
            case Posto.Scuola: return "È a scuola.";
            case Posto.Compiti: return s.Day <= UltimoGiornoScuola ? "Fa i compiti al tavolo di cucina." : "Disegna al tavolo di cucina.";
            case Posto.Bottega: return "Disegna dietro il banco.";
            case Posto.Strada: return Rimasti(s.Day).Length > 1 ? "Gioca in strada con gli altri." : "Salta la corda, quasi da sola.";
            default: return "È a casa.";
        }
    }

    // ---------- i bambini: si vede solo che mancano ----------
    public class Bambino
    {
        public string Nome, Traccia; public int Ultimo; // ultimo giorno in cui c'è
    }

    public static readonly Bambino[] Bambini =
    {
        new Bambino { Nome = "Totò", Ultimo = 2, Traccia = "Il banco vicino alla finestra oggi era vuoto." },
        new Bambino { Nome = "Mariella", Ultimo = 3, Traccia = "Per terra c'è una corda per saltare. Nessuno la raccoglie." },
        new Bambino { Nome = "Rocchino", Ultimo = 5, Traccia = "La mamma di Rocchino dice che è dai nonni." },
        new Bambino { Nome = "Saverio", Ultimo = 7, Traccia = "Il pallone di Saverio è fermo sotto la fontana." },
        new Bambino { Nome = "Nina", Ultimo = 99, Traccia = "" },
    };

    public static Bambino[] Rimasti(int giorno) => Bambini.Where(b => giorno <= b.Ultimo).ToArray();
    /// <summary>La cosa lasciata da chi manca da meno: null finché ci sono tutti. Dopo, lei quel nome non lo dice più.</summary>
    public static string Traccia(int giorno) => Bambini.Where(b => giorno > b.Ultimo).Select(b => b.Traccia).LastOrDefault();

    // ---------- chiudere prima ----------
    public static bool Chiuso(GameState s) => s.Clues.Contains($"chiuso:{s.Day}");
    public static bool PuoChiudere(GameState s) =>
        !Chiuso(s) && s.Daughter != null && !s.Daughter.Taken && (s.Phase == GamePhase.ShopMorning || s.Phase == GamePhase.ShopAfternoon);
    public static bool Chiudi(GameState s) => PuoChiudere(s) && s.Clues.Add($"chiuso:{s.Day}");
    public static void Riapri(GameState s) => s.Clues.Remove($"chiuso:{s.Day}");
    public static bool FattoOggi(GameState s) => s.Clues.Any(c => c.StartsWith($"insieme:{s.Day}:"));

    // ---------- calendario e ingredienti ----------
    /// <summary>Null se oggi si può cucinare, altrimenti il perché.</summary>
    public static string Manca(GameState s, string id)
    {
        int data = Natale.Data(s.Day);
        if (id == "nacatole" && data != 23) return "Le nacatole si fanno il 23.";
        if (id == "zeppole" && data != 24) return "Le zeppole si fanno la Vigilia.";
        // farina e lievito di Rosa: pane, maccheroni, zeppole
        if ((id == "pane" || id == "maccheroni" || id == "zeppole") && !Natale.SiPuoFare(s, "pane"))
            return "Manca la farina di Rosa, e il suo lievito.";
        if (id != "zeppole" && !Natale.SiPuoFare(s, id)) return "Manca " + Natale.Ricetta(id).Ingrediente + ".";
        return null;
    }

    public static bool LievitoDaCurare(GameState s) => s.Clues.Contains("dispensa:pane") && !s.Clues.Contains($"lievito:{s.Day}");
    public static bool CuraLievito(GameState s) => LievitoDaCurare(s) && s.Clues.Add($"lievito:{s.Day}");

    /// <summary>Riga in più per il quaderno di Anna, che si sporca di farina cucinando.</summary>
    public static string NotaFarina(GameState s)
    {
        int n = s.Clues.Count(c => c.StartsWith("farina:"));
        return n == 0 ? "" : n < 3 ? "C'è un'impronta di farina, piccola." : "Le pagine sono bianche di farina. Impronte grandi e piccole.";
    }

    // ---------- fine di un'attività ----------
    /// <summary>bravura 0..1: non si perde mai. Saltata: il piatto riesce, i momenti con lei no.</summary>
    public static string Concludi(GameState s, string id, float bravura, bool saltata)
    {
        var a = Trova(id);
        if (a.Cucina)
        {
            Natale.AggiungiPiatto(s, id);
            s.Clues.Add($"farina:{id}");
        }
        if (s.Clues.Add($"insieme:{s.Day}:{id}"))
            s.Daughter.Fiducia = Fede.Limita(s.Daughter.Fiducia + (saltata ? FiduciaSaltata : FiduciaInsieme), 0, 1);
        return saltata ? "«Hai già fatto tutto tu.»" : Commento(s, a, bravura);
    }

    public static string Commento(GameState s, Attivita a, float bravura)
    {
        string primo = !a.Cucina ? (bravura > .6f ? "«Ancora cinque minuti!»" : "«Domani la facciamo meglio.»")
            : bravura > .75f ? "«È come quello di mamma.»" : bravura > .4f ? "«Un po' storto. Va bene lo stesso.»" : "«È bruttissimo. Lo mangio io.»";
        string poi = s.Daughter.Mark < .5f ? "«Mi prude qui, sulla fronte.»"
            : Natale.Umore(s) < 0 ? "«Ieri sera non c'eri.»"
            : Rimasti(s.Day).Length <= 2 ? "«Meno male che ci sei. Fuori non c'è nessuno.»"
            : s.Day >= 8 ? "«Quanto manca a Natale?»" : "«Domani anche?»";
        return primo + " " + poi;
    }

    // ---------- le attività ----------
    static Passo P(Tipo t, float sec, string cosa, string lei = null) => new Passo { Tipo = t, Secondi = sec, Cosa = cosa, Lei = lei };
    static Passo Nota(string id) => P(Tipo.Parla, 9, "Giulia legge dal quaderno.", "«Qui mamma ha scritto: " + Natale.Ricetta(id).Nota + "»");
    static Attivita C(string id, string nome, params Passo[] passi) => new Attivita { Id = id, Nome = nome, Cucina = true, Passi = passi };
    static Attivita A(string id, string nome, params Passo[] passi) => new Attivita { Id = id, Nome = nome, Passi = passi };

    static Attivita[] tutte;
    public static Attivita[] Tutte => tutte ?? (tutte = new[]
    {
        C("pane", "Il pane", Nota("pane"),
            P(Tipo.Ritmo, 18, "Impasta a ritmo.", "«Ne rubo un pezzetto. Faccio un topo.»"),
            P(Tipo.Tieni, 8, "Segna la pagnotta col coltello.", "«La croce la faccio io.»"),
            P(Tipo.Momento, 12, "Inforna quando il forno è bianco.", "«Ho il naso di farina?»")),
        C("maccheroni", "I maccheroni al ferretto", Nota("maccheroni"),
            P(Tipo.Ritmo, 16, "Tira l'impasto a cordoncini.", "«Il mio sembra un verme.»"),
            P(Tipo.Ritmo, 18, "Avvolgi al ferretto e sfila.", "«Mamma lo faceva in un colpo solo?»"),
            P(Tipo.Momento, 12, "Scolali al punto.", "«Uno lo assaggio io.»")),
        C("stocco", "Lo stocco alla mammolese", Nota("stocco"),
            P(Tipo.Tieni, 14, "Cambia l'acqua allo stocco, ancora.", "«Puzza. Puzza tantissimo.»"),
            P(Tipo.Ritmo, 14, "Spezzalo a tocchi.", "«Le spine le cerco io.»"),
            P(Tipo.Momento, 12, "Metti le olive quando l'olio canta.", "«Mamma cantava, mentre faceva questo?»")),
        C("cicoria", "Cicoria e fagioli", Nota("cicoria"),
            P(Tipo.Ritmo, 18, "Pulisci la cicoria, foglia per foglia.", "«C'è una lumaca! La tengo.»"),
            P(Tipo.Tieni, 10, "Lavala due volte.", "«È amara. Però la mangio.»"),
            P(Tipo.Momento, 12, "Versa i fagioli quando bolle.", "«A lei piaceva proprio?»")),
        C("nacatole", "Le nacatole", Nota("nacatole"),
            P(Tipo.Ritmo, 14, "Impasta uova e farina.", "«L'uovo l'ho rotto io. Quasi tutto dentro.»"),
            P(Tipo.Ritmo, 18, "Intreccia le nacatole.", "«Questa è per mamma. La mettiamo vicino alla foto.»"),
            P(Tipo.Momento, 12, "Toglile dall'olio quando sono d'oro.", "«Scottano! Soffia tu.»")),
        C("zeppole", "Le zeppole della Vigilia", P(Tipo.Parla, 8, "Il lievito è cresciuto nel barattolo.", "«Guarda quanto è diventato grosso. Respira?»"),
            P(Tipo.Ritmo, 14, "Sbatti la pastella.", "«Mi è arrivata sul naso.»"),
            P(Tipo.Tieni, 10, "Nascondi l'acciuga dentro ognuna.", "«In una ne metto due. Tocca a te.»"),
            P(Tipo.Momento, 14, "Friggi: girale al momento giusto.", "«Stasera restiamo svegli fino a mezzanotte?»")),
        A("compiti", "Fare i compiti insieme",
            P(Tipo.Parla, 10, "Le tabelline.", "«Sette per otto lo sai tu, o facciamo finta?»"),
            P(Tipo.Tieni, 12, "Cancella bene, senza bucare il foglio.", "«La maestra ha contato i banchi.»"),
            P(Tipo.Ritmo, 18, "Ripetete la poesia.", "«Tu la sbagli sempre nello stesso punto.»")),
        A("presepe", "Il presepe e l'albero",
            P(Tipo.Tieni, 14, "Stendi il muschio.", "«Il pastore senza un braccio va davanti. Poverino.»"),
            P(Tipo.Ritmo, 20, "Appendi le palline.", "«Questa l'ha comprata mamma alla fiera.»"),
            P(Tipo.Momento, 12, "Accendi le lucine.", "«Aspetta, chiudo gli occhi.»")),
        A("vespina", "Un giro in vespina",
            P(Tipo.Momento, 12, "Metti in moto.", "«Il casco mi balla.»"),
            P(Tipo.Tieni, 22, "Su per i tornanti, piano.", "«Più forte! No. Così.»"),
            P(Tipo.Parla, 12, "Vi fermate a guardare il paese.", "«Quante finestre spente.»")),
        A("neve", "La neve e il pupazzo",
            P(Tipo.Ritmo, 18, "Fai rotolare la palla.", "«La pancia è mia, la testa tua.»"),
            P(Tipo.Tieni, 12, "Metti la sciarpa.", "«Questa era la sciarpa di mamma. Poi la riprendiamo.»"),
            P(Tipo.Momento, 14, "Schiva la palla di neve.", "«Presa! Ti ho presa la faccia!»")),
        A("lettera", "La lettera di Natale",
            P(Tipo.Parla, 12, "Detta, tu scrivi.", "«Caro Gesù Bambino, quest'anno non voglio giocattoli tanti.»"),
            P(Tipo.Tieni, 18, "Scrivi piano.", "«Scrivi che mamma sta bene.»"),
            P(Tipo.Ritmo, 14, "Disegnate il bordo.", "«Non leggere l'ultima riga.»")),
    });

    public static Attivita Trova(string id) => Array.Find(Tutte, a => a.Id == id);
}
