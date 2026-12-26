/// <summary>
/// Il primo giorno guidato dai pensieri del bottegaio. Logica pura: il passo corrente si ricava da GameState
/// (i passi compiuti stanno in Clues, «primo:Passo»); chi guarda cosa fa il giocatore è Game/PrimoGiornoRegia.cs.
/// </summary>
public static class PrimoGiorno
{
    public enum Passo { Sveglia, Giulia, Bottega, Apri, Prendi, Scaffale, Prezzo, Cliente, Resto, Ordine, Chiusura, Campana, Cena, Letto, Camion, Consegna }

    public static bool Fatto(GameState s, Passo p) => s.Clues.Contains("primo:" + p);

    /// <summary>Segna un passo; quelli che per forza venivano prima si danno per fatti, così nessuno resta bloccato.</summary>
    public static void Segna(GameState s, Passo p)
    {
        var da = p >= Passo.Sveglia && p <= Passo.Apri ? Passo.Sveglia : p >= Passo.Prendi && p <= Passo.Resto ? Passo.Prendi : p;
        for (; da <= p; da++) s.Clues.Add("primo:" + da);
    }

    /// <summary>Il pensiero di adesso, o null: finito, oppure non è ancora il momento.</summary>
    public static Passo? Corrente(GameState s)
    {
        bool sera = Giornata.Serale(s.Phase), pome = s.Phase == GamePhase.ShopAfternoon;
        if (s.Phase == GamePhase.Night || s.Phase == GamePhase.Ending) return null;
        if (s.Day == 1)
        {
            for (var p = Passo.Sveglia; p <= Passo.Letto; p++)
            {
                if (Fatto(s, p) || sera && p < Passo.Campana || p == Passo.Giulia && (pome || s.Phase == GamePhase.Lunch)) continue;
                if (p == Passo.Chiusura && !pome || p >= Passo.Campana && !sera) return null;
                return p;
            }
            return null;
        }
        // il secondo giorno: il camion e le consegne. Solo per chi la guida l'ha avuta (i salvataggi vecchi no).
        if (s.Day != 2 || !Fatto(s, Passo.Sveglia) || sera || s.Phase == GamePhase.Morning) return null;
        if (!Fatto(s, Passo.Camion) && Fatto(s, Passo.Ordine)) return Passo.Camion;
        return Fatto(s, Passo.Consegna) ? (Passo?)null : Passo.Consegna;
    }

    public static string Pensiero(Passo p, bool promemoria = false)
    {
        switch (p)
        {
            case Passo.Sveglia: return promemoria ? "Ancora a letto stai? Forza." : "Lunedì. Alzati, va'. La bottega non si apre da sola.";
            case Passo.Giulia: return promemoria ? "La bambina aspetta con la cartella. Portiamola." : "Giulia ha la scuola. La accompagno io, giù per Via Manzoni.";
            case Passo.Bottega: return promemoria ? "La bottega è ancora chiusa. Andiamo." : "Adesso in bottega.";
            case Passo.Apri: return promemoria ? "Con il cartello su CHIUSO non entra nessuno." : "Accendo la luce e giro il cartello sulla porta.";
            case Passo.Prendi: return promemoria ? "La roba in magazzino non cammina da sola." : "Stamattina è rimasta della roba di là, in magazzino. Va sullo scaffale.";
            case Passo.Scaffale: return promemoria ? "Sullo scaffale, dove c'è il buco." : "Questo va al posto suo, sullo scaffale.";
            case Passo.Prezzo: return promemoria ? "Senza prezzo nessuno lo compra." : "Ora ci metto il prezzo.";
            case Passo.Cliente: return promemoria ? "Quando arriva qualcuno, mi metto alla cassa." : "Mo' aspettiamo. Qualcuno scende, prima o poi.";
            case Passo.Resto: return promemoria ? "Aspetta alla cassa. Non facciamolo invecchiare." : "Alla cassa. Prendo i soldi e do il resto giusto.";
            case Passo.Ordine: return promemoria ? "Se non ordino, domani vendo scaffali vuoti." : "La roba cala. Segno l'ordine nel registro del camion, in magazzino.";
            case Passo.Chiusura: return promemoria ? "Posso chiudere quando voglio, dal cartello." : "Stasera giro il cartello e chiudo.";
            case Passo.Campana: return "La campana. Per oggi basta. Se Giulia viene con me, le do la mano.";
            case Passo.Cena: return promemoria ? "Non la mando a letto digiuna." : "Giulia deve mangiare. A casa, in cucina.";
            case Passo.Letto: return "A letto, va'. Domani si ricomincia.";
            case Passo.Camion: return "Il camion è passato. La roba sta in magazzino.";
            default: return promemoria ? "Quella spesa aspetta. Dove va l'ho scritto nel quaderno." : "C'è chi non può scendere: la spesa gliela porto io. Me lo sono segnato.";
        }
    }

    /// <summary>La riga del quaderno, o null se non c'è un passo in corso.</summary>
    public static string Riga(GameState s)
    {
        switch (Corrente(s))
        {
            case Passo.Sveglia: return "Alzarsi.";
            case Passo.Giulia: return "Portare Giulia a scuola, giù per Via Manzoni.";
            case Passo.Bottega: return "Andare in bottega.";
            case Passo.Apri: return "Accendere la luce e girare il cartello sulla porta.";
            case Passo.Prendi: return "Prendere la roba in magazzino.";
            case Passo.Scaffale: return "Metterlo sullo scaffale.";
            case Passo.Prezzo: return "Mettergli il prezzo.";
            case Passo.Cliente: return "Aspettare il primo cliente.";
            case Passo.Resto: return "Alla cassa: incassare e dare il resto.";
            case Passo.Ordine: return "Ordinare al camion, dal registro in magazzino.";
            case Passo.Chiusura: return "A sera, chiudere dal cartello.";
            case Passo.Campana: return "La sera è dove vai; Giulia viene se le dai la mano.";
            case Passo.Cena: return "La cena di Giulia.";
            case Passo.Letto: return "A letto.";
            default: return null; // camion e consegne: le scrive già Giornata
        }
    }
}

/// <summary>I clienti dei primi giorni: pochi e uno alla volta, poi a regime dal quarto.</summary>
public static class Clientela
{
    public const int GiornoBanco = 2, GiornoCredito = 3;

    /// <summary>Quanti entrano in tutto nella giornata.</summary>
    public static int Totale(int giorno) => giorno == 1 ? 7 : giorno == 2 ? 13 : giorno == 3 ? 18 : int.MaxValue;

    /// <summary>Quanti insieme. Il primo del primo giorno ha la bottega tutta per sé.</summary>
    public static int Insieme(int giorno, int entrati) => giorno == 1 ? entrati < 2 ? 1 : 2 : giorno == 2 ? 2 : giorno == 3 ? 3 : int.MaxValue;

    /// <summary>Di quanto si allunga l'attesa tra un ingresso e l'altro.</summary>
    public static float Pausa(int giorno) => giorno == 1 ? 2.3f : giorno == 2 ? 1.5f : giorno == 3 ? 1.15f : 1f;
}
