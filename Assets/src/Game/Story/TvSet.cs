using UnityEngine;

/// <summary>La TV di casa: di mattina si può guardare il TG. Ogni TG visto lascia l'indizio tv_dayN.</summary>
public class TvSet : Interactable
{
    public override string Prompt => "Accendi la TV";

    public override bool CanInteract =>
        GameState.Current != null && GameState.Current.Phase == GamePhase.Morning && !UIKit.MenuOpen;

    public override void Interact() => Show(0);
    public override Gesto Gesto => Gesto.TV;
    
    AudioSource voce; // il telegiornale, finché la finestra resta aperta
    
    void Update()
    {
        if (!voce || UIKit.MenuOpen) return;
        Destroy(voce.gameObject);
        Suono.Fai("casa/tv_spegni", transform.position, 1, 8);
    }

    void Show(int page)
    {
        var s = GameState.Current;
        var pages = StoryTexts.Tg(s.Day);
        s.Clues.Add($"tv_day{s.Day}");
        if (!voce)
        {
            Suono.Fai("casa/tv_accendi", transform.position, 1, 8);
            voce = Suono.Continuo("casa/tv_tg", transform, .6f, 8);
            voce.ignoreListenerPause = true;
        }
        bool last = page >= pages.Length - 1;
        var options = last ? new[] { "Spegni la TV" } : new[] { "Continua a guardare", "Spegni la TV" };
        UIKit.Choices("Telegiornale del mattino", pages[page], options, i =>
        {
            if (!last && i == 0) Show(page + 1);
        },UIKit.Page.News,UIKit.CloseMenu);
    }
}
