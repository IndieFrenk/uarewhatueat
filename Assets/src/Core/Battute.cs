using System;
using System.Collections.Generic;

/// <summary>Quando si dice una battuta.</summary>
public enum Contesto { Saluto, Giusto, Caro, Vuoto, Attesa, Resto, RestoPoco, RestoTroppo, Luogo, Ora, Dopo }

public sealed class Battuta
{
    public Contesto Ctx;
    public string Tag;        // luogo (chiesa, bar...) o momento (mattina, sera); null = sempre
    public string Testo;      // {0} = nome di chi è stato preso per ultimo
    public int DalGiorno;     // 1 = sempre; >1 = allude alla trama (da approvare)
}

/// <summary>
/// Le battute dei fumetti: dati puri e scelta. Una riga = "codice|testo".
/// Codice: S saluto, G prezzo giusto, C caro, V scaffale vuoto, A attesa, R resto giusto, P resto scarso,
/// T resto in più, L:luogo, O o O:momento, D dopo una presa. Davanti: * = dal giorno 5, ** = dal giorno 10.
/// </summary>
public static class Battute
{
    /// <summary>Clienti generici: ripiego per chiunque.</summary>
    public const string Cliente = "cliente";
    /// <summary>Battute di luogo e di calendario valide per chiunque.</summary>
    public const string Tutti = "tutti";

    static readonly Dictionary<string, string[]> righe = new Dictionary<string, string[]>
    {
        ["parroco"] = new[]
        {
            "S|Pace a questa bottega, figliolo.",
            "S|Buona giornata. Ti aspetto stasera, eh. Ti aspetto sempre.",
            "G|Onesto. Il Signore se lo segna, sai.",
            "C|Figliolo, con queste lire ci accendo le candele fino a Natale.",
            "V|Scaffale vuoto... pazienza. Si digiuna, ogni tanto.",
            "A|Troppa attesa, figliolo. Ripasso dopo la Messa.",
            "R|Deo gratias. Tutto torna.",
            "P|Figliolo, qui manca qualcosa. L'obolo lo faccio in chiesa.",
            "T|Questi sono in più. Riprendili, che poi mi tocca confessarmi.",
            "L:chiesa|Entra un momento. La porta è aperta, non morde.",
            "L:bar|Un dito di bianco. È quasi come quello della Messa.",
            "O:mattina|Ho suonato la prima campana. L'ha sentita solo il gallo.",
            "O:sera|A quest'ora dico il rosario. Anche per te, che non lo dici.",
            "*S|Hai notato certe fronti, ultimamente? No, niente. Prega.",
            "*O|Quella luce sulla valle non è roba del Signore. Chiudi bene.",
            "**L:chiesa|Banchi vuoti. Non è Gesù che li chiama, io lo so.",
            "D|Di {0} non so che dire. Cioè, una preghiera. Ecco.",
            "D|Scusa, pensavo a una persona. No, niente, niente.",
        },
        ["barista"] = new[]
        {
            "S|Oh, capo! Un caffè te lo porti o te lo sogni?",
            "S|Tutto a posto? Hai una faccia da lunedì.",
            "G|Prezzo da amico. Stasera il caffè lo offro... quasi.",
            "C|A 'sto prezzo me lo servi al tavolo, almeno?",
            "V|Niente? Manco al mio bar finisce tutto così.",
            "A|Non posso, ho la macchina del caffè accesa!",
            "R|Perfetto, al centesimo. Che non ci sono, ma fa lo stesso.",
            "P|Eh no. Al bar questi scherzi non passano: mancano soldi.",
            "T|Mi hai dato di più. Te li faccio bere, se vuoi.",
            "L:bar|Siediti. Quello sgabello non ha mai buttato giù nessuno.",
            "L:chiosco|Questo caffè qui sa di termos. Il mio è un'altra cosa.",
            "O:mattina|Stamattina tre caffè e un cornetto. Tutto l'incasso.",
            "O:sera|Passa stasera. C'è la partita, se il segnale regge.",
            "*S|La sera la gente si chiude in casa presto. Tu l'hai notato?",
            "*O|Dopo le nove non gira un'anima. Abbasso e corro a casa.",
            "**L:bar|Ho tolto due sedie. Così sembra più pieno.",
            "D|{0} mi deve ancora un caffè. Vabbè... scusa, non si dice.",
            "D|Il bicchiere di {0}? Sta lì. Non mi decido a lavarlo.",
        },
        ["macellaio"] = new[]
        {
            "S|Oh! Il bottegaio! Sempre pallido, mangia una bistecca!",
            "S|Salute! Parola di Rocco: oggi è una giornata buona.",
            "G|Giusto. Così si fa commercio, tra gente seria.",
            "C|E che è, filetto? A questo prezzo me lo taglio da solo!",
            "V|Scaffale vuoto? Al banco mio non succede, mai.",
            "A|Ho il banco aperto, non posso aspettare!",
            "R|Contati e ricontati. Bravo.",
            "P|Ehi! Qui manca ciccia. Voglio dire, soldi.",
            "T|Troppo mi hai dato. Rocco è onesto, riprenditeli.",
            "L:trattoria|Da Peppe la carne è la mia. Si sente, no?",
            "L:panchina|Cinque minuti seduto. Le gambe non sono più di ferro.",
            "O:mattina|Alle cinque ero già a disossare. Voi dormivate tutti.",
            "O:sera|Si chiude. Lavo la mannaia e vado a letto.",
            "*S|Mi vedi bene, no? Guarda qua, in fronte. Tutto a posto.",
            "*O|Luci, chiamate, paradiso... A Rocco non lo sposta nessuno.",
            "**V|La gente compra roba in scatola. E il mio banco piange.",
            "D|Di {0} non parlo. Mi si chiude lo stomaco, a me.",
            "D|Ho messo da parte il solito pezzo per... lascia stare.",
        },
        ["fioraia"] = new[]
        {
            "S|Buongiorno, bello. La bambina come sta?",
            "S|Senti che profumo? È il rosmarino, l'ho appena colto.",
            "G|Prezzo giusto. Te lo ripago con un mazzo di basilico.",
            "C|Tanto così? Me li coltivo, piuttosto. Ci vuole solo pazienza.",
            "V|Non c'è? Aspetto. Pure i broccoli si fanno aspettare.",
            "A|Si è fatto tardi, le piante mi aspettano.",
            "R|Grazie, caro. Tutto preciso.",
            "P|Mi sa che hai sbagliato, mancano soldi.",
            "T|Questi sono troppi. Non sono mica un vaso da riempire.",
            "L:orto|Vedi qui? Broccoli, cavoli, cicoria. Roba vera.",
            "L:panchina|Mi siedo, ho la schiena che pare un tronco storto.",
            "O:mattina|A quest'ora l'erba è bagnata e profuma. Senti.",
            "O:sera|Metto i vasi al riparo. Di notte fa un freddo cattivo.",
            "*S|Mangiate roba fresca, mi raccomando. Non chiedermi perché.",
            "*O|Le galline non escono quando c'è quella luce. Io le ascolto.",
            "**V|All'orto non passa più nessuno. Girano tutti con le scatole.",
            "D|Avevo un vasetto da parte per {0}. Lo annaffio lo stesso.",
            "D|Perdonami, oggi ho la testa altrove. Manca qualcuno.",
        },
        ["oste"] = new[]
        {
            "S|Madonna, quanto sei sciupato. Passa da me, va'.",
            "S|Salve, bottegaio! Ho il sugo sul fuoco, faccio presto.",
            "G|Buono. A questo prezzo ci faccio pure la frittata.",
            "C|Madonna mia! Con questi soldi sfamo un reggimento.",
            "V|Niente? E io stasera che metto in pentola, i sassi?",
            "A|Il ragù si attacca! Torno dopo, amico mio.",
            "R|Giusto preciso, come il sale nella pasta.",
            "P|Eh no, qui manca roba. Il conto si paga tutto.",
            "T|Troppi! Che è, la mancia? Riprenditeli.",
            "L:trattoria|Siediti! Oggi fagioli e cotiche, roba che resuscita.",
            "L:chiosco|Panini freddi... per carità. Ma si sopporta.",
            "O:mattina|La mattina faccio la pasta a mano. Guarda che calli.",
            "O:sera|A cena venite. Mettete le scarpe alla bambina e venite.",
            "*S|Chi mangia da me sta bene. Di faccia, dico. Tutta la faccia.",
            "*O|Ai tavoli si parla sottovoce, ora. A me viene il nervoso.",
            "**L:trattoria|Cucino per dodici e ne vengono pochi. Mangia tu.",
            "D|Il piatto di {0} l'ho fatto lo stesso. Che testa... scusa.",
            "D|Un posto libero al tavolo. Meglio non guardarlo, va.",
        },
        ["vecchia"] = new[]
        {
            "S|Figghiu meu, ancora dietro 'sto banco stai?",
            "S|Bona iurnata. Se è bona.",
            "G|Per una volta non mi spenni.",
            "C|Con queste lire mio padre ci comprava l'asino.",
            "V|Non ce n'è? E io faccio con quello dell'orto, come sempre.",
            "A|La guerra l'aspettai, a te no. Me ne vado.",
            "R|Sta buono così. Contati li ho.",
            "P|Sono vecchia, mica scema. Qua manca.",
            "T|Mi hai dato troppo. Roba non mia non ne voglio.",
            "L:chiesa|Il rosario lo dico io, il prete arriva sempre tardi.",
            "L:panchina|Sto seduta e guardo. Si vedono un sacco di cose.",
            "O:mattina|Il gallo ha cantato storto. Vedi tu che vuol dire.",
            "O:sera|Chiudo le imposte e spengo. Si risparmia, pure.",
            "*S|Non guardarmi la fronte, che è mala creanza.",
            "*O|La luce sulla valle. Tu non la guardare, figghiu.",
            "**L:panchina|Le panchine erano strette per tutti. Ora ci sto larga.",
            "D|{0}... Requiem. No, che dico, sta bene. Sta bene, va'.",
            "D|Ho olio per tutto l'inverno. Era per due case.",
        },
        ["vittorio"] = new[]
        {
            "S|Psst. Ciao. Non mi guardare troppo, ci sentono.",
            "S|Tutto regolare? Io oggi segno tutto sul quaderno.",
            "G|Prezzo corretto. Annotato: ore esatte, pure.",
            "C|Chi ti ha dato 'sto listino? Qualcuno ti paga, eh?",
            "V|Scaffale vuoto. Interessante. Molto interessante.",
            "A|Non posso stare fermo in fila, mi si vede troppo.",
            "R|Contati due volte. Tre. Va bene.",
            "P|Manca. Lo sapevo, mancano sempre i pezzi.",
            "T|Questi in più? È una prova? Riprendili subito.",
            "L:panchina|Da qui si vede tutta la strada. Non è un caso.",
            "L:bar|Il tavolo in fondo è mio. Spalle al muro, sempre.",
            "O:mattina|Stanotte ho dormito un'ora. Basta e avanza.",
            "O:sera|Dopo il tramonto si sta dentro. Regola mia.",
            "*S|Guarda le fronti, bottegaio. Guardale e poi ne parliamo.",
            "*O|Luce sulla valle, stessa ora. Ce l'ho scritto, eh.",
            "**V|Tutte scatole. E chi le manda, secondo te?",
            "D|{0}. Ore, giorno: tutto segnato. Non chiedermi il resto.",
            "D|Uno in meno. Scusa, detta così suona male.",
        },
        ["lucia"] = new[]
        {
            "S|Buongiorno. Saluta Giulia, dille di fare i compiti.",
            "S|Salve. Scusi la fretta, ho i quaderni da correggere.",
            "G|Il prezzo è ragionevole. Voto: sette più.",
            "C|A queste cifre la matematica diventa fantascienza.",
            "V|Manca tutto. Come il gesso a scuola, del resto.",
            "A|Suona la campanella, torno più tardi.",
            "R|Esatto. Ha fatto bene i conti.",
            "P|Si ricontrolla: la sottrazione non torna, mancano soldi.",
            "T|Mi ha reso troppo. Errore di calcolo, lo riprenda.",
            "L:panchina|Due tiri di sigaretta e torno. Non lo dica ai bambini.",
            "L:bar|Un caffè e correggo i temi. Il titolo: la mia montagna.",
            "O:mattina|Alle otto si entra. Puntuali, se possibile.",
            "O:sera|Di sera preparo le lezioni. E fumo troppo, lo so.",
            "*S|I bambini disegnano cose strane, sa? Fronti, per lo più.",
            "*O|A scuola parlano di luci di notte. Fantasie... credo.",
            "**V|Merendine negli zaini, ogni giorno. Non va bene, no.",
            "D|Volevo dire una cosa a {0}... no, niente, scusi.",
            "D|Ho un tema corretto in borsa. Non so a chi ridarlo.",
        },
        ["salvatore"] = new[]
        {
            "S|Salutiamo. La campagna chiama, ma prima la spesa.",
            "S|Giovanotto, il tempo cambia. Me lo dicono le ginocchia.",
            "G|E va bene, va'. Segnatevi che non ho tirato sul prezzo.",
            "C|Ai miei tempi con tanto compravi la vigna.",
            "V|Finito? Si vede che il raccolto è andato male.",
            "A|Me ne vado, la zappa non aspetta.",
            "R|Bravo, pari e patta.",
            "P|Alt, giovanotto. Manca qualche lira.",
            "T|Hai largheggiato. Ripigliati il tuo.",
            "L:orto|La terra oggi è dura. Ma è terra buona, la mia.",
            "L:panchina|Mi poso un poco. Poi le patate non si cavano da sole.",
            "O:mattina|Con la rugiada si zappa meglio, parola mia.",
            "O:sera|Sera. Due cipolle, un pezzo di pane, e a letto.",
            "*S|Roba nelle scatole non ne mangio. Ogni tanto guardo gli altri.",
            "*O|Stanotte i cani muti, tutti. Brutto segno nelle vigne.",
            "**L:orto|C'è l'orto del vicino pieno di erbacce. Nessuno torna.",
            "D|Gli attrezzi di {0} sono ancora fuori. Li riparo... boh.",
            "D|Si semina lo stesso. Che altro vuoi fare.",
        },
        ["concetta"] = new[]
        {
            "S|Ciao bello! Novità? Dimmene una, che mi annoio.",
            "S|Uffa, che freddo. Hai da accendere? No, niente, eh.",
            "G|Oh, finalmente un prezzo da cristiani.",
            "C|Ma tu sei uscito pazzo! Vado a dirlo a tutti.",
            "V|E le patatine? Senza patatine io che campo a fare.",
            "A|Uffa, mi è passata la voglia. Ciao, eh.",
            "R|Ecco qua, preciso preciso.",
            "P|Ehi, i soldi non crescono sui muri. Mancano.",
            "T|Uh, di più! Quasi quasi... no, tieni, va'.",
            "L:panchina|Di qui passa tutto il paese. E io so tutto.",
            "L:chiosco|Una cosa fritta e una birretta. Poi la dieta, giuro.",
            "O:mattina|La mattina fumo sul balcone e vedo chi esce.",
            "O:sera|Stasera biscotti e telenovela. Se torna il segnale.",
            "*S|Che facce strane in giro. La mia com'è? Normale, sì?",
            "*O|Mi dicono luci, luci. Io ho la tapparella rotta, pensa.",
            "**V|Patatine finite? Ormai la gente non mangia altro, eh.",
            "D|A {0} raccontavo tutto. Ora a chi? Scusa, eh.",
            "D|Non mi racconta più niente nessuno. Mi prude, guarda.",
        },
        ["mimmo"] = new[]
        {
            "S|Amico mio! L'unico che mi vuole bene in paese.",
            "S|Ohé! Io passavo, non ho bevuto. Quasi.",
            "G|Prezzo onesto. Segna sul conto, va'... scherzo!",
            "C|Con quello mi ci pago tre giri al bar!",
            "V|Niente vino? Questa è una tragedia nazionale.",
            "A|Troppa fila. Vado al bar e torno, eh.",
            "R|Giusto! Che poi io a contare non ci arrivo.",
            "P|Oh, mi hai fatto lo sconto al contrario. Manca roba.",
            "T|Di più mi hai dato! Sto ricco. No, riprendi.",
            "L:bar|Un goccetto. Piccolo. Poi un altro piccolo.",
            "L:chiosco|Qui si sta bene, l'aria fresca e il bicchiere vicino.",
            "O:mattina|Troppa luce, la mattina. Chi l'ha inventata?",
            "O:sera|A quest'ora facevo l'ultima corsa per il bivio.",
            "*S|Ho visto una luce sulla valle. Stavolta giuro, ero sobrio.",
            "*O|Tutti mi guardano in fronte. Mi sono sporcato? Boh.",
            "**L:bar|Al bar parlo da solo. Ma anche prima, un poco.",
            "D|Il giro di {0} lo pago io. Ah già... lascia perdere.",
            "D|Ho ordinato due bicchieri. Per abitudine, sai.",
        },
        ["rosa"] = new[]
        {
            "S|Buongiorno. Faccio veloce, ho la pentola sul fuoco.",
            "S|Salve! Tutto bene a casa? E la piccola mangia?",
            "G|Va bene, a questo prezzo la prendo.",
            "C|Eh no, con queste lire non arrivo a fine mese.",
            "V|Vuoto pure oggi? E io che gli metto nel piatto?",
            "A|Torno dopo, ho il bucato steso e il cielo nero.",
            "R|Precisi. Grazie.",
            "P|Aspetta, ho ricontato: mancano soldi.",
            "T|Mi hai dato in più. A casa mia non si tiene.",
            "L:panchina|Mi siedo due minuti. Poi c'è da stirare.",
            "L:chiesa|Ho acceso una candela. Una sola, costano.",
            "O:mattina|Fatti i letti, fatta la spesa. Mo' c'è il bucato.",
            "O:sera|A cena minestra. Di quella vera, col soffritto.",
            "*S|Scusa se chiedo: stamattina in fronte come mi vedi?",
            "*O|Di notte chiudo a doppio giro. Prima non lo facevo.",
            "**V|Solo roba in busta, ormai. Cucinare non usa più?",
            "D|A {0} dovevo ridare una teglia. È lì, sul tavolo.",
            "D|Scusami, ho fatto la spesa per uno di troppo.",
        },
        ["figlia"] = new[]
        {
            "S|Ciao papà!",
            "S|Papà, guarda che so fare il nodo alle scarpe.",
            "S|Mi dai un bacio? Poi ti lascio lavorare.",
            "L:casa|Ho contato le mattonelle. Sono tantissime.",
            "L:casa|La mamma cantava qui. Me lo ricordo.",
            "O:mattina|Ho sonno. Posso tenere il pigiama sotto?",
            "O:pomeriggio|Ho finito i compiti. Quasi tutti.",
            "O:sera|Lasci la luce accesa, stanotte?",
            "*S|Papà, a scuola manca un banco. Cioè, c'è, ma è vuoto.",
            "*O|Dalla finestra c'era una luce. Era bella, però.",
            "**L:casa|Ti ho disegnato. Ti ho fatto bene la fronte.",
            "D|Papà, {0} torna? ...Va bene, non chiedo.",
            "D|Oggi tienimi vicino, per favore.",
        },
        [Cliente] = new[]
        {
            "S|Buongiorno.",
            "S|Salve a tutti.",
            "G|Va bene così.",
            "C|È un po' caro, sa.",
            "V|Oggi non c'è niente che mi serva.",
            "A|Troppa gente, torno dopo.",
            "R|Giusto, grazie.",
            "P|Ehi, qui mancano dei soldi!",
            "T|Grazie mille, arrivederci!",
            "O|Si sente il freddo, eh?",
            "*O|Strana aria, oggi.",
            "D|Mah. Meglio non parlarne.",
        },
        [Tutti] = new[]
        {
            "L:chiosco|Due chiacchiere al chiosco e passa la mattinata.",
            "L:trattoria|Il profumo di Peppe arriva fino in piazza.",
            "L:chiesa|Sul sagrato tira sempre vento.",
            "L:orto|Qui la terra è nera. Buon segno.",
            "L:panchina|Questa panchina ne ha sentite tante.",
            "L:bar|Al caldo si ragiona meglio.",
            "O:domenica|Domenica. Si cammina piano.",
        },
    };

    /// <summary>Conversazioni a due: chi parla si alterna, comincia A. "" = chiunque.</summary>
    public sealed class Scambio
    {
        public string A = "", B = "";
        public int DalGiorno = 1;
        public string[] Righe;
    }

    static Scambio S(int giorno, string a, string b, params string[] r) => new Scambio { DalGiorno = giorno, A = a, B = b, Righe = r };

    public static readonly Scambio[] Scambi =
    {
        S(1, "", "", "Che si dice?", "Niente di niente.", "E allora è una buona giornata."),
        S(1, "", "", "Domani piove, secondo me.", "Lo dici da lunedì."),
        S(1, "", "", "Hai visto quanto costa il pane?", "Non me ne parlare.", "E invece te ne parlo."),
        S(5, "", "", "L'hai vista la luce, stanotte?", "Io dormivo.", "Beato te."),
        S(5, "", "", "In bottega solo roba in scatola.", "Costa poco.", "Appunto. Mah."),
        S(5, "", "", "Da un po' certa gente non la vedo.", "Saranno dai parenti.", "Tutti insieme?"),
        S(10, "", "", "Perché mi guardi la fronte?", "Io? Non guardavo niente."),
        S(10, "", "", "L'altoparlante che ha detto?", "Il contrario di ieri.", "Allora siamo a posto."),
        S(10, "", "", "Al ponte non mi fanno passare.", "Manco a me.", "Gentili, però."),
        S(15, "", "", "Hai sentito la musica al cinema?", "Fino alle tre.", "E il coprifuoco?", "Vale per chi non balla."),
        S(1, "macellaio", "oste", "La carne di ieri com'era?", "Dura come te.", "Allora era buona!"),
        S(1, "parroco", "vecchia", "Ieri non vi ho vista.", "Vi ho visto io. Dormivate."),
        S(1, "barista", "mimmo", "Mimmo, il conto.", "Quale conto?", "Quello lungo quanto il paese."),
        S(1, "fioraia", "salvatore", "Le patate quest'anno?", "Piccole ma sincere.", "Come voi."),
        S(1, "lucia", "rosa", "I bambini mangiano a casa?", "Mangiano quello che c'è.", "È quello che temevo."),
        S(1, "concetta", "rosa", "Hai saputo l'ultima?", "Ho la pentola sul fuoco.", "Allora te la dico corta."),
        S(5, "parroco", "vittorio", "Pregare fa bene, sapete.", "Guardare in alto pure.", "Ma non con quella faccia."),
        S(5, "fioraia", "vecchia", "Le galline non escono.", "Sanno loro.", "E noi no?", "Noi parliamo troppo."),
        S(5, "barista", "oste", "Da te viene gente?", "Meno. Da te?", "Meno. E bevono di più."),
    };

    // ---------------------------------------------------------------- lettura

    static Dictionary<string, Battuta[]> tutte;

    public static IReadOnlyDictionary<string, Battuta[]> Dati
    {
        get
        {
            if (tutte != null) return tutte;
            tutte = new Dictionary<string, Battuta[]>();
            foreach (var kv in righe) tutte[kv.Key] = Array.ConvertAll(kv.Value, Leggi);
            return tutte;
        }
    }

    static Battuta Leggi(string riga)
    {
        int sbarra = riga.IndexOf('|'), stelle = 0;
        while (riga[stelle] == '*') stelle++;
        string codice = riga.Substring(stelle, sbarra - stelle);
        return new Battuta
        {
            DalGiorno = stelle == 0 ? 1 : stelle == 1 ? 5 : 10,
            Ctx = codice[0] switch
            {
                'S' => Contesto.Saluto, 'G' => Contesto.Giusto, 'C' => Contesto.Caro, 'V' => Contesto.Vuoto,
                'A' => Contesto.Attesa, 'R' => Contesto.Resto, 'P' => Contesto.RestoPoco, 'T' => Contesto.RestoTroppo,
                'L' => Contesto.Luogo, 'O' => Contesto.Ora, 'D' => Contesto.Dopo,
                _ => throw new FormatException(riga),
            },
            Tag = codice.Length > 2 ? codice.Substring(2) : null,
            Testo = riga.Substring(sbarra + 1),
        };
    }

    // ---------------------------------------------------------------- scelta

    // quante volte si è chiesta una battuta e le ultime dette, per non ripetersi
    static readonly Dictionary<string, int> volte = new Dictionary<string, int>();
    static readonly Dictionary<string, List<string>> recenti = new Dictionary<string, List<string>>();

    public static void Reset() { volte.Clear(); recenti.Clear(); }

    /// <summary>Il testo parla di uno di questi nomi?</summary>
    public static bool Nomina(string testo, IReadOnlyList<string> nomi)
    {
        if (nomi == null) return false;
        for (int i = 0; i < nomi.Count; i++)
        {
            string nome = nomi[i].Substring(nomi[i].LastIndexOf(' ') + 1); // "Don Mario" -> "Mario"
            for (int da = testo.IndexOf(nome, StringComparison.Ordinal); da >= 0; da = testo.IndexOf(nome, da + 1, StringComparison.Ordinal))
                if ((da == 0 || !char.IsLetter(testo[da - 1])) && (da + nome.Length == testo.Length || !char.IsLetter(testo[da + nome.Length])))
                    return true;
        }
        return false;
    }

    static void Raccogli(List<string> pool, string chi, Contesto ctx, string tag, int giorno, IReadOnlyList<string> presi)
    {
        if (!Dati.TryGetValue(chi, out var lista)) return;
        foreach (var b in lista)
        {
            if (b.Ctx != ctx || b.DalGiorno > giorno || Nomina(b.Testo, presi)) continue;
            if (ctx == Contesto.Luogo ? b.Tag != tag : b.Tag != null && b.Tag != tag) continue;
            pool.Add(b.Testo);
        }
    }

    static int Seme(int seed, int giorno, string chiave)
    {
        unchecked
        {
            int h = seed * 31 + giorno;
            foreach (char c in chiave) h = h * 31 + c;
            return h & 0x7fffffff;
        }
    }

    /// <summary>
    /// La prossima battuta di chi per questo contesto: stesso seme e stessa storia = stessa battuta.
    /// presi = nomi di chi non c'è più, dal primo all'ultimo preso.
    /// </summary>
    public static string Scegli(string chi, Contesto ctx, string tag, int giorno, int seed, IReadOnlyList<string> presi = null)
    {
        var pool = new List<string>();
        Raccogli(pool, chi, ctx, tag, giorno, presi);
        if (ctx == Contesto.Luogo) Raccogli(pool, Tutti, ctx, tag, giorno, presi);
        if (ctx == Contesto.Ora && tag == "domenica") Raccogli(pool, Tutti, ctx, tag, giorno, presi);
        if (pool.Count == 0) Raccogli(pool, chi, Contesto.Saluto, null, giorno, presi);
        if (pool.Count == 0) Raccogli(pool, Cliente, ctx == Contesto.Luogo ? Contesto.Saluto : ctx, null, giorno, presi);
        if (pool.Count == 0) Raccogli(pool, Cliente, Contesto.Saluto, null, giorno, presi);

        string chiave = chi + "/" + ctx;
        volte.TryGetValue(chiave, out int n);
        volte[chiave] = n + 1;
        if (!recenti.TryGetValue(chiave, out var dette)) recenti[chiave] = dette = new List<string>();
        int inizio = (Seme(seed, 0, chiave) % pool.Count + n) % pool.Count;
        string testo = pool[inizio];
        for (int i = 0; i < pool.Count && dette.Contains(testo); i++) testo = pool[(inizio + i + 1) % pool.Count];
        dette.Add(testo);
        while (dette.Count > Math.Min(3, pool.Count - 1)) dette.RemoveAt(0);
        return presi != null && presi.Count > 0 ? testo.Replace("{0}", presi[presi.Count - 1]) : testo;
    }

    /// <summary>Uno scambio tra due che si parlano (prima quello scritto per loro). Null se non ce n'è.</summary>
    public static Scambio Coppia(string a, string b, int giorno, int seed, IReadOnlyList<string> presi = null)
    {
        var pool = new List<Scambio>();
        foreach (var s in Scambi)
            if (s.DalGiorno <= giorno && (s.A == a && s.B == b || s.A == b && s.B == a) && !s.Righe.Exists(r => Nomina(r, presi))) pool.Add(s);
        string chiave = string.CompareOrdinal(a, b) < 0 ? a + "+" + b : b + "+" + a;
        volte.TryGetValue(chiave, out int n);
        volte[chiave] = n + 1;
        if (pool.Count == 0 || n % 2 == 1) // alterna quello loro con quelli di tutti
        {
            pool.Clear();
            foreach (var s in Scambi)
                if (s.DalGiorno <= giorno && s.A == "" && !s.Righe.Exists(r => Nomina(r, presi))) pool.Add(s);
        }
        return pool.Count == 0 ? null : pool[(Seme(seed, 0, chiave) % pool.Count + n / 2) % pool.Count];
    }

    static bool Exists(this string[] r, Predicate<string> p) => Array.Exists(r, p);

    // ---------------------------------------------------------------- nuvolette

    /// <summary>Secondi per leggere una pagina già scritta tutta. velocita: quella scelta nelle Opzioni.</summary>
    public static float Lettura(string pagina, float velocita = 1) => (1.3f + .035f * pagina.Length) / velocita;

    /// <summary>Un testo in frasi, per chi le dice una alla volta. muto = tra parentesi: succede, non lo dice nessuno.</summary>
    public static List<(string testo, bool muto)> Frasi(string testo)
    {
        var frasi = new List<(string, bool)>();
        var frase = new System.Text.StringBuilder();
        bool muto = false;
        void Chiudi()
        {
            var f = frase.ToString().Trim();
            if (f.Length > 0) frasi.Add((f, muto));
            frase.Length = 0;
        }
        for (int i = 0; i < testo.Length; i++)
        {
            char c = testo[i];
            if (!muto && c == '(' && frase.ToString().Trim().Length == 0) { Chiudi(); muto = true; continue; }
            if (muto && c == ')') { Chiudi(); muto = false; continue; }
            if (c == '\n') { Chiudi(); continue; }
            frase.Append(c);
            bool fine = ".!?".IndexOf(c) >= 0 || c == '»' && i > 0 && ".!?".IndexOf(testo[i - 1]) >= 0;
            if (fine && (i + 1 >= testo.Length || testo[i + 1] == ' ' || testo[i + 1] == '\n')) Chiudi();
        }
        Chiudi();
        return frasi;
    }

    /// <summary>A capo sulle parole; ogni elemento è una nuvoletta di massimo righe righe.</summary>
    public static List<string> Spezza(string testo, int colonne = 28, int righePer = 3)
    {
        var linee = new List<string>();
        string linea = "";
        foreach (var parola in testo.Split(new[] { ' ', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var p = parola;
            while (p.Length > colonne)
            {
                if (linea.Length > 0) { linee.Add(linea); linea = ""; }
                linee.Add(p.Substring(0, colonne));
                p = p.Substring(colonne);
            }
            if (linea.Length == 0) linea = p;
            else if (linea.Length + 1 + p.Length <= colonne) linea += " " + p;
            else { linee.Add(linea); linea = p; }
        }
        if (linea.Length > 0) linee.Add(linea);

        var pagine = new List<string>();
        // righe divise in parti uguali: mai una parola sola nell'ultima nuvoletta
        int quante = (linee.Count + righePer - 1) / righePer;
        for (int k = 0; k < quante; k++)
        {
            int da = k * linee.Count / quante, a = (k + 1) * linee.Count / quante;
            pagine.Add(string.Join("\n", linee.GetRange(da, a - da)));
        }
        return pagine;
    }
}
