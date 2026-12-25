using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>Una risposta possibile. Tono: R rassicura, D mette in dubbio, C verso la chiesa, S verso la setta, V cibo vero, T tace.</summary>
public sealed class Scelta
{
    public char Tono;
    public string Testo, Reazione;
    public int Passo = -1;   // la missione dell'alleanza avanza a questo passo (se era a quello prima)
    public string Poi;       // conversazione che segue subito
}

public sealed class Conversazione
{
    public string Id, Chi, Apertura, Gradisce;
    public int DaSettimana = 1, ASettimana = 4, Passo = -1;
    public bool Setta, Chiesa, Fiducia, Sfiducia, Preso, Chiusi, Seguito;
    public int Precisione; // quante condizioni ha: la più specifica passa avanti
    public Scelta[] Scelte;
}

/// <summary>Scelta della conversazione, conseguenze sui paesani e missione dell'alleanza. I testi sono in DiscorsiDati.</summary>
public static partial class Discorsi
{
    public const string Toni = "RDCSVT";
    public const int AlleanzaPronta = 4, AlleanzaRiuscita = 5, AlleanzaPersa = -1;

    static List<Conversazione> tutte;
    public static IReadOnlyList<Conversazione> Tutte => tutte ?? (tutte = Leggi());

    static List<Conversazione> Leggi()
    {
        var lista = new List<Conversazione>();
        foreach (var blocco in Dati)
        {
            var testa = blocco[0].Split('|'); // id|chi|condizioni|gradisce
            var c = new Conversazione { Id = testa[0], Chi = testa[1], Gradisce = testa[3], Apertura = blocco[1] };
            foreach (var cond in testa[2].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                c.Precisione++;
                if (cond == "t+") c.Setta = true;
                else if (cond == "t-") c.Chiesa = true;
                else if (cond == "f+") c.Fiducia = true;
                else if (cond == "f-") c.Sfiducia = true;
                else if (cond == "p") c.Preso = true;
                else if (cond == "q") c.Chiusi = true;
                else if (cond == "poi") c.Seguito = true;
                else if (cond[0] == 'a') { c.Passo = cond[1] - '0'; c.Precisione += 2; }
                else if (cond[0] == 's') // s2 = dalla seconda settimana, s2-3 = fino alla terza
                {
                    c.DaSettimana = cond[1] - '0';
                    if (cond.Length > 2) c.ASettimana = cond[3] - '0';
                }
                else throw new FormatException(cond);
            }
            c.Scelte = blocco.Skip(2).Select(riga =>
            {
                var p = riga.Split('|'); // tono|risposta|reazione|azione
                var s = new Scelta { Tono = p[0][0], Testo = p[1], Reazione = p[2] };
                if (p.Length > 3) { if (p[3][0] == 'a') s.Passo = p[3][1] - '0'; else s.Poi = p[3].Substring(1); }
                return s;
            }).ToArray();
            lista.Add(c);
        }
        return lista;
    }

    public static Conversazione Trova(string id) => Tutte.First(c => c.Id == id);

    /// <summary>I quattro tratti della storia (condizioni s2, s3, s4): giorni 1-3, 4-5, 6-7, 8-10.</summary>
    public static int Settimana(int giorno) => giorno <= 3 ? 1 : giorno <= 5 ? 2 : giorno <= 7 ? 3 : 4;

    static Villager Chi(GameState s, string id) => id == s.Daughter.Id ? s.Daughter : s.Find(id); // null per profeti e agenti

    static bool Valida(GameState s, Conversazione c)
    {
        int w = Settimana(s.Day);
        var v = Chi(s, c.Chi);
        if (w < c.DaSettimana || w > c.ASettimana || c.Passo >= 0 && s.Alleanza != c.Passo) return false;
        if (c.Preso && !s.Villagers.Exists(x => x.Taken) || c.Chiusi && !Quarantena.Attiva(s.Day)) return false;
        if (v == null) return true;
        if (c.Setta && v.Tendenza <= .2f || c.Chiesa && v.Tendenza >= -.2f || c.Fiducia && v.Fiducia < .65f || c.Sfiducia && v.Fiducia >= .45f) return false;
        // le missioni a due hanno bisogno di tutti e due
        return c.Passo < 0 || !s.Find("parroco").Taken && !s.Find("vittorio").Taken && s.MetConspiracist;
    }

    /// <summary>Nessuno parla di chi non c'è più come se ci fosse ancora.</summary>
    static bool Nomina(GameState s, Conversazione c)
    {
        var presi = s.Villagers.Where(v => v.Taken).Select(v => v.Name).ToList();
        return presi.Count > 0 && (Battute.Nomina(c.Apertura, presi) ||
            c.Scelte.Any(x => Battute.Nomina(x.Reazione, presi) || Battute.Nomina(x.Testo, presi)));
    }

    static bool Fatta(GameState s, string id) => s.Clues.Contains("disc:" + id);

    static int FatteOggi(GameState s, string chi) => s.Clues.Count(c => c.StartsWith($"oggi:{chi}:{s.Day}:"));

    /// <summary>Il discorso importante che si può fare adesso con lui, o null (allora solo due parole).</summary>
    public static Conversazione Prossima(GameState s, string chi)
    {
        var v = Chi(s, chi);
        if (v != null && v.Taken) return null;
        int limite = s.Par.discorsiAlGiorno + (v != null && v.Fiducia >= .75f ? 1 : 0);
        if (FatteOggi(s, chi) >= limite) return null;
        return Tutte.Where(c => c.Chi == chi && !c.Seguito && !Fatta(s, c.Id) && Valida(s, c) && !Nomina(s, c))
            .OrderByDescending(c => c.Precisione).ThenByDescending(c => c.DaSettimana).FirstOrDefault();
    }

    /// <summary>Applica la scelta: ritorna la conversazione che segue subito, o null.</summary>
    public static Conversazione Rispondi(GameState s, Conversazione c, Scelta scelta)
    {
        if (!c.Seguito) s.Clues.Add($"oggi:{c.Chi}:{s.Day}:{FatteOggi(s, c.Chi)}");
        s.Clues.Add("disc:" + c.Id);
        if (scelta.Passo >= 0 && s.Alleanza == scelta.Passo - 1) s.Alleanza = scelta.Passo;
        // un passo dell'alleanza andato storto si può ritentare un altro giorno
        else if (c.Passo >= 0 && s.Alleanza == c.Passo) s.Clues.Remove("disc:" + c.Id);

        var v = Chi(s, c.Chi);
        if (c.Chi.StartsWith("profeta")) Spingi(s, s.Protagonist, scelta.Tono, c.Gradisce, false);
        else if (v != null) Spingi(s, v, scelta.Tono, c.Gradisce, v == s.Daughter || Fede.Fermo(v.Id));
        return scelta.Poi == null ? null : Trova(scelta.Poi);
    }

    static void Spingi(GameState s, Villager v, char tono, string gradisce, bool fermo)
    {
        int i = Toni.IndexOf(tono);
        float resa = 1f / (1 + v.Toni[i] * .7f); // la terza volta che ripeti la stessa cosa non ascolta quasi più
        v.Toni[i]++;
        bool piace = gradisce.IndexOf(tono) >= 0;
        float fiducia = piace ? .09f : tono == 'T' ? .01f : tono == 'R' ? .03f : -.04f;
        v.Fiducia = Fede.Limita(v.Fiducia + fiducia * (fiducia > 0 ? resa : 1), 0, 1);
        float forza = s.Par.passoDiscorso * resa * (.5f + v.Fiducia) * (piace ? 1.3f : 1f);
        float t = v.Tendenza;
        if (tono == 'C') t -= forza;
        else if (tono == 'S') t += forza;
        else if (tono == 'D') t -= t > -.2f ? forza * .7f : 0;
        else if (tono == 'V')
        {
            t -= forza * .25f; if (piace || v.Fiducia >= .5f)
            {
                v.PastiVeri = 4;
                // l'abitudine cambia un poco, e resta
                v.Habits.TryGetValue(FoodKind.Natural, out float vero);
                v.Habits[FoodKind.Natural] = vero + .3f * resa;
            }
        }
        if (!fermo) v.Tendenza = Fede.Limita(t, -1, 1);
    }

    /// <summary>Dal giorno 7: se Don Mario e Vittorio si sono accordati, si apparecchia la tavola comune. Può fallire.</summary>
    public static void DomenicaAlleanza(GameState s)
    {
        if (s.Alleanza != AlleanzaPronta) return;
        if (s.Find("parroco").Taken || s.Find("vittorio").Taken) { s.Alleanza = AlleanzaPersa; return; }
        var ospiti = s.Villagers.Where(v => !v.Taken && !Fede.Fermo(v.Id) && v.Fiducia >= .55f && v.Tendenza < .45f).ToList();
        if (ospiti.Count < s.Par.fedeliPerAlleanza)
        {
            s.Alleanza = 2; // si riprova: tornare da Don Mario
            s.Clues.Remove("disc:parroco_all3");
            s.Clues.Remove("disc:vittorio_all4");
            s.Say("La tavola comune è andata quasi deserta. Don Mario sparecchia in silenzio. Si può riprovare.");
            return;
        }
        s.Alleanza = AlleanzaRiuscita;
        foreach (var v in ospiti)
        {
            v.Tendenza = Fede.Limita(v.Tendenza - .3f, -1, 1);
            v.PastiVeri = 3;
        }
        s.Say("La tavola comune è riuscita: pane, verdura, gente. All'ex cinema la musica si è sentita di meno.");
    }
}
