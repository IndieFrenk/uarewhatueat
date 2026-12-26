using System;
using System.Collections.Generic;
using System.Linq;

public enum Sera { Novena, Bar, ExCinema, Giulia }
public enum Portata { Confezionata, Povera, Vera }
public enum Finale { Passeggiata, PrimoDellaLista, Tavola, TavolaLunga }

/// <summary>Cena di casa: vera, confezionata, saltata.</summary>
public enum Cena { Vera, Confezionata, Saltata }

public struct PiattoTavola
{
    public string Chi, Nome;
    public bool Presente;
}

/// <summary>Una pagina del quaderno di cucina di Anna.</summary>
public sealed class Ricetta
{
    public string Id;
    public string Chi;         // il paesano che dà l'ingrediente chiave
    public string Nome, Ingrediente, Testo, Nota;
}

/// <summary>
/// Dieci giorni, dal 16 al 25 dicembre 1996: sere, pranzo, passeggiata e finali. Logica pura.
/// Quello che va salvato sta in GameState.Clues (sera:, piatto:, giulia:, bevuto:, pranzo:): il salvataggio lo porta già.
/// </summary>
public static class Natale
{
    public const int UltimoGiorno = 10;
    public const int GiornoEpilogo = 11;

    // --- pranzo e passeggiata (manopole di bilanciamento) ---
    public const float PesoConfezionata = -.25f, PesoPovera = 0f, PesoVera = .15f;
    public const float SogliaPasseggiata = .62f;     // media del segno di Giulia + pranzo
    public const float GuadagnoMassimoGiulia = .16f; // in una sera non si recupera più di una cena vera
    public const float PenaleRicaduta = .108f;  // ogni cena confezionata (o saltata) dopo aver cominciato a cucinare
    public const int PaesaniPerTavolaLunga = 8;      // vivi (su 12) perché la tavola si allunghi
    public const int RicettePerFesta = 4;            // su 5: sotto, la tavola è povera
    // --- il protagonista ---
    public const int PrimaNotteProtagonista = 5, SereDiBevute = 4;

    public static int Data(int giorno) => 15 + giorno;

    static readonly string[] settimana = { "lunedì", "martedì", "mercoledì", "giovedì", "venerdì", "sabato", "domenica" };
    public static string DataScritta(int giorno) => $"{settimana[(giorno - 1) % 7]} {Data(giorno)} dicembre 1996";

    // ---------- la sera ----------
    public static void ScegliSera(GameState s, Sera sera, bool conLei = false, bool tardi = false)
    {
        if (SeraDi(s, s.Day) != null) return;
        s.Clues.Add($"sera:{s.Day}:{(int)sera}");
        if (sera == Sera.Giulia) return; // a casa con lei
        if (sera != Sera.Novena) { if (!conLei) s.NightsDaughterAlone++; return; }
        // alla Novena ci si vede: chi c'è si fida un poco di più
        foreach (var id in AllaNovena(s, s.Day))
        {
            var v = s.Find(id);
            v.Fiducia = Fede.Limita(v.Fiducia + (tardi ? .01f : .03f), 0, 1); // entrare a messa cominciata si nota
        }
    }

    /// <summary>Il segno di pace: una volta a testa, e conta per i primi tre della sera.</summary>
    public static bool Pace(GameState s, string id)
    {
        if (!s.Clues.Add($"pace:{s.Day}:{id}")) return false;
        if (s.Clues.Count(c => c.StartsWith($"pace:{s.Day}:")) <= 3 && s.Find(id) is Villager v) v.Fiducia = Fede.Limita(v.Fiducia + .01f, 0, 1);
        return true;
    }

    public static Sera? SeraDi(GameState s, int giorno)
    {
        for (int i = 0; i < 4; i++)
            if (s.Clues.Contains($"sera:{giorno}:{i}")) return (Sera)i;
        return null;
    }

    /// <summary>Chi c'è in chiesa quella sera (senza di te).</summary>
    public static List<string> AllaNovena(GameState s, int giorno) => Fede.InChiesa(s, giorno);

    /// <summary>-2..2: la Novena insieme la rimette a posto, lasciarla sola la guasta.</summary>
    public static int Umore(GameState s)
    {
        int u = 0;
        for (int g = 1; g <= s.Day; g++)
        {
            var sera = SeraDi(s, g);
            if (sera == Sera.Novena || sera == Sera.Giulia) u = Math.Min(2, Math.Max(0, u) + 1); // basta andarci insieme una volta
            else if (sera != null) u = Math.Max(-2, u - 1);
        }
        return u;
    }

    public static bool Indisposta(GameState s) => Umore(s) < 0 && !Giulia.FattoOggi(s); // un pomeriggio insieme le ridà appetito

    /// <summary>Cosa ha mangiato Giulia all'ultima cena. Rifiutata: ha spinto via il piatto e si è arrangiata di nascosto.</summary>
    public enum Pasto { Ignoto, Vera, Confezionata, Saltata, Rifiutata }
    public static Pasto UltimoPasto(GameState s)
    {
        for (int g = s.Day; g >= s.Day - 1; g--)
            for (var p = Pasto.Vera; p <= Pasto.Rifiutata; p++)
                if (s.Clues.Contains($"pasto:{g}:{p}")) return p;
        return Pasto.Ignoto;
    }

    /// <summary>Com'è cambiato il segno di Giulia nell'ultima notte: -1 più chiaro, 1 più scuro, 0 uguale o non si sa.</summary>
    public static int SegnoCambiato(GameState s)
    {
        int? Segno(int g)
        {
            string p = $"giulia:{g}:", c = s.Clues.FirstOrDefault(x => x.StartsWith(p));
            return c == null ? (int?)null : int.Parse(c.Substring(p.Length));
        }
        return Segno(s.Day - 1) is int oggi && Segno(s.Day - 2) is int ieri ? Math.Sign(oggi - ieri) : 0;
    }

    /// <summary>La cena di stasera. Ritorna cosa succede a tavola.</summary>
    public static string Cenare(GameState s, Cena cena)
    {
        var lei = s.Daughter.EatenToday;
        // tornare alle confezioni dopo aver cominciato a cucinare pesa più che non aver mai cominciato
        if (cena == Cena.Vera) s.Clues.Add($"vera:{s.Day}");
        else if (s.Clues.Any(c => c.StartsWith("vera:"))) s.Clues.Add($"ricaduta:{s.Day}");
        bool rifiuta = cena == Cena.Vera && Indisposta(s) && !s.Clues.Contains(Gita.Raccolto(s.Day)); // quello che ha trovato lei lo mangia
        s.Clues.Add($"pasto:{s.Day}:{(rifiuta ? Pasto.Rifiutata : cena == Cena.Vera ? Pasto.Vera : cena == Cena.Confezionata ? Pasto.Confezionata : Pasto.Saltata)}");
        switch (cena)
        {
            case Cena.Vera:
                if (!rifiuta)
                {
                    s.FamilyDinner(FoodKind.Natural);
                    return "Mangia tutto, e racconta. Si fa anche il bis.";
                }
                s.Protagonist.EatenToday.Add(FoodKind.Natural);
                lei.Add(FoodKind.Industrial);
                return "Spinge via il piatto. «Non mi va.» Più tardi senti frusciare una carta, in camera sua.";
            case Cena.Confezionata:
                s.FamilyDinner(FoodKind.Industrial);
                return "Finisce in un minuto. È contenta.";
            default:
                lei.Add(FoodKind.Industrial);
                return "Niente cena. Si arrangia con quello che trova: una merendina, in piedi.";
        }
    }

    /// <summary>Dolci presi di nascosto stanotte: solo se in bottega ce ne sono. Di più se è indisposta.</summary>
    public static int Dolci(GameState s, double probabilita)
    {
        if (s.Daughter.Taken || !s.Stock.Any(k => k.Value > 0 && Catalog.Get(k.Key)?.Sweet == true)) return 0;
        if (Indisposta(s)) probabilita += .3;
        probabilita *= Servizio.VogliaDiDolci(s);
        if (s.Rng.NextDouble() >= probabilita) return 0;
        s.Daughter.EatenToday.Add(FoodKind.Industrial);
        return 1;
    }

    /// <summary>Sere in cui il protagonista ha bevuto.</summary>
    public static int Bevute(GameState s) => s.Clues.Count(c => c.StartsWith("bevuto:"));

    /// <summary>Prima della notte: segna se stasera ha bevuto.</summary>
    public static void SegnaBevute(GameState s)
    {
        if (s.Protagonist.EatenToday.Contains(FoodKind.Alcohol)) s.Clues.Add($"bevuto:{s.Day}");
    }

    /// <summary>Solo chi beve molto, dalla notte 5 alla 9, e solo una sera in cui ha bevuto.</summary>
    public static bool PrendonoTe(GameState s) =>
        s.Day >= PrimaNotteProtagonista && s.Day < UltimoGiorno
        && s.Clues.Contains($"bevuto:{s.Day}") && Bevute(s) >= SereDiBevute
        && s.Protagonist.Mark < s.Par.segnoSaldo; // chi mangia ancora come Anna resta segnato

    /// <summary>I segnali del mattino, prima che sia tardi. Null se non ce n'è bisogno.</summary>
    public static string Avvertimento(GameState s)
    {
        int n = Bevute(s);
        if (n < 2) return null;
        if (n == 2) return "Ti tremano le mani mentre alzi la serranda. Ci metti due tentativi.";
        if (n == 3) return "Allo specchio il segno si vede appena. Giulia ti guarda: «Papà, stasera resti? Hai la faccia liscia.»\n"
                         + "Don Mario, sulla porta: «Un altro bicchiere e non ti trovo più. Lo dico sul serio.»";
        return "Le mani non stanno ferme. Sotto la porta c'è un nastro bianco. Stanotte, se bevi, vengono.";
    }

    /// <summary>Segno di Giulia a fine serata: la passeggiata guarda tutta la storia, non solo l'ultima cena.</summary>
    public static void RegistraGiulia(GameState s) =>
        s.Clues.Add($"giulia:{s.Day}:{(int)Math.Round(s.Daughter.Mark * 100)}");

    // ---------- il pranzo: le ricette di Anna ----------
    static Ricetta R(string id, string chi, string nome, string ingrediente, string testo, string nota) =>
        new Ricetta { Id = id, Chi = chi, Nome = nome, Ingrediente = ingrediente, Testo = testo, Nota = nota };

    /// <summary>Il quaderno di cucina di Anna: cinque ricette, ognuna con una sua nota a margine.</summary>
    public static readonly Ricetta[] Quaderno =
    {
        R("pane", "rosa", "Pane di grano nel forno a legna", "farina e lievito madre di Rosa",
          "Farina, acqua tiepida, il lievito della volta prima. Si lascia crescere sotto la coperta, poi forno a legna, sportello chiuso.",
          "Il pane di Rosa dopo sei giorni è duro. Se uno dura un mese, chiediti per chi è stato fatto."),
        R("maccheroni", "macellaio", "Maccheroni al ferretto col sugo di capra", "la carne di Rocco",
          "Semola e acqua, ogni maccherone tirato sul ferretto. La capra nel sugo per tre ore, a fuoco basso.",
          "Rocco dice che dalla carne si sente cosa ha mangiato la bestia. Ha ragione: non vale solo per le bestie."),
        R("stocco", "salvatore", "Stocco alla mammolese", "olio e olive di Salvatore",
          "Cipolla nell'olio, patate a tocchi, lo stocco sopra, olive e peperone secco. Non si gira: si scuote il tegame.",
          "Diffida della roba che non va mai a male. Non la fanno per nutrirti: serve a tenerti buono finché serve."),
        R("cicoria", "fioraia", "Cicoria selvatica e fagioli", "l'orto di Assunta",
          "Cicoria lessata, fagioli cotti nella pignata, aglio e peperoncino nell'olio. Insieme, cinque minuti.",
          "Amara, e Giulia fa le facce. La sera però ha la fronte bella scura. Quello che mangia si vede in faccia."),
        R("nacatole", "vecchia", "Nacatole", "le uova di Nonna Caterina",
          "Farina, uova, zucchero, anice. Si arrotolano sulla canna, si friggono finché sono bionde.",
          "A Giulia dolce solo se l'ho fatto io. O tu, se segui il quaderno."),
    };

    /// <summary>I prodotti confezionati con cui si può riempire la tavola.</summary>
    public static readonly string[] Confezioni = { "lasagne", "tortellini", "panettone", "torrone", "spumante", "bibite" };

    public static Ricetta Ricetta(string id) => Array.Find(Quaderno, r => r.Id == id);

    static bool DaLui(GameState s, Ricetta r)
    {
        var v = s.Find(r.Chi);
        return v != null && !v.Taken && (v.Fiducia >= .35f || s.Alleanza == Discorsi.AlleanzaRiuscita);
    }

    /// <summary>L'ingrediente comprato e tenuto in dispensa: resta anche se chi l'ha dato sparisce.</summary>
    public static bool MettiDaParte(GameState s, string id) =>
        Ricetta(id) != null && DaLui(s, Ricetta(id)) && s.Clues.Add("dispensa:" + id);

    public static bool SiPuoFare(GameState s, string id) =>
        Ricetta(id) != null && (s.Clues.Contains("dispensa:" + id) || DaLui(s, Ricetta(id)));

    /// <summary>Una ricetta cucinata (id del quaderno) o una confezione messa in tavola (id del Catalog).</summary>
    public static void AggiungiPiatto(GameState s, string id)
    {
        if (SiPuoFare(s, id) || Array.IndexOf(Confezioni, id) >= 0) s.Clues.Add("piatto:" + id);
    }

    /// <summary>Le cinque ricette; Presente = cucinata. Il posto di Anna resta vuoto, con la sua foto.</summary>
    public static List<PiattoTavola> Piatti(GameState s) =>
        Quaderno.Select(r => new PiattoTavola { Chi = r.Chi, Nome = r.Nome, Presente = s.Clues.Contains("piatto:" + r.Id) }).ToList();

    /// <summary>Vera: almeno quattro ricette. Con le confezioni al posto del resto, confezionata.</summary>
    public static Portata Pranzo(GameState s)
    {
        int ricette = Piatti(s).Count(p => p.Presente);
        int confezioni = Confezioni.Count(c => s.Clues.Contains("piatto:" + c));
        if (confezioni > ricette) return Portata.Confezionata;
        if (ricette >= RicettePerFesta) return Portata.Vera;
        return confezioni > 0 ? Portata.Confezionata : Portata.Povera;
    }

    static float Peso(Portata p) => p == Portata.Vera ? PesoVera : p == Portata.Povera ? PesoPovera : PesoConfezionata;

    static Portata? Mangiato(GameState s)
    {
        for (int i = 0; i < 3; i++)
            if (s.Clues.Contains("pranzo:" + i)) return (Portata)i;
        return null;
    }

    /// <summary>Applica il pranzo a padre e figlia. Una volta sola.</summary>
    public static void Mangia(GameState s)
    {
        if (Mangiato(s) != null) return;
        var portata = Pranzo(s);
        s.Clues.Add("pranzo:" + (int)portata);
        foreach (var v in new[] { s.Protagonist, s.Daughter })
            v.Mark = Fede.Limita(v.Mark + Peso(portata), 0, 1);
    }

    // ---------- la passeggiata ----------
    /// <summary>Quanto è protetta Giulia: 60% la media delle sere, 40% l'ultima, più il pranzo. Nessun caso.</summary>
    public static float Riparo(GameState s)
    {
        var sere = new List<(int g, float m)>();
        foreach (var c in s.Clues)
            if (c.StartsWith("giulia:"))
            {
                var p = c.Split(':');
                sere.Add((int.Parse(p[1]), int.Parse(p[2]) / 100f));
            }
        float storia = sere.Count == 0 ? s.Daughter.Mark
            : .6f * sere.Average(x => x.m) + .4f * sere.OrderBy(x => x.g).Last().m;
        return storia + Peso(Mangiato(s) ?? Pranzo(s)) - PenaleRicaduta * s.Clues.Count(c => c.StartsWith("ricaduta:"));
    }

    public static Finale Decidi(GameState s)
    {
        if (s.Protagonist.Taken) return Finale.PrimoDellaLista;
        Mangia(s);
        if (Riparo(s) < SogliaPasseggiata)
        {
            s.Daughter.Taken = true;
            s.Daughter.TakenOnDay = UltimoGiorno;
            return Finale.Passeggiata;
        }
        return s.Villagers.Count(v => !v.Taken) >= PaesaniPerTavolaLunga ? Finale.TavolaLunga : Finale.Tavola;
    }

    // ---------- testi ----------
    /// <summary>Una predica breve per ciascuna delle nove sere.</summary>
    static readonly string[] prediche =
    {
        "«Nove sere per aspettare uno che nasce in una mangiatoia. Pensate dove l'hanno messo: dove mangiano le bestie.»",
        "«C'è chi vi promette il cielo senza fatica. Rosa alle cinque sta già a impastare. Quelli ve lo danno pronto: chiedetevi perché.»",
        "«Ieri eravate di più. Non lo dico per rimproverare: li conto perché qualcuno deve contarli.»",
        "«Il corpo è un tempio. Bada a chi fai entrare.»",
        "«Hanno chiuso le strade. La porta della chiesa no. E neanche quella del forno.»",
        "«Non vi fidate della carta lucida. Guardatevi in faccia, stasera, prima di dormire.»",
        "«Domenica. Nel Vangelo nessuno sale in cielo di notte, senza salutare. Nessuno.»",
        "«Chi vi ingrassa a torroncini non vi sta facendo un regalo. Domandate a chi cresce il maiale.»",
        "«È nato. Se domani a tavola avete pane vostro, sedetevi vicini. Se avete un posto vuoto, lasciate il piatto.»",
    };
    /// <summary>
    /// La lettura di ogni sera, prima della predica che la commenta. Dalla Bibbia Diodati (1649, pubblico dominio), con la grafia
    /// e poche parole ammodernate; la mezzanotte segue la Vulgata. Niente testo CEI: è protetto.
    /// </summary>
    static readonly (string libro, string testo)[] letture =
    {
        ("Dal Vangelo di Luca", "Ella partorì il suo figlio primogenito, e lo fasciò, e lo pose a giacere nella mangiatoia."),                 // Lc 2,7
        ("Dal profeta Isaia", "Perché spendete denari in ciò che non è pane, e la vostra fatica in ciò che non può saziare?"),                 // Is 55,2
        ("Dal Vangelo di Giovanni", "Il mercenario, se vede venire il lupo, abbandona le pecore e fugge."),                                    // Gv 10,12
        ("Dalla lettera ai Corinzi", "Non sapete voi che il vostro corpo è tempio dello Spirito Santo che è in voi?"),                         // 1 Cor 6,19
        ("Dal profeta Isaia", "Il popolo che camminava nelle tenebre ha veduto una gran luce."),                                               // Is 9,2
        ("Dal Vangelo di Matteo", "Guardatevi dai falsi profeti, i quali vengono a voi in abito di pecore; ma dentro sono lupi rapaci."),      // Mt 7,15
        ("Dal profeta Ezechiele", "Passa per mezzo la città, e fa' un segno sopra la fronte degli uomini che sospirano e gemono."),            // Ez 9,4
        ("Dal profeta Ezechiele", "Voi mangiate il latte, vi vestite della lana, ammazzate ciò che è ingrassato, ma non pascete il gregge."),  // Ez 34,3
        ("Dal Vangelo di Luca", "Gloria a Dio nell'alto dei cieli, e in terra pace agli uomini di buona volontà."),                            // Lc 2,14
    };
    public static (string libro, string testo) Lettura(int giorno) => letture[Math.Max(1, Math.Min(giorno, letture.Length)) - 1];

    /// <summary>Quello che ti dice quando lo saluti, finita la messa.</summary>
    public static string Congedo(int giorno) => giorno switch
    {
        2 => "«Non di solo pane vive l'uomo.» Ma il pane, che sia pane.",                                                      // Mt 4,4
        4 => "«I tuoi figli saranno come piante d'olivo, intorno alla tua tavola.» Il salmo parla di voi due.",                // Sal 128,3
        6 => "«Non desiderare i suoi cibi: sono pane di menzogna.» Proverbi. Rileggilo quando passa il camion.",              // Pr 23,3
        8 => "«Meglio un pasto d'erbe dove c'è amore, che un bue ingrassato dove c'è odio.» Ricordatelo, a Natale.",          // Pr 15,17
        _ => "Buonanotte. Portala a casa, che fa freddo.",
    };

    public static string Predica(int giorno) => prediche[Math.Max(1, Math.Min(giorno, prediche.Length)) - 1];

    /// <summary>All'ex cinema, sera per sera (apre il 19): le intenzioni, sempre un poco più scoperte.</summary>
    static readonly string[] exCinema =
    {
        "Qualcuno ti riempie il bicchiere. Dal palco, Nives alza il suo.\n\nNives: «Bevi, che sei teso. Qui ti puoi lasciare andare.»",
        "Elia: «Il corpo è un tempio: spalancate le porte!»\n\nRidono tutti e stappano.",
        "Nives: «Chi si tiene a dieta si tiene il segno. E chi ha il segno resta giù.»\n\nLo dice come una disgrazia.",
        "Alle pareti, una tabella coi nomi e accanto: «pronto», «quasi». Elia la copre col cappotto.",
        "Elia prova il discorso a bassa voce.\n\nElia: «...la purificazione completa prima della consegna.»\n\nElia: «...della festa.»",
        "Nives: «Per il pranzo di Natale mandiamo noi. Tutto sigillato. Voi non dovete cucinare niente.»",
    };
    public static string ExCinema(int giorno) => exCinema[Math.Max(0, Math.Min(giorno - Fede.GiornoApertura, exCinema.Length - 1))];

    /// <summary>Quello che dice la setta dopo che Giulia è stata portata via.</summary>
    public static readonly string[] SettaDopo =
    {
        "Elia si toglie il cappello. «È in paradiso, fratello. Dovresti essere contento.»",
        "Nives ti mette in mano un vassoio sigillato. «Mangia qualcosa. Da soli si mangia male.»",
        "«Non cercarla», dice Elia. «Lassù non si sente freddo, non si ha fame.» Guarda l'orologio.",
    };

    /// <summary>Il telegiornale del 26, uno per finale.</summary>
    public static string[] TgEpilogo(Finale f)
    {
        switch (f)
        {
            case Finale.Passeggiata: return new[] {
                "26 dicembre. Riaperte le strade della valle: l'emergenza sanitaria è dichiarata conclusa.",
                "Nel comune isolato risultano «trasferiti» numerosi residenti, tra cui alcuni minori. Le autorità parlano di partenze volontarie.",
                "Economia: record di consegne natalizie. Il gruppo annuncia: «Raccolto eccellente, l'anno prossimo nuove province»." };
            case Finale.PrimoDellaLista: return new[] {
                "26 dicembre. Riaperte le strade della valle. Tra gli irreperibili un commerciante, vedovo.",
                "La figlia, affidata ai vicini, non risulta più all'indirizzo da questa mattina.",
                "Economia: il gruppo alimentare chiude l'anno in forte crescita." };
            case Finale.Tavola: return new[] {
                "26 dicembre. Riaperte le strade della valle. Il paese appare in gran parte disabitato.",
                "I pochi rimasti, tra cui un bottegaio e la figlia, non hanno rilasciato dichiarazioni attendibili. Parlano di una luce.",
                "Economia: la grande distribuzione annuncia l'arrivo nei comuni della valle vicina." };
            default: return new[] {
                "26 dicembre. Strade riaperte. Nel paese isolato la messa di Natale è stata, dicono, affollatissima.",
                "Ritirato dagli scaffali della provincia un intero lotto di confezioni natalizie: residenti si rifiutano di riceverle.",
                "Economia: il gruppo parla di «annata sotto le attese in una zona di montagna»." };
        }
    }
}
