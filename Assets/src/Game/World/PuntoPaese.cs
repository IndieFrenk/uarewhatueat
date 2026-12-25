using UnityEngine;

public class PuntoPaese : Interactable
{
    public enum Tipo { Bacheca, Telefono, Fontana, Sentiero, Chiesa, Forno }
    public Tipo tipo;
    public override string Prompt => tipo switch
    {
        Tipo.Telefono => "Solleva la cornetta",
        Tipo.Sentiero => "Leggi le indicazioni",
        Tipo.Chiesa => "Leggi il foglio della parrocchia",
        Tipo.Forno => "Controlla le consegne del forno",
        Tipo.Fontana => "Ascolta la fontana",
        _ => "Leggi la bacheca"
    };

    public override void Interact()
    {
        if (tipo == Tipo.Sentiero)
        {
            UIKit.Toast("Passaggio pedonale. Segui la staccionata fino alla chiesa. Il sentiero finisce al forno.",6);
        }
        else if (tipo == Tipo.Chiesa || tipo == Tipo.Forno)
        {
            var s=GameState.Current;
            bool church=tipo==Tipo.Chiesa;
            string clue=church ? "Sulla lista del coro, accanto ai nomi cancellati, qualcuno ha copiato gli stessi segni che ho visto sulle fronti."
                : "Sul registro del forno le consegne si interrompono tutte la stessa notte. Il fornaio ha ricalcato un segno sul retro.";
            bool found=s.Clues.Add(clue);
            if(found) Suono.Ui("indizio");
            UIKit.Choices(church?"Le prove del coro":"Il registro del pane",clue,
                new[]{found?"Trascrivi sul quaderno":"Riponi il foglio"},_=>{
                    if(found) Story.AddFragment(church?"coro":"forno");
                },UIKit.Page.Book);
        }
        else if (tipo == Tipo.Telefono)
        {
            Suono.Fai("casa/telefono_squillo", GameState.Current.Day < 3 ? 0 : 1, transform.position, 1, 3);
            UIKit.Toast(GameState.Current.Day < 3
                ? "Non c’è linea. Nella vaschetta è rimasto un gettone incastrato."
                : "Tre squilli. Dall’altro capo, il ronzio che viene dalla valle.");
        }
        else if (tipo == Tipo.Fontana)
            UIKit.Toast("L’acqua cade nella vasca. Tra uno scroscio e l’altro, un colpo sordo nei tubi.");
        else
            UIKit.Choices("Canolo Nuova", "Viale Europa  ·  Via Manzoni\nAvvisi affissi dal Comune",
                new[] { "Qui in paese", "Il sentiero della Neve", "Allontanati" }, i =>
                {
                    if (i == 2) return;
                    string msg = i == 0
                        ? "Di fronte al parco giochi trovi gli alimentari. Segui il viale verso la casa ocra per raggiungere la fontana e il chiosco. La cabina è poco oltre."
                        : "Prosegui lungo Viale Europa oltre la cabina. Prima delle transenne, sulla destra, c’è il sentiero per la chiesa e il forno da Rosa.";
                    UIKit.Choices(i == 0 ? "All’incrocio" : "Passaggio pedonale", msg, new[]{"Indietro", "Chiudi"}, k => { if (k == 0) Interact(); });
                });
    }
}
