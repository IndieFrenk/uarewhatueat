using System.Linq;
using UnityEngine;

/// <summary>La serata all'ex cinema: si gira, si beve o non si beve, ci si siede. Quello che si sente arriva da seduti, al primo bicchiere, o dopo un minuto.</summary>
public static class SeraScena
{
    public static void ExCinema()
    {
        var s = GameState.Current;
        int sera = s.Day, preso = s.Protagonist.EatenToday.Count();
        TimeManager.SetClock(Mathf.Max(21f, GlobalConfig.Instance.currentHour + GlobalConfig.Instance.currentMinute / 60f));
        string testo = Natale.ExCinema(sera);
        float entro = Time.time + 60;
        Regia.Avvia(ScenaViva.Ascolta(Luogo.ExCinema, "Elia", chi => BottegheScena.InStanza(Botteghe.Setta, chi == "Nives" ? "predicatore1" : "predicatore0"), testo,
            () => Time.time > entro || s.Protagonist.EatenToday.Count() > preso,
            () => s == GameState.Current && s.Day == sera && Giornata.Serale(s.Phase)));
    }
}
