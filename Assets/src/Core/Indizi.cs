using System.Collections.Generic;
using System.Linq;

public enum Strada { Parole, Corpo, Assenze, Quaderno }
public enum Verita { SegnoProtegge, CiboLoCambia, ChiamatiMangiati }

public sealed class Indizio
{
    public string Id, Testo, Riga;
    public Strada Strada;
    public Verita Verita;
    public int DalGiorno;
}

/// <summary>
/// Tre cose da capire, più strade indipendenti. Ne arriva uno al mattino (corpo o assenze) e uno la sera
/// (parole), qualunque sia il modo di giocare; le note di Anna si leggono cucinando.
/// Il quaderno dei sospetti riporta il fatto, senza spiegarlo.
/// </summary>
public static class Indizi
{
    static Indizio I(string id, Strada s, Verita v, int dal, string testo, string riga) =>
        new Indizio { Id = id, Strada = s, Verita = v, DalGiorno = dal, Testo = testo, Riga = riga };

    static Indizio Anna(string id, Verita v, int dal, string ricetta, string riga) =>
        I(id, Strada.Quaderno, v, dal, "Nel quaderno di Anna, a margine: «" + Natale.Ricetta(ricetta).Nota + "»", riga);

    public static readonly Indizio[] Tutti =
    {
        // parole: le dice sempre qualcuno a cui non si darebbe retta
        I("p_tempio", Strada.Parole, Verita.SegnoProtegge, 4, "Don Mario, stanco: «Il corpo è un tempio. Bada a chi fai entrare.»", "Don Mario: bada a chi fai entrare."),
        I("p_bestia", Strada.Parole, Verita.CiboLoCambia, 4, "Rocco affila i coltelli: «Dalla carne si sente sempre cosa ha mangiato la bestia.»", "Rocco: dalla carne si sente cosa ha mangiato."),
        I("p_scarto", Strada.Parole, Verita.ChiamatiMangiati, 5, "Nonna Caterina, mezzo addormentata: «Al maiale magro nessuno fa festa. Lo lasciano campare.»", "La nonna: il maiale magro lo lasciano campare."),
        I("p_timbro", Strada.Parole, Verita.SegnoProtegge, 5, "Vittorio: «Al macello la bestia col timbro non la toccano. Io non ho detto niente.»", "Vittorio: la bestia col timbro non la toccano."),
        I("p_frollare", Strada.Parole, Verita.ChiamatiMangiati, 6, "Il camionista, ridendo: «Due settimane di dolci e vino e sono belli teneri. I panettoni, dico.»", "Il camionista: «belli teneri»."),
        I("p_purificati", Strada.Parole, Verita.CiboLoCambia, 6, "Nives: «Tre cene delle nostre e la fronte torna liscia. Pulita come un vassoio.»", "Nives: tre cene e la fronte torna liscia."),
        I("p_conferma", Strada.Parole, Verita.ChiamatiMangiati, 7, "Elia, ubriaco: «Chiamati... a tavola, li chiamano. Scusi. Al banchetto celeste.»", "Elia: «a tavola, li chiamano»."),
        // corpo e specchio
        I("c_scuro", Strada.Corpo, Verita.CiboLoCambia, 4, "Allo specchio con Giulia: dopo le cene vere il segno sulla sua fronte è scuro, netto.", "Col sugo di casa, il segno è scuro."),
        I("c_chiaro", Strada.Corpo, Verita.CiboLoCambia, 4, "Allo specchio: il segno di Giulia si vede appena. La confezione di ieri è ancora sul tavolo.", "Dopo le buste, il segno più chiaro."),
        I("c_luce", Strada.Corpo, Verita.SegnoProtegge, 5, "Stanotte la luce si è fermata sul tuo cortile, ha sfiorato la fronte di Giulia alla finestra ed è passata oltre.", "La luce le ha guardato la fronte. Se n'è andata."),
        I("c_grasso", Strada.Corpo, Verita.ChiamatiMangiati, 6, "La cinta va un buco più in là. Il camionista scarica le casse e ti guarda la pancia: «Bene. Quasi.»", "Il camionista ti ha guardato la pancia: «Quasi»."),
        // chi sparisce e cosa resta
        I("a_incarti", Strada.Assenze, Verita.CiboLoCambia, 4, "Nella casa vuota: il letto fatto e, in cucina, incarti, lattine, vassoi di plastica. Nessuna pentola sporca.", "Casa vuota: solo incarti."),
        I("a_nonna", Strada.Assenze, Verita.SegnoProtegge, 4, "Nonna Caterina è al suo posto, come ogni mattina, col segno nero e il suo pane duro. Lei non l'hanno mai cercata.", "La nonna è sempre lì. Pane duro."),
        I("a_scontrino", Strada.Assenze, Verita.ChiamatiMangiati, 6, "Sul cancello di chi manca, un talloncino di carta del camion: un numero, un peso in chili, «conforme».", "Un talloncino: peso, «conforme»."),
        I("a_cane", Strada.Assenze, Verita.ChiamatiMangiati, 7, "Il cane di chi è partito non cerca in cielo. Raspa dietro il camion e non si stacca.", "Il cane raspa al camion."),
        // le note di Anna
        Anna("q_faccia", Verita.CiboLoCambia, 1, "cicoria", "Anna: quello che mangia si vede in faccia."),
        Anna("q_dolce", Verita.CiboLoCambia, 1, "nacatole", "Anna: dolce solo se l'ha fatto lei."),
        Anna("q_pane", Verita.SegnoProtegge, 1, "pane", "Anna: chiediti per chi è stato fatto."),
        Anna("q_bestia", Verita.ChiamatiMangiati, 1, "maccheroni", "Anna: non vale solo per le bestie."),
        Anna("q_tenerti", Verita.ChiamatiMangiati, 1, "stocco", "Anna: serve a tenerti fino a quando serve."),
    };

    public static bool Ha(GameState s, string id) => s.Clues.Contains("ind:" + id);
    public static IEnumerable<Indizio> Raccolti(GameState s) => Tutti.Where(i => Ha(s, i.Id));

    static string Voce(string id) =>
        id == "p_bestia" ? "macellaio" : id == "p_scarto" ? "vecchia" : id == "p_timbro" ? "vittorio" : "";

    static Indizio Dai(GameState s, IEnumerable<Indizio> scelta)
    {
        var i = scelta.FirstOrDefault(x => s.Day >= x.DalGiorno && !Ha(s, x.Id) && s.Find(Voce(x.Id))?.Taken != true);
        if (i != null) s.Clues.Add("ind:" + i.Id);
        return i;
    }

    /// <summary>Al risveglio: lo specchio e quello che resta di chi manca. Si alternano.</summary>
    public static Indizio Mattina(GameState s)
    {
        // c_scuro e c_chiaro dipendono da cosa ha mangiato davvero
        var liberi = Tutti.Where(i => (i.Strada == Strada.Corpo || i.Strada == Strada.Assenze)
            && (i.Id != "c_scuro" || s.Daughter.Mark >= .6f) && (i.Id != "c_chiaro" || s.Daughter.Mark < .6f)
            && (i.Strada != Strada.Assenze || i.Id == "a_nonna" || s.Villagers.Exists(v => v.Taken))
            && (i.Id != "a_nonna" || s.Find("vecchia")?.Taken == false));
        var prima = s.Day % 2 == 0 ? Strada.Corpo : Strada.Assenze;
        return Dai(s, liberi.OrderBy(i => i.Strada == prima ? 0 : 1).ThenBy(i => i.DalGiorno));
    }

    /// <summary>La sera: una frase di qualcuno. Novena, bar ed ex cinema ne hanno di proprie, poi le altre.</summary>
    public static Indizio Serata(GameState s, Sera sera)
    {
        string prime = sera == Sera.Novena ? "p_tempio p_scarto" : sera == Sera.Bar ? "p_bestia p_timbro p_frollare" : "p_purificati p_conferma";
        return Dai(s, Tutti.Where(i => i.Strada == Strada.Parole).OrderBy(i => prime.Contains(i.Id) ? 0 : 1).ThenBy(i => i.DalGiorno));
    }

    /// <summary>Cucinando dal quaderno si volta pagina e si legge una nota di Anna.</summary>
    public static Indizio Ricettario(GameState s) => Dai(s, Tutti.Where(i => i.Strada == Strada.Quaderno));
}
