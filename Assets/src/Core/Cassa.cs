using System;

/// <summary>
/// Cassa meccanica in lire: cassetto per taglio, fondo, quadratura. Logica pura (tools/LogicTests).
/// Le somme sono array "pezzi per taglio", nello stesso ordine di Tagli.
/// </summary>
public class Cassa
{
    public static readonly int[] Tagli = { 1000, 2000, 5000, 10000, 50000, 100000, 50, 100, 200, 500 };
    public const int Banconote = 6; // i primi sei tagli sono di carta, il resto monete

    /// <summary>Fondo cassa di ogni mattina (188.000 lire).</summary>
    static readonly int[] Fondo = { 20, 10, 6, 5, 1, 0, 20, 30, 20, 20 };

    public readonly int[] Cassetto = (int[])Fondo.Clone();
    public int Atteso { get; private set; } = Valore(Fondo);
    /// <summary>Merce buttata da ultima chiusura, al costo.</summary>
    public int Scarti;

    public static int Valore(int[] pezzi)
    {
        int somma = 0;
        for (int i = 0; i < Tagli.Length; i++) somma += pezzi[i] * Tagli[i];
        return somma;
    }

    /// <summary>La moneta più piccola è da 50.</summary>
    public static int Arrotonda(int lire) => (lire + 25) / 50 * 50;

    public void Registra(int lire) => Atteso += lire;

    /// <summary>Chiusura: ritorna contato - atteso (negativo = ammanco), versa l'eccesso e rimette il fondo.</summary>
    public int Chiudi()
    {
        int differenza = Valore(Cassetto) - Atteso;
        Array.Copy(Fondo, Cassetto, Fondo.Length);
        Atteso = Valore(Fondo);
        Scarti = 0;
        return differenza;
    }

    /// <summary>Compone esattamente la cifra con i pezzi disponibili (meno pezzi possibile). Null se non si può.</summary>
    public static int[] Componi(int lire, int[] disponibili)
    {
        if (lire < 0 || lire % 50 != 0) return null;
        int n = lire / 50;
        // zaino 0/1 sui gruppi binari di ogni taglio: il goloso fallisce (600 con 500 + 3×200)
        var gruppi = new System.Collections.Generic.List<(int taglio, int pezzi)>();
        for (int i = 0; i < Tagli.Length; i++)
        {
            int resta = Math.Min(disponibili[i], lire / Tagli[i]);
            for (int k = 1; resta > 0; k *= 2)
            {
                int q = Math.Min(k, resta);
                gruppi.Add((i, q));
                resta -= q;
            }
        }
        var minimo = new int[n + 1];
        for (int a = 1; a <= n; a++) minimo[a] = int.MaxValue;
        var preso = new bool[gruppi.Count][];
        for (int g = 0; g < gruppi.Count; g++)
        {
            preso[g] = new bool[n + 1];
            int v = gruppi[g].pezzi * Tagli[gruppi[g].taglio] / 50;
            for (int a = n; a >= v; a--)
                if (minimo[a - v] != int.MaxValue && minimo[a - v] + gruppi[g].pezzi < minimo[a])
                {
                    minimo[a] = minimo[a - v] + gruppi[g].pezzi;
                    preso[g][a] = true;
                }
        }
        if (minimo[n] == int.MaxValue) return null;
        var scelta = new int[Tagli.Length];
        for (int g = gruppi.Count - 1; g >= 0; g--)
            if (preso[g][n])
            {
                scelta[gruppi[g].taglio] += gruppi[g].pezzi;
                n -= gruppi[g].pezzi * Tagli[gruppi[g].taglio] / 50;
            }
        return scelta;
    }

    /// <summary>I pezzi che il cliente tira fuori per pagare: a volte giusti, di solito arrotondati in su.</summary>
    public static int[] Pagamento(int dovuto, Random rng)
    {
        int cifra = dovuto;
        if (rng.Next(100) >= 30)
        {
            var tondi = dovuto > 10000 ? new[] { 5000, 10000, 50000, 100000 } : new[] { 1000, 2000, 5000, 10000 };
            int t = tondi[rng.Next(tondi.Length)];
            cifra = (dovuto + t - 1) / t * t;
        }
        var molti = new int[Tagli.Length];
        for (int i = 0; i < molti.Length; i++) molti[i] = cifra / Tagli[i];
        return Componi(cifra, molti);
    }
}

public enum EsitoResto { Giusto, Troppo, Poco }

/// <summary>Una vendita alla cassa: soldi sul banco, in mano, nel cassetto, resto. Annullabile fino alla chiusura.</summary>
public class Vendita
{
    public readonly int Dovuto, Pagato;
    public readonly int[] Banco, Mano = new int[Cassa.Tagli.Length], Resto = new int[Cassa.Tagli.Length];
    public bool RestoDato { get; private set; }
    public bool Chiusa { get; private set; }
    readonly Cassa cassa;
    readonly int[] prima;

    public int DaRendere => Pagato - Dovuto;

    public Vendita(Cassa cassa, int dovuto, int[] pagamento)
    {
        this.cassa = cassa;
        Dovuto = dovuto;
        Banco = (int[])pagamento.Clone();
        Pagato = Cassa.Valore(pagamento);
        prima = (int[])cassa.Cassetto.Clone();
    }

    public void Prendi(int taglio)
    {
        if (Chiusa || Banco[taglio] == 0) return;
        Banco[taglio]--;
        Mano[taglio]++;
    }

    /// <summary>E sullo scomparto: ripone i soldi del cliente di quel taglio, altrimenti ne preleva uno per il resto.</summary>
    public void Scomparto(int taglio)
    {
        if (Chiusa) return;
        if (Mano[taglio] > 0)
        {
            cassa.Cassetto[taglio] += Mano[taglio];
            Mano[taglio] = 0;
        }
        else if (!RestoDato && DaRendere > 0 && cassa.Cassetto[taglio] > 0)
        {
            cassa.Cassetto[taglio]--;
            Resto[taglio]++;
        }
    }

    /// <summary>Riporta nel cassetto il resto preparato e non ancora porto.</summary>
    public void Rimetti()
    {
        for (int i = 0; i < Resto.Length; i++)
        {
            cassa.Cassetto[i] += Resto[i];
            Resto[i] = 0;
        }
    }

    /// <summary>Tasto rapido: ripone i soldi del cliente e prepara il resto esatto. False se i tagli non bastano.</summary>
    public bool RestoGiusto()
    {
        if (Chiusa) return false;
        for (int i = 0; i < Banco.Length; i++)
        {
            cassa.Cassetto[i] += Banco[i] + Mano[i];
            Banco[i] = Mano[i] = 0;
        }
        if (RestoDato) return true;
        Rimetti();
        var scelta = Cassa.Componi(DaRendere, cassa.Cassetto);
        if (scelta == null) return false;
        for (int i = 0; i < scelta.Length; i++)
        {
            cassa.Cassetto[i] -= scelta[i];
            Resto[i] = scelta[i];
        }
        return true;
    }

    /// <summary>Porge il resto. Se manca più della tolleranza il cliente non lo accetta.</summary>
    public EsitoResto Porgi(int tolleranza)
    {
        int dato = Cassa.Valore(Resto);
        if (dato < DaRendere - tolleranza) return EsitoResto.Poco;
        Array.Clear(Resto, 0, Resto.Length);
        RestoDato = true;
        return dato > DaRendere ? EsitoResto.Troppo : EsitoResto.Giusto;
    }

    bool SoldiFuori => Cassa.Valore(Banco) + Cassa.Valore(Mano) > 0;

    /// <summary>Cosa manca per chiudere il cassetto, null se si può.</summary>
    public string Manca => SoldiFuori ? "Metti i soldi nel cassetto" : DaRendere > 0 && !RestoDato ? "Porgi il resto" : null;

    /// <summary>Chiude e registra una volta sola.</summary>
    public bool Chiudi()
    {
        if (Chiusa || Manca != null) return false;
        Chiusa = true;
        cassa.Registra(Dovuto);
        return true;
    }

    /// <summary>Il cliente se ne va: cassetto com'era, soldi restituiti.</summary>
    public void Annulla()
    {
        if (Chiusa) return;
        Chiusa = true;
        Array.Copy(prima, cassa.Cassetto, prima.Length);
    }
}
