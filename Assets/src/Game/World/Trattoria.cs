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
        var board=new GameObject("Lavagna della cucina");
        board.transform.SetParent(facade,false);
        board.transform.localPosition=new Vector3(0,1.55f,-.08f);
        CounterTools.Part(board.transform,"Cornice",Vector3.zero,new Vector3(1.09f,.89f,.06f),new Color(.25f,.12f,.064f));
        CounterTools.Part(board.transform,"Ardesia",Vector3.back*.037f,new Vector3(1,.8f,.022f),BottegaUI.Ink);
        board.AddComponent<BoxCollider>().size=new Vector3(1.09f,.89f,.11f);
        board.AddComponent<Trattoria>().chalk=CounterTools.Display(board.transform,Vector3.back*.055f,.011f);
        var light=WorldBuilder.Lamp(facade,facade.position+new Vector3(0,2.39f,-.43f),new Color(1,.76f,.42f),.68f,3.8f);
        light.gameObject.AddComponent<StreetLamp>();
    }

    TextMesh chalk;
    int delivered,lastDay;
    string food;
    int count,offer;
    public override string Prompt=>"Leggi la comanda";
    void Update()
    {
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
        chalk.text=delivered==lastDay?"Grazie.\nA domani":"Per la cucina\n"+count+"   "+Catalog.Get(food).Name+"\nL. "+HUD.Lire(offer)+"\nPrima di sera";
    }
    public override void Interact()
    {
        if(delivered==lastDay){UIKit.Toast("La cucina ha già ricevuto la spesa.");return;}
        var stock=new List<ShopItem>();
        foreach(var i in ShopItem.All)
            if(i && i.isPlaced && !i.isBeingHeld && i.productId==food && stock.Count<count)stock.Add(i);
        if(stock.Count<count){UIKit.Toast("Mancano "+(count-stock.Count)+" pezzi sullo scaffale. "+Catalog.Get(food).Name);return;}
        UIKit.Choices("La Falce",$"Ritiriamo dalla bottega {count} × {Catalog.Get(food).Name}.\nTi lasciamo {HUD.Lire(offer)} lire.\n\nCosto di riordino   L. {HUD.Lire(count*TruckOrders.UnitCost(Catalog.Get(food)))}",
            new[]{"Prepara il ritiro","Lascia la comanda"},i=>{
                if(i!=0 || delivered==lastDay || stock.Exists(x=>!x || !x.isActiveAndEnabled || !x.isPlaced))return;
                delivered=lastDay;
                foreach(var item in stock){item.gameObject.SetActive(false);Destroy(item.gameObject);}
                GameState.Current.Money.Earn(offer);
                GameState.Current.NaturalSoldTotal+=count;
                ShopStock.Refresh();
                Write();
                UIKit.Toast("La Falce   + L. "+HUD.Lire(offer));
            },UIKit.Page.Letter,UIKit.CloseMenu);
    }
}
