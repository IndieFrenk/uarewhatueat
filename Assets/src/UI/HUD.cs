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
        return $"{Days[index]}, giorno {s.Day}";
    }

    RectTransform root, action, advance, receipt, ticket, held;
    Orologio clock;
    Text date, savings, income, prompt, next, nameTag, priceTag, controls, till;
    Image dot;
    PlayerInteraction player;
    NPCManager customers;
    GameState state;
    int lastDay=-1, lastIncome=-1, lastBalance=-1, lastPrice=-1;
    ShopItem lastItem;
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

        receipt=Rect(root,"Scontrino",-40,-14,276,150,TR);
        receipt.localEulerAngles=Vector3.forward*-1.4f;
        Sheet(receipt,Paper);
        Print(receipt,"ALIMENTARI STILO",21,Ink,12,26,252,31,TextAnchor.MiddleCenter,Type,true);
        for(int i=0;i<24;i++) Box(receipt,Ink,19+10*i,59,6,2);
        savings=Print(receipt,"",32,Ink,15,62,243,40,TextAnchor.MiddleRight,Type,true);
        Print(receipt,"INCASSO",19,Red,18,102,90,30,TextAnchor.MiddleLeft,Type,true);
        income=Print(receipt,"",20,Red,102,102,156,30,TextAnchor.MiddleRight,Type,true);
        var queue=Rect(root,"In attesa",-44,148,420,42,TR);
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
        ticket=Rect(root,"Cartellino",0,-25,568,66,bottom);
        Sheet(ticket,Paper,false);
        Box(ticket,Red,7,5,4,56);
        nameTag=Print(ticket,"",26,Ink,26,6,345,54,TextAnchor.MiddleLeft,Serif,true);
        nameTag.resizeTextForBestFit=true; nameTag.resizeTextMinSize=18; nameTag.resizeTextMaxSize=26;
        priceTag=Print(ticket,"",25,Red,375,6,175,54,TextAnchor.MiddleRight,Type,true);
        held=Rect(root,"Comandi prodotto",0,-99,770,42,bottom);
        Box(held,C(0x0b0908,.7f),0,0,770,42);
        controls=Shadowed(Print(held,"",22,Milk,0,0,770,42,TextAnchor.MiddleCenter,Type,true));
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
        bool trading=NPCManager.Open;
        Show(receipt,trading || lastPhase==GamePhase.Lunch);
        if(lastBalance!=state.Money.Savings) savings.text="L. "+Lire(lastBalance=state.Money.Savings);
        if(lastIncome!=state.Money.EarnedToday) income.text="L. "+Lire(lastIncome=state.Money.EarnedToday);
        var first=trading && customers && customers.Queue.Count>0 ? customers.Queue[0] : null;
        bool waiting=first && !first.Paid && first.AtFront && !(PlayerInteraction.Looking is CashRegister);
        Show(till.rectTransform,waiting);
        if(waiting) till.text=first.V.Name+" aspetta alla cassa";

        var inHand=player.GetHeldItem();
        var item=inHand ? inHand : PlayerInteraction.FindGrabbable(player.playerCamera,player.grabDistance);
        var target=PlayerInteraction.Looking;
        bool interact=!item && target && target.CanInteract;
        Show(action,interact);
        Show(ticket,item);
        Show(held,inHand);
        dot.color=interact || item ? Gold : Milk;
        if(interact && prompt.text!=target.Prompt)
        {
            prompt.text=target.Prompt;
            action.sizeDelta=new Vector2(49+Mathf.Min(520,prompt.preferredWidth),46);
        }
        if(!item) return;
        if(lastItem!=item || lastPrice!=item.assignedPrice)
        {
            lastItem=item;
            lastPrice=item.assignedPrice;
            nameTag.text=item.itemName;
            priceTag.text=item.HasPrice() ? "L. "+Lire(lastPrice) : "Da prezzare";
        }
        if(!inHand && !nameTag.text.StartsWith("[E]")) nameTag.text="[E]  "+item.itemName;
        else if(inHand && nameTag.text!=item.itemName) nameTag.text=item.itemName;
        controls.text=player.CanPlace()
            ? "[SX] Posa    [R] Ruota    [P] Prezzo    [DX] Lancia"
            : "Cerca un ripiano    [R] Ruota    [P] Prezzo    [DX] Lancia";
    }
}
