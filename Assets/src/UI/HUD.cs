using UnityEngine;
using UnityEngine.UI;
using static BottegaUI;

public class HUD : MonoBehaviour
{
    static readonly string[] Days={"Lunedì","Martedì","Mercoledì","Giovedì","Venerdì","Sabato","Domenica"};
    static readonly System.Globalization.CultureInfo Italian=System.Globalization.CultureInfo.GetCultureInfo("it-IT");
    public static string Lire(int value) => value.ToString("N0",Italian);
    public static string Date(GameState s)
    {
        int index=(GlobalConfig.Instance.startDayOfWeek+s.Day-1)%Days.Length;
        return $"{Days[index]} {Natale.Data(s.Day)} dicembre";
    }

    RectTransform root, action, advance, held;
    Orologio clock;
    Text date, prompt, next, controls, till;
    Image dot;
    PlayerInteraction player;
    NPCManager customers;
    GameState state;
    int lastDay=-1;
    GamePhase lastPhase=(GamePhase)(-1);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook() => GameBootstrap.Ready += () => new GameObject(nameof(HUD)).AddComponent<HUD>();

    void Start()
    {
        state=GameState.Current;
        player=WorldAnchors.Player.GetComponent<PlayerInteraction>();
        customers=FindAnyObjectByType<NPCManager>();
        root=Rect(UIKit.Ensure().Canvas.transform,"Bottega",0,0,0,0);
        UIKit.Place(root,Vector2.zero,Vector2.one);
        root.SetAsFirstSibling();
        Shade(root,true,215,.82f);
        Shade(root,false,205,.84f);

        clock=Shadowed(Rect(root,"Ora",44,37,120,47).gameObject.AddComponent<Orologio>());
        clock.color=Milk; clock.raycastTarget=false;
        clock.transform.localScale=Vector3.one*.81f;
        date=Shadowed(Print(root,"",27,Milk,161,29,395,52,TextAnchor.MiddleLeft,Serif));
        Box(root,C(0xf0dfbc,.7f),149,39,2,34);

        var queue=Rect(root,"In attesa",-44,32,420,42,TR);
        till=Shadowed(Print(queue,"",24,Milk,0,0,420,42,TextAnchor.MiddleRight,Serif,true));

        var journal=Rect(root,"Quaderno",43,-33,225,44,BL);
        Key(journal,"J",0,5);
        Shadowed(Print(journal,"Quaderno",25,Milk,48,0,173,44,TextAnchor.MiddleLeft,Serif));
        advance=Rect(root,"Passaggio",-43,-33,360,44,BR);
        Key(advance,"N",326,5);
        next=Shadowed(Print(advance,"",25,Milk,0,0,312,44,TextAnchor.MiddleRight,Serif));

        var aim=Rect(root,"Mirino",0,0,10,10,Center);
        Box(aim,C(0x100e09,.78f),0,0,10,10);
        dot=Box(aim,Milk,2,2,6,6);

        var bottom=new Vector2(.5f,0);
        action=Rect(root,"Azione",0,-32,300,46,bottom);
        Key(action,"E",0,6);
        prompt=Shadowed(Print(action,"",26,Milk,49,0,520,46,TextAnchor.MiddleLeft,Serif,true));
        held=Rect(root,"Comandi prodotto",0,-32,770,42,bottom);
        controls=Shadowed(Print(held,"",22,Milk,0,0,770,42,TextAnchor.MiddleCenter,Serif,true));
        state.Message+=Message;
    }

    static void Show(RectTransform rect,bool visible)
    {
        if(rect.gameObject.activeSelf!=visible) rect.gameObject.SetActive(visible);
    }

    void Message(string msg) => UIKit.Toast(msg);
    void OnDestroy() { if (state!=null) state.Message-=Message; }

    void LateUpdate()
    {
        bool visible=!UIKit.MenuOpen && !FPSController.InputBlocked;
        Show(root,visible);
        if (!visible) return;
        var cfg=GlobalConfig.Instance;
        clock.SetTime((int)cfg.currentHour,(int)cfg.currentMinute);
        if (lastDay!=state.Day || lastPhase!=state.Phase)
        {
            lastDay=state.Day; lastPhase=state.Phase;
            date.text=Date(state);
            next.text=GameFlow.PromptFor(lastPhase);
            Show(advance,next.text.Length>0);
        }
        var first=NPCManager.Open && customers && customers.Queue.Count>0 ? customers.Queue[0] : null;
        // solo da lontano: al banco parla il visore della cassa
        bool waiting=first && !first.Paid && first.AtFront && WorldAnchors.Register &&
            (WorldAnchors.Player.position-WorldAnchors.Register.position).sqrMagnitude>9;
        Show(till.rectTransform,waiting);
        if(waiting) till.text=first.V.Name+" aspetta alla cassa";

        var inHand=player.GetHeldItem();
        var item=inHand ? inHand : PlayerInteraction.FindGrabbable(player.playerCamera,player.grabDistance);
        var target=PlayerInteraction.Looking;
        bool interact=item ? !inHand : target && target.CanInteract;
        interact&=!Mezzo.Guidato;
        Show(action,interact);
        Show(held,inHand);
        dot.color=interact || item ? Gold : Milk;
        if(interact)
        {
            string label=item ? item.itemName+(item.HasPrice() ? "  L. "+Lire(item.assignedPrice) : "")+Expiry(item) : target.Prompt;
            if(prompt.text!=label)
            {
                prompt.text=label;
                action.sizeDelta=new Vector2(49+Mathf.Min(520,prompt.preferredWidth),46);
            }
        }
        if(!inHand) return;
        controls.text=(player.CanPlace() ? "[SX] Posa   " : "")+"[P] Prezzo"
            +(inHand.Freschezza!=Freschezza.Buono ? "   [X] Butta" : "")+Expiry(inHand);
    }

    static string Expiry(ShopItem item)
    {
        var f=item.Freschezza;
        return f==Freschezza.Scaduto ? "  · scaduto" : f==Freschezza.InScadenza ? "  · in scadenza" : "";
    }
}
