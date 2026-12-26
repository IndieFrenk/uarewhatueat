using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Com'è finito quel prodotto in mano al cliente.</summary>
public enum Mossa { Suo, Banco, Consigliato, Offerto }

/// <summary>Una riga del quaderno: chi, cosa, quando e com'era la fronte quel giorno.</summary>
public sealed class Acquisto
{
    public int Giorno;
    public string Chi, Cosa;
    public float Segno;
    public Mossa Mossa;
}

/// <summary>
/// Quello che la bottega sa del paese: gli acquisti di ognuno, il libretto dei crediti,
/// i pezzi aperti sul banco del taglio e il prodotto in vetrina. Riporta i fatti, non li spiega. Logica pura.
/// </summary>
public class Registro
{
    public readonly List<Acquisto> Righe = new List<Acquisto>();
    public readonly Dictionary<string, int> Debiti = new Dictionary<string, int>();                    // id paesano → lire
    public readonly Dictionary<string, (int grammi, int arrivo)> Aperti = new Dictionary<string, (int grammi, int arrivo)>(); // id prodotto
    public string Vetrina;                                                                             // id prodotto, null = vuota
    public int VetrinaArrivo, VetrinaPrezzo;

    public void Segna(int giorno, Villager v, Product p, Mossa m) =>
        Righe.Add(new Acquisto { Giorno = giorno, Chi = v.Id, Cosa = p.Id, Segno = v.Mark, Mossa = m });

    public int Debito(string chi) => Debiti.TryGetValue(chi, out int d) ? d : 0;

    // ---------------------------------------------------------------- il quaderno

    /// <summary>La fronte come la si vede dal banco, senza numeri.</summary>
    public static string Fronte(float segno) =>
        segno >= .7f ? "segno scuro" : segno >= .5f ? "segno chiaro" : segno >= MarkRules.VisibleThreshold ? "segno appena visibile" : "fronte liscia";

    static readonly string[] Settimana = { "lun", "mar", "mer", "gio", "ven", "sab", "dom" };
    static string Data(int giorno) => Settimana[(giorno - 1) % 7] + " " + Natale.Data(giorno);

    /// <summary>I paesani che hanno comprato qualcosa, dall'ultimo che si è visto.</summary>
    public List<string> Clienti() =>
        Righe.GroupBy(r => r.Chi).OrderByDescending(g => g.Max(r => r.Giorno)).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();

    /// <summary>La scheda di un paesano: gli ultimi giorni di spesa, una riga l'uno.</summary>
    public string Scheda(GameState s, string chi, int giorni = 4)
    {
        var v = s.Find(chi);
        var righe = new List<string> { (v?.Name ?? chi).ToUpperInvariant() };
        foreach (var g in Righe.Where(r => r.Chi == chi).GroupBy(r => r.Giorno).OrderByDescending(g => g.Key).Take(giorni).Reverse())
        {
            var cose = g.GroupBy(r => (r.Cosa, r.Mossa)).Select(x =>
                (Catalog.Get(x.Key.Cosa)?.Name ?? x.Key.Cosa) + (x.Count() > 1 ? " x" + x.Count() : "")
                + (x.Key.Mossa == Mossa.Consigliato ? " (consiglio tuo)" : x.Key.Mossa == Mossa.Offerto ? " (offerto)" : ""));
            righe.Add($"{Data(g.Key)}, {Fronte(g.Last().Segno)}: {string.Join(", ", cose)}");
        }
        if (v != null && v.Taken) righe.Add($"Dal {Natale.Data(v.TakenOnDay + 1)} non è più venuto nessuno a questo nome.");
        return string.Join("\n", righe);
    }

    /// <summary>Il libretto: chi deve cosa. I debiti di chi manca restano scritti.</summary>
    public string Libretto(GameState s) =>
        Debiti.All(d => d.Value <= 0) ? "Nessuno ha conti in sospeso."
            : string.Join("\n", Debiti.Where(d => d.Value > 0).Select(d =>
            {
                var v = s.Find(d.Key);
                return $"{v?.Name ?? d.Key}: L. {d.Value:#,0}".Replace(",", ".") + (v != null && v.Taken ? "   (non verrà)" : "");
            }));
}

/// <summary>Il servizio al cliente: pesare, consigliare, negare, offrire, far credito. Probabilità e conseguenze, senza Unity.</summary>
public static class Servizio
{
    public static readonly string[] AlTaglio = { "mortadella", "prosciutto", "formaggio_malga" };
    public const int Pezzo = 1000;         // grammi di un pezzo intero: il listino è al chilo
    public const int CreditoMassimo = 20000;

    // ---------------------------------------------------------------- la bilancia

    public enum Peso { Poco, Giusto, Abbondante }

    /// <summary>Un paesano non guarda il grammo: 12% in meno passa, oltre il 15% in più non lo paga.</summary>
    public static Peso Giudica(int chiesto, int pesato) =>
        pesato < chiesto * .88f ? Peso.Poco : pesato > chiesto * 1.15f ? Peso.Abbondante : Peso.Giusto;

    /// <summary>Le lire da pagare: al chilo, arrotondate a 50; quello che avanza sulla bilancia lo regali tu.</summary>
    public static int Conto(int alChilo, int chiesto, int pesato)
    {
        double grammi = Math.Min(pesato, chiesto * 1.15);
        return Math.Max(50, (int)Math.Round(alChilo * grammi / Pezzo / 50.0) * 50);
    }

    public static string InEtti(int grammi)
    {
        switch (grammi)
        {
            case 100: return "un etto";
            case 150: return "un etto e mezzo";
            case 200: return "due etti";
            case 250: return "due etti e mezzo";
            case 300: return "tre etti";
            default: return grammi + " grammi";
        }
    }

    // ---------------------------------------------------------------- le parole che contano

    static float Quota(Villager v, FoodKind k)
    {
        float tutto = v.Habits.Values.Sum();
        return tutto > 0 && v.Habits.TryGetValue(k, out float q) ? q / tutto : 0;
    }

    /// <summary>Quanto è probabile che prenda quello che gli consigli: conta la fiducia, e le abitudini tirano dalla loro parte.</summary>
    public static float Convince(Villager v, FoodKind lascia, FoodKind prende) =>
        Math.Max(.05f, Math.Min(.95f, .2f + .65f * v.Fiducia + .35f * (Quota(v, prende) - Quota(v, lascia))));

    /// <summary>Prova un consiglio. Se lo segue verso il cibo vero, gliene resta un po' l'abitudine.</summary>
    public static bool Consiglia(GameState s, Villager v, FoodKind lascia, FoodKind prende)
    {
        if (s.Rng.NextDouble() >= Convince(v, lascia, prende))
        {
            v.Fiducia = Fede.Limita(v.Fiducia - .01f, 0, 1);
            return false;
        }
        v.Habits.TryGetValue(prende, out float prima);
        v.Habits[prende] = prima + .1f;
        return true;
    }

    static int Bugie(GameState s, string chi) => s.Clues.Count(c => c.StartsWith("bugia:" + chi + ":"));

    /// <summary>«È finito», «è rovinato». Più lo ripeti alla stessa persona, meno ci casca. True se ci crede.</summary>
    public static bool Nega(GameState s, Villager v)
    {
        int gia = Bugie(s, v.Id);
        s.Clues.Add($"bugia:{v.Id}:{gia}");
        if (s.Rng.NextDouble() >= .15 + .2 * gia) return true;
        v.Fiducia = Fede.Limita(v.Fiducia - .08f, 0, 1);
        return false;
    }

    public static void Offri(Villager v) => v.Fiducia = Fede.Limita(v.Fiducia + .04f, 0, 1);

    // ---------------------------------------------------------------- il libretto

    /// <summary>Oggi non ha i soldi e chiede di segnare? Non a ridosso di Natale, non chi deve già, non per una spesa grossa.</summary>
    public static bool ChiedeCredito(GameState s, Villager v, int spesa, float probabilita) =>
        s.Day <= 8 && spesa <= CreditoMassimo && s.Registro.Debito(v.Id) == 0 && s.Rng.NextDouble() < probabilita;

    public static void Credito(GameState s, Villager v, int lire)
    {
        s.Registro.Debiti[v.Id] = s.Registro.Debito(v.Id) + lire;
        v.Fiducia = Fede.Limita(v.Fiducia + .05f, 0, 1);
    }

    /// <summary>Credito negato. True se i soldi alla fine saltano fuori, false se lascia la spesa.</summary>
    public static bool NegaCredito(GameState s, Villager v)
    {
        v.Fiducia = Fede.Limita(v.Fiducia - .04f, 0, 1);
        return s.Rng.NextDouble() < .6;
    }

    /// <summary>Pagando la spesa di oggi, a volte salda anche il vecchio. Ritorna le lire rientrate.</summary>
    public static int Salda(GameState s, Villager v)
    {
        int debito = s.Registro.Debito(v.Id);
        if (debito <= 0 || s.Rng.NextDouble() >= .35 + .5 * v.Fiducia) return 0;
        s.Registro.Debiti.Remove(v.Id);
        s.Money.Earn(debito);
        return debito;
    }

    // ---------------------------------------------------------------- la vetrina

    /// <summary>Quello che sta in vetrina viene voglia di comprarlo; un poco anche la roba dello stesso tipo.</summary>
    public static float PesoVetrina(GameState s, Product p)
    {
        var esposto = s.Registro.Vetrina == null ? null : Catalog.Get(s.Registro.Vetrina);
        if (esposto == null || Scorte.Stato(esposto, s.Registro.VetrinaArrivo, s.Day) == Freschezza.Scaduto) return 1;
        return esposto.Id == p.Id ? 2.5f : esposto.Kind == p.Kind ? 1.25f : 1;
    }

    // ---------------------------------------------------------------- la colazione di Giulia

    public static bool ColazioneFatta(GameState s) => s.Clues.Contains($"colazione:{s.Day}:vera") || s.Clues.Contains($"colazione:{s.Day}:pronta");

    /// <summary>Pane e latte non segnano la fronte ma tolgono la voglia di dolci; la merendina la fa contenta, e conta.</summary>
    public static bool Colazione(GameState s, bool vera)
    {
        if (ColazioneFatta(s)) return false;
        s.Clues.Add($"colazione:{s.Day}:" + (vera ? "vera" : "pronta"));
        if (!vera) s.Daughter.EatenToday.Add(FoodKind.Industrial);
        s.Daughter.Fiducia = Fede.Limita(s.Daughter.Fiducia + (vera ? .01f : .02f), 0, 1);
        return true;
    }

    /// <summary>Quanto cambia la voglia di dolci di nascosto, stasera.</summary>
    public static double VogliaDiDolci(GameState s) => s.Clues.Contains($"colazione:{s.Day}:vera") ? .6 : 1;
}

/// <summary>Il libro dei morti della parrocchia: è già successo. Lo dice con le parole di chi l'ha scritto, senza spiegarlo.</summary>
public static class Parrocchia
{
    public static readonly (string anno, string testo, string nota)[] Pagine =
    {
        ("1656", "«Non fu peste, come altrove. Per nove notti si vide un lume fermo sopra la serra. Mancarono anime trentuna, e di niuna si trovò il corpo.\n\nRestarono i pecorai e i poveri, che campavano d'erbe.»",
            "Libro dei morti, 1656: un lume sopra la serra, trentuno senza corpo. Restarono i poveri."),
        ("1817", "«Anno di fame. Il barone tenne festa per la Natività e dispensò zucchero e vino forte ai suoi. Dei convitati ne mancarono quaranta.\n\nChi non fu invitato è ancora qui. Il Signore ha vendemmiato.»",
            "Libro dei morti, 1817: quaranta spariti dopo la festa del barone. «Il Signore ha vendemmiato»."),
        ("1996", "Le ultime righe sono di Don Mario. La data, il nome. Dove va scritta la causa della morte ha lasciato bianco.\n\nSotto, a matita: «Anche allora era quasi Natale.»",
            "Libro dei morti, 1996: Don Mario lascia in bianco la causa."),
    };

    /// <summary>Quante pagine si possono leggere: il libro si apre dal giorno 4; la seconda la lascia vedere solo a chi si fida (o se non c'è più).</summary>
    public static int Leggibili(GameState s)
    {
        if (s.Day < 4) return 0;
        var don = s.Find("parroco");
        if (don != null && !don.Taken && don.Fiducia < .5f) return 1;
        return s.Villagers.Any(v => v.Taken) ? 3 : 2;
    }

    public static string Nota(string id) => id.StartsWith("parrocchia:") && int.TryParse(id.Substring(11), out int i) && i >= 0 && i < Pagine.Length ? Pagine[i].nota : null;
}
