using UnityEngine;
using System.Collections.Generic;

// Locale di finzione al civico 34. Gli ordini valgono solo fino alla chiusura.
public sealed class Trattoria : Interactable
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Hook()=>GameBootstrap.Ready+=Build;
    static void Build()
    {
        if(!GameObject.Find("Area giocabile"))return;
        var facade=new GameObject("Trattoria La Falce").transform;
        facade.position=new Vector3(-23.6f,0,-.78f);
        void Panel(string name,float y,float z,float w,float h,Color color)
        {
            CounterTools.Part(facade,name,new Vector3(0,y,z),new Vector3(w,h,.06f),color);
        }
        Panel("Legno",2.69f,0,2.38f,.46f,BottegaUI.Ink);
        Panel("Insegna",2.69f,-.04f,2.31f,.39f,BottegaUI.Petrol);
        var title=CounterTools.Display(facade,new Vector3(0,2.69f,-.08f),.018f);
        title.color=BottegaUI.Paper;
        title.text="TRATTORIA   LA FALCE";
        // striscia accesa sotto l'insegna e lampada: solo quando la cucina è aperta
        var open=CounterTools.Part(facade,"Luce insegna",new Vector3(0,2.41f,-.05f),new Vector3(2.2f,.05f,.05f),Color.white);
        open.GetComponent<Renderer>().sharedMaterial=WorldBuilder.Mat(new Color(1,.72f,.36f),true);
        var board=new GameObject("Lavagna della cucina");
        board.transform.SetParent(facade,false);
        board.transform.localPosition=new Vector3(0,1.55f,-.08f);
        CounterTools.Part(board.transform,"Cornice",Vector3.zero,new Vector3(1.09f,.89f,.06f),new Color(.25f,.12f,.064f));
        CounterTools.Part(board.transform,"Ardesia",Vector3.back*.037f,new Vector3(1,.8f,.022f),BottegaUI.Ink);
        board.AddComponent<BoxCollider>().size=new Vector3(1.09f,.89f,.11f);
        var kitchen=board.AddComponent<Trattoria>();
        kitchen.chalk=CounterTools.Display(board.transform,Vector3.back*.055f,.0095f);
        kitchen.sign=open.gameObject;
        var light=WorldBuilder.Lamp(facade,facade.position+new Vector3(0,2.39f,-.43f),new Color(1,.76f,.42f),.68f,3.8f);
        light.gameObject.AddComponent<StreetLamp>();
        kitchen.lamp=light.gameObject;
    }

    TextMesh chalk;
    int delivered,lastDay;
    string food;
    int count,offer;
    GameObject sign,lamp;
    Villager host;
    static readonly string[] dishes={ "Zuppa di castagne","Pasta e fagioli","Polenta e funghi","Uova al tegame" };
    public override string Prompt=>"Leggi la lavagna";
    internal static string Piatto(int day)=>dishes[day%dishes.Length];
    void Update()
    {
        if(host==null) host=GameState.Current.Villagers.Find(v=>v.Id=="oste");
        float hour=GlobalConfig.Instance.currentHour+GlobalConfig.Instance.currentMinute/60f;
        bool serving=!host.Taken && VillageRoutine.TrattoriaOpen(hour);
        if(sign.activeSelf!=serving) sign.SetActive(serving);
        if(lamp.activeSelf==host.Taken) lamp.SetActive(!host.Taken); // senza l'oste resta buia
        int day=GameState.Current.Day;
        if(lastDay==day)return;
        lastDay=day;
        food=day%3==1?"pane_forno":day%3==2?"uova_paese":"latte";
        count=day%2+1;
        offer=count*(Catalog.Get(food).BasePrice+300);
        Write();
    }
    void Write()
    {
        chalk.text=dishes[lastDay%dishes.Length]+"\n12,30 - 15,30  /  20 - 23\n\n"+
            (delivered==lastDay?"Grazie.\nA domani":"Per la cucina\n"+count+"   "+Catalog.Get(food).Name+"\nL. "+HUD.Lire(offer));
    }
    public override void Interact()
    {
        if(host!=null && host.Taken){UIKit.Toast("La lavagna è ferma a ieri. Nessuno risponde dalla cucina.");return;}
        if(delivered==lastDay){UIKit.Toast("La cucina ha già ricevuto la spesa.");return;}
        var stock=new List<ShopItem>();
        foreach(var i in ShopItem.All)
            if(i && i.isPlaced && !i.isBeingHeld && i.Freschezza!=Freschezza.Scaduto && i.productId==food && stock.Count<count)stock.Add(i);
        if(stock.Count<count){UIKit.Toast((count-stock.Count==1?"Manca 1 pezzo":"Mancano "+(count-stock.Count)+" pezzi")+" sullo scaffale. "+Catalog.Get(food).Name);return;}
        UIKit.Choices("La Falce",$"Ritiriamo dalla bottega {count} × {Catalog.Get(food).Name}.\nTi lasciamo {HUD.Lire(offer)} lire.\n\nCosto di riordino   L. {HUD.Lire(count*TruckOrders.UnitCost(Catalog.Get(food)))}",
            new[]{"Prepara il ritiro","Lascia la comanda"},i=>{
                if(i!=0 || delivered==lastDay || stock.Exists(x=>!x || !x.isActiveAndEnabled || !x.isPlaced))return;
                delivered=lastDay;
                foreach(var item in stock){item.gameObject.SetActive(false);Destroy(item.gameObject);}
                GameState.Current.Money.Earn(offer);
                GameState.Current.NaturalSoldTotal+=count;
                Feed(Catalog.Get(food).Kind);
                ShopStock.Refresh();
                Write();
                UIKit.Toast("La Falce   + L. "+HUD.Lire(offer));
            },UIKit.Page.Letter,UIKit.CloseMenu);
    }

    // La spesa finisce nei piatti: un pezzo a testa a chi oggi mangia qui, con le stesse regole degli acquisti in bottega.
    void Feed(FoodKind kind)
    {
        var s=GameState.Current;
        var alive=s.Villagers.FindAll(v=>!v.Taken).ConvertAll(v=>v.Id);
        var guests=VillageRoutine.TrattoriaGuests(GlobalConfig.Instance.villageSeed,s.Day,GlobalConfig.Instance.currentDayOfWeek,alive);
        for(int i=0;i<count && i<guests.Count;i++) s.Villagers.Find(v=>v.Id==guests[i]).EatenToday.Add(kind);
    }
}
