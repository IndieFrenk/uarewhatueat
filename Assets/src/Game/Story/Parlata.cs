/// <summary>
/// Il discorso a scelte: la battuta esce nella nuvoletta di chi parla, le risposte nella lista in basso
/// (mai sopra il volto). Le conseguenze si vedono solo dalle reazioni.
/// </summary>
public static class Parlata
{
    /// <summary>Apre il prossimo discorso con chi è in figura. False se per ora non ha altro da dire.</summary>
    public static bool Apri(VillageFigure figura) => Apri(figura.Persona.Id, figura.Persona.Name, figura);

    /// <summary>Anche per profeti («profeta_elia», «profeta_nives») e posti di blocco («agente1..3»); figura può essere null.</summary>
    public static bool Apri(string chi, string nome, VillageFigure figura)
    {
        var s = GameState.Current;
        if (s == null || UIKit.MenuOpen) return false;
        return Ingrediente(chi, nome, () => Discorso(s, chi, nome, figura)) || Discorso(s, chi, nome, figura);
    }

    /// <summary>Se «chi» ha l'ingrediente di una ricetta di Anna, prima si può comprare. False se non ne ha.</summary>
    public static bool Ingrediente(string chi, string nome, System.Action altro)
    {
        var s = GameState.Current;
        int prezzo = GlobalConfig.Instance.ingredienteNatale;
        var r = System.Array.Find(Natale.Quaderno, x => x.Chi == chi);
        if (r == null || s.Day < 2 || s.Clues.Contains("dispensa:" + r.Id) || s.Clues.Contains("piatto:" + r.Id) || !Natale.SiPuoFare(s, r.Id)) return false;
        UIKit.Choices(nome, $"Anna le ricette le scriveva in un quaderno. Per Natale voglio rifare questa: {r.Nome}.\nMi manca: {r.Ingrediente}.",
            new[] { $"Compra · L. {HUD.Lire(prezzo)}", "Parla d'altro" }, i =>
        {
            if (i != 0) { altro(); return; }
            if (s.Money.Savings < prezzo) { UIKit.Toast("Non hai abbastanza lire."); return; }
            if (Natale.MettiDaParte(s, r.Id)) s.Money.Spend(prezzo);
            Braccia.Fai(Gesto.Prendi);
            UIKit.Toast("In dispensa: " + r.Ingrediente + ".");
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
        return true;
    }

    static bool Discorso(GameState s, string chi, string nome, VillageFigure figura)
    {
        var c = Discorsi.Prossima(s, chi);
        if (c == null) return false;
        if (figura && WorldAnchors.Player) figura.Guarda(WorldAnchors.Player.position);
        Mostra(s, c, nome, figura, c.Apertura);
        return true;
    }

    static void Mostra(GameState s, Conversazione c, string nome, VillageFigure figura, string detto)
    {
        var testi = new string[c.Scelte.Length];
        for (int i = 0; i < testi.Length; i++) testi[i] = c.Scelte[i].Testo;
        // si prova prima la nuvoletta; troppo lontano o senza figura, la battuta va nel riquadro
        string corpo = Dice(figura, detto, true) ? "" : detto;
        // Esc = te ne vai senza rispondere: niente conseguenze
        UIKit.Choices(nome, corpo, testi, i =>
        {
            var scelta = c.Scelte[i];
            var poi = Discorsi.Rispondi(s, c, scelta);
            if (poi != null) Mostra(s, poi, nome, figura, scelta.Reazione + " " + poi.Apertura);
            else if (!Dice(figura, scelta.Reazione)) UIKit.Toast($"{nome}: «{scelta.Reazione}»", 7f);
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }

    static bool Dice(VillageFigure figura, string testo, bool domanda = false)
    {
        if (!figura) return false;
        Fumetto.Di(figura, testo, 2, 0, domanda);
        return Fumetto.Sta(figura);
    }
}
