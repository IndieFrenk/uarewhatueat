using UnityEngine;

/// <summary>La serata all'ex cinema: il giocatore è già dentro, ci è andato da solo.</summary>
public static class SeraScena
{
    public static void ExCinema()
    {
        var s = GameState.Current;
        TimeManager.SetClock(Mathf.Max(21f, GlobalConfig.Instance.currentHour + GlobalConfig.Instance.currentMinute / 60f));
        UIKit.Choices("L'ex cinema", Natale.ExCinema(s.Day), new[] { "Bevi e mangia con loro", "Ascolta soltanto" }, i =>
        {
            if (i != 0) return;
            s.Protagonist.EatenToday.Add(FoodKind.Alcohol); s.Protagonist.EatenToday.Add(FoodKind.Industrial);
            Braccia.Fai(Gesto.Prendi);
        }, UIKit.Page.Dialogue, UIKit.CloseMenu);
    }
}
