using System.Collections.Generic;

/// <summary>Il giro dell'apecar: consegne a chi non puo' uscire, spesa del fornitore, capienza dei mezzi. Logica pura.</summary>
public static class Consegne
{
    public const int Cassone = 20, Portapacchi = 1;

    /// <summary>Parcheggi (x, z, verso in gradi): fuori dai muri e dai passaggi dei paesani.</summary>
    public static readonly float[] ParcheggioApecar = { 9.5f, -8f, 90f }, ParcheggioVespina = { 8.6f, -4.4f, 90f };

    public sealed class Consegna
    {
        public string Chi, Prodotto;
        public int Quantita, Paga;
    }

    static readonly string[] ACasa = { "vecchia", "concetta", "salvatore", "rosa", "lucia" };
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

    /// <summary>2 o 3 consegne a paesani ancora vivi, uguali per seme e giorno.</summary>
    public static List<Consegna> DelGiorno(int seme, int giorno, ICollection<string> vivi)
    {
        var chi = new List<string>();
        foreach (var id in ACasa) if (vivi.Contains(id)) chi.Add(id);
        var lista = new List<Consegna>();
        int quante = 2 + Sorte(seme, giorno, 0) % 2;
        for (int i = 0; i < quante && chi.Count > 0; i++)
        {
            int k = Sorte(seme, giorno, i + 1) % chi.Count;
            var p = Catalog.Get(Spesa[Sorte(seme, giorno, i + 10) % (chi[k] == "vecchia" ? Spesa.Length - 2 : Spesa.Length)]); // Nonna Caterina non tocca i confezionati, in fondo alla lista
            int n = 1 + Sorte(seme, giorno, i + 20) % 3;
            lista.Add(new Consegna { Chi = chi[k], Prodotto = p.Id, Quantita = n, Paga = n * p.BasePrice + 500 });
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
