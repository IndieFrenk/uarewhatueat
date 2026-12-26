using System.Collections.Generic;

/// <summary>Il giro dell'apecar: consegne a chi non puo' uscire, spesa del fornitore, capienza dei mezzi. Logica pura.</summary>
public static class Consegne
{
    public const int Cassone = 20, Portapacchi = 1;

    /// <summary>Parcheggi (x, z, verso in gradi): fuori dai muri e dai passaggi dei paesani.</summary>
    public static readonly float[] ParcheggioApecar = { 9.5f, -8f, 90f }, ParcheggioVespina = { 8.6f, -4.4f, 90f };

    public sealed class Consegna
    {
        public string Chi, Prodotto, Motivo, Dove;
        public int Quantita, Paga;
    }

    /// <summary>Si consegna dal secondo giorno: il primo c'è già la bottega da imparare.</summary>
    public const int PrimoGiornoConsegne = 2;

    // solo chi non ha un banco o una cattedra da tenere. Le porte sono quelle di VillageRoutine.Homes: stessa via della bottega, la chiesa a est, la trattoria a ovest
    static readonly string[] ACasa = { "vecchia", "concetta", "salvatore" };

    static (string motivo, string dove) Perche(string chi) =>
        chi == "vecchia" ? ("Nonna Caterina ha le gambe gonfie e le scale non le scende.", "sulla via della bottega, verso la chiesa: la porta dopo Concetta") :
        chi == "concetta" ? ("Concetta ha la febbre e sta a letto.", "sulla via della bottega, verso la chiesa: la porta prima di Nonna Caterina") :
        ("Salvatore s'è bloccato con la schiena.", "sulla via della bottega, dall'altra parte: passata la trattoria");

    /// <summary>Oggi «id» aspetta la spesa a casa: non esce e non passa in bottega.</summary>
    public static bool ACasaOggi(int seme, GameState s, string id) =>
        System.Array.IndexOf(ACasa, id) >= 0 && DelGiorno(seme, s.Day, s.Villagers.FindAll(v => !v.Taken).ConvertAll(v => v.Id)).Exists(c => c.Chi == id);
    static readonly string[] Spesa = { "pane_forno", "latte", "passata", "farina", "uova_paese", "biscotti", "cracker" };
    static readonly string[] DalCamion = { "biscotti", "cracker", "merendine", "patatine", "zucchero", "brodo_dadi" };

    static int Sorte(int seme, int giorno, int k)
    {
        unchecked
        {
            uint h = (uint)(seme * 73856093) ^ (uint)(giorno * 19349663) ^ (uint)(k * 83492791);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return (int)(h & 0x7fffffff);
        }
    }

    /// <summary>Consegne a paesani ancora vivi, uguali per seme e giorno: nessuna il primo giorno e la domenica, poi una, poi due.</summary>
    public static List<Consegna> DelGiorno(int seme, int giorno, ICollection<string> vivi)
    {
        var chi = new List<string>();
        foreach (var id in ACasa) if (vivi.Contains(id)) chi.Add(id);
        var lista = new List<Consegna>();
        int quante = giorno < PrimoGiornoConsegne || giorno == Giornata.Domenica ? 0 : giorno == PrimoGiornoConsegne ? 1 : 2;
        for (int i = 0; i < quante && chi.Count > 0; i++)
        {
            int k = Sorte(seme, giorno, i + 1) % chi.Count;
            var p = Catalog.Get(Spesa[Sorte(seme, giorno, i + 10) % (chi[k] == "vecchia" ? Spesa.Length - 2 : Spesa.Length)]); // Nonna Caterina non tocca i confezionati, in fondo alla lista
            int n = 1 + Sorte(seme, giorno, i + 20) % 3;
            var (motivo, dove) = Perche(chi[k]);
            lista.Add(new Consegna { Chi = chi[k], Prodotto = p.Id, Quantita = n, Paga = n * p.BasePrice + 500, Motivo = motivo, Dove = dove });
            chi.RemoveAt(k);
        }
        return lista;
    }

    /// <summary>La cassa del fornitore al posto di blocco: 8 confezionati, a coppie.</summary>
    public static List<string> Fornitore(int giorno)
    {
        var lista = new List<string>();
        for (int i = 0; i < 4; i++)
        {
            string id = DalCamion[(giorno + i) % DalCamion.Length];
            lista.Add(id); lista.Add(id);
        }
        return lista;
    }
}
