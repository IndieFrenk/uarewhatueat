using System;
using System.Collections.Generic;

/// <summary>Dove un paesano sta «al chiuso» per le botteghe.</summary>
public enum Ruolo { Negoziante, Cliente, Fedele }

public struct Turno
{
    public string Who, Luogo;
    public Ruolo Ruolo;
}

/// <summary>Un pezzo che il negozio mette sul banco ogni giorno.</summary>
public struct Merce
{
    public string Id;
    public int PerGiorno;
    public Merce(string id, int perGiorno) { Id = id; PerGiorno = perGiorno; }
}

/// <summary>
/// Botteghe del paese e chiesa: chi lavora dove e quando, scorte del giorno, offerte e candele. Logica pura
/// (tools/LogicTests). Un'istanza sta in GameState.Botteghe; le scene (Game/) e le routine leggono da qui.
/// Le fasce orarie coincidono con quelle di VillageRoutine.Block, così chi entra o esce non cambia a metà fascia.
/// </summary>
public class Botteghe
{
    public const string Panificio = "panificio", Macelleria = "macelleria", Fioraia = "fioraia", Chiesa = "chiesa";
    public static readonly string[] Negozi = { Panificio, Macelleria, Fioraia };

    /// <summary>Semi e primo giorno della settimana (0 = lunedì): li imposta il gioco da GlobalConfig.</summary>
    public int Seme = 1994, PrimoGiorno = 0;

    public static string Negoziante(string luogo) => luogo switch
    {
        Panificio => "rosa",       // nessun fornaio nel Roster: il forno lo tiene Rosa
        Macelleria => "macellaio",
        Fioraia => "fioraia",
        Chiesa => "parroco",
        _ => null
    };

    public static Merce[] Banco(string luogo) => luogo switch
    {
        Panificio => new[] { new Merce("pane_forno", 4) },
        Macelleria => new[] { new Merce("carne_paese", 3), new Merce("prosciutto", 1) },
        Fioraia => new[] { new Merce("ortaggi", 3), new Merce("erbe", 3) },
        _ => new Merce[0]
    };

    // {apre, chiude} a coppie
    static readonly float[] forno = { 7, 13 }, bottega = { 7, 13, 15.5f, 20 }, domenica = { 7, 10, 12.5f, 13 }, chiesa = { 7, 22 };

    public static float[] Orari(string luogo, int weekday) =>
        luogo == Chiesa ? chiesa : weekday == 6 ? domenica : luogo == Panificio ? forno : bottega;

    static bool Dentro(float[] orari, float ora)
    {
        for (int i = 0; i + 1 < orari.Length; i += 2)
            if (ora >= orari[i] && ora < orari[i + 1]) return true;
        return false;
    }

    public static string OrariScritti(string luogo, int weekday)
    {
        var o = Orari(luogo, weekday);
        string H(float h) => $"{(int)h}.{(int)((h % 1) * 60):00}";
        var parti = new List<string>();
        for (int i = 0; i + 1 < o.Length; i += 2) parti.Add(H(o[i]) + " - " + H(o[i + 1]));
        return string.Join("  /  ", parti);
    }

    public static bool Preso(GameState s, string luogo) => s.Find(Negoziante(luogo))?.Taken ?? false;

    /// <summary>Negozio: aperto nell'orario e finché il negoziante c'è. La chiesa resta aperta anche senza parroco.</summary>
    public static bool Aperto(GameState s, string luogo, int weekday, float ora) =>
        Dentro(Orari(luogo, weekday), ora) && (luogo == Chiesa || !Preso(s, luogo));

    // ---------------------------------------------------------------- messa e rosario

    public static bool Messa(int weekday, float ora) => weekday == 6 && ora >= 10 && ora < 12.5f;
    public static bool Rosario(float ora) => ora >= 18 && ora < 20;

    static readonly string[] allaMessa = { "vecchia", "rosa", "fioraia", "macellaio", "lucia", "salvatore", "concetta", "mimmo" };
    static readonly string[] alRosario = { "vecchia", "rosa", "salvatore", "lucia" };

    /// <summary>I fedeli sulle panche adesso (il parroco non è contato).</summary>
    public static List<string> Fedeli(GameState s, int weekday, float ora)
    {
        var lista = new List<string>();
        var chi = Messa(weekday, ora) ? allaMessa : Rosario(ora) ? alRosario : null;
        if (chi != null)
            foreach (var id in chi)
                if (s.Find(id) is Villager v && !v.Taken) lista.Add(id);
        return lista;
    }

    // ---------------------------------------------------------------- clienti

    const int ClientiPerNegozio = 2;

    /// <summary>
    /// Chi oggi fa la spesa, dove e in quale fascia (VillageRoutine.Block). Stesso seme = stessi clienti.
    /// Ci va chi mangia almeno per metà naturale, una volta al giorno.
    /// </summary>
    public List<(string who, string luogo, int fascia)> Clienti(GameState s)
    {
        var giro = new List<(string, string, int)>();
        int weekday = Weekday(s.Day);
        var liberi = s.Villagers.FindAll(v => !v.Taken && v.Id != "vittorio" && v.Habits.TryGetValue(FoodKind.Natural, out float w) && w >= .5f);
        foreach (var n in Negozi) liberi.RemoveAll(v => v.Id == Negoziante(n));
        var rng = new Random(Seme * 31 + s.Day * 977);
        foreach (var luogo in Negozi)
        {
            if (Preso(s, luogo)) continue;
            // domenica: solo la prima fascia del mattino (8-10); altri giorni 8-10 e 10-12.30
            for (int i = 0; i < ClientiPerNegozio && liberi.Count > 0; i++)
            {
                int k = rng.Next(liberi.Count);
                giro.Add((liberi[k].Id, luogo, weekday == 6 ? 1 : 1 + i));
                liberi.RemoveAt(k);
            }
        }
        return giro;
    }

    public int Weekday(int day) => (PrimoGiorno + day - 1) % 7;

    /// <summary>Chi è al chiuso adesso: negozianti al banco, clienti della fascia, parroco e fedeli in chiesa.</summary>
    public List<Turno> Turni(GameState s, float ora)
    {
        var turni = new List<Turno>();
        int weekday = Weekday(s.Day), fascia = VillageRoutine.Block(ora);
        foreach (var luogo in Negozi)
            if (Aperto(s, luogo, weekday, ora))
                turni.Add(new Turno { Who = Negoziante(luogo), Luogo = luogo, Ruolo = Ruolo.Negoziante });
        foreach (var c in Clienti(s))
            if (c.fascia == fascia && Aperto(s, c.luogo, weekday, ora))
                turni.Add(new Turno { Who = c.who, Luogo = c.luogo, Ruolo = Ruolo.Cliente });
        var fedeli = Fedeli(s, weekday, ora);
        if (fedeli.Count > 0)
        {
            if (!Preso(s, Chiesa)) turni.Add(new Turno { Who = Negoziante(Chiesa), Luogo = Chiesa, Ruolo = Ruolo.Negoziante });
            foreach (var id in fedeli)
                if (!turni.Exists(t => t.Who == id)) turni.Add(new Turno { Who = id, Luogo = Chiesa, Ruolo = Ruolo.Fedele });
        }
        return turni;
    }

    /// <summary>Per le routine: questo paesano è al chiuso, quindi non va disegnato in strada.</summary>
    public bool AlChiuso(GameState s, string id, float ora) => Turni(s, ora).Exists(t => t.Who == id);

    // ---------------------------------------------------------------- giornata

    /// <summary>Giorno a cui si riferiscono scorte e gesti qui sotto.</summary>
    public int Giorno;
    /// <summary>Pezzi comprati oggi dal giocatore (id prodotto → pezzi).</summary>
    public readonly Dictionary<string, int> Presi = new Dictionary<string, int>();
    /// <summary>Gesti già fatti oggi ("piatto", "piatto_giulia", "bibita1", ...).</summary>
    public readonly HashSet<string> Fatti = new HashSet<string>();

    void Oggi(int day)
    {
        if (Giorno == day) return;
        Giorno = day;
        Presi.Clear();
        Fatti.Clear();
    }

    /// <summary>True la prima volta della giornata.</summary>
    public bool Segna(int day, string gesto) { Oggi(day); return Fatti.Add(gesto); }
    public bool Fatto(int day, string gesto) { Oggi(day); return Fatti.Contains(gesto); }

    /// <summary>Pezzi ancora sul banco: scorta del giorno meno quelli del giocatore e dei clienti già passati.</summary>
    public int Rimasti(GameState s, string luogo, string id, float ora)
    {
        Oggi(s.Day);
        var banco = Banco(luogo);
        int scorta = 0;
        foreach (var m in banco) if (m.Id == id) scorta = m.PerGiorno;
        // i clienti prendono il primo prodotto del banco
        if (banco.Length > 0 && banco[0].Id == id)
            foreach (var c in Clienti(s))
                if (c.luogo == luogo && c.fascia <= VillageRoutine.Block(ora)) scorta--;
        Presi.TryGetValue(id, out int presi);
        return Math.Max(0, scorta - presi);
    }

    /// <summary>Prezzo al banco: sopra il listino della bottega, così rivendere non rende.</summary>
    public static int Prezzo(Product p, float ricarico, int minimo) =>
        Cassa.Arrotonda((int)Math.Round(Math.Max(p.BasePrice * ricarico, p.BasePrice + minimo)));

    /// <summary>Compra pezzi dal banco (tutti o nessuno). False se il negozio è chiuso, i pezzi o i soldi non bastano.</summary>
    public bool Compra(GameState s, string luogo, string id, float ora, int prezzo, int pezzi = 1)
    {
        if (pezzi <= 0 || !Aperto(s, luogo, Weekday(s.Day), ora) || Rimasti(s, luogo, id, ora) < pezzi || !s.Money.CanAfford(prezzo * pezzi)) return false;
        s.Money.Spend(prezzo * pezzi);
        Presi.TryGetValue(id, out int n);
        Presi[id] = n + pezzi;
        return true;
    }

    /// <summary>La spesa dei paesani finisce nei piatti. Chiamato da Night.Resolve.</summary>
    public void FineGiorno(GameState s)
    {
        foreach (var c in Clienti(s))
            s.Find(c.who).EatenToday.Add(FoodKind.Natural);
    }

    // ---------------------------------------------------------------- chiesa
    // Offerte e candele non proteggono e non toccano il marchio: la regola resta il cibo.

    public readonly List<(int giorno, int lire)> Offerte = new List<(int, int)>();
    public readonly HashSet<int> Candele = new HashSet<int>();

    public int TotaleOfferte
    {
        get { int t = 0; foreach (var o in Offerte) t += o.lire; return t; }
    }

    public bool Offri(GameState s, int lire)
    {
        if (lire <= 0 || !s.Money.CanAfford(lire)) return false;
        s.Money.Spend(lire);
        Offerte.Add((s.Day, lire));
        return true;
    }

    public bool Accendi(GameState s, int candela, int lire)
    {
        if (Candele.Contains(candela) || !s.Money.CanAfford(lire)) return false;
        s.Money.Spend(lire);
        Candele.Add(candela);
        return true;
    }
}
